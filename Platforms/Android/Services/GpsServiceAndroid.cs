using Android.App;
using Android.Content;
using Android.OS;
using Raphael.Driver.DTOs;
using System.Diagnostics;
using System.Net.Http.Json;
using Debug = System.Diagnostics.Debug;

namespace Raphael.Driver.Services
{
    [Service(Name = "com.Raphael.Driver.Services.GpsServiceAndroid",
         ForegroundServiceType = Android.Content.PM.ForegroundService.TypeLocation)]
    public class GpsServiceAndroid : Service, IGpsService
    {
        private System.Timers.Timer _timer;
        private readonly HttpClient _httpClient;
        private int _idVehicleRoute;
        private GpsServiceBinder _binder;

        private const int SERVICE_RUNNING_NOTIFICATION_ID = 10000;
        private const string NOTIFICATION_CHANNEL_ID = "com.Raphael.Driver.gps";
        private const string NOTIFICATION_CHANNEL_NAME = "Route tracking";

        public bool IsTracking => _timer?.Enabled ?? false;

        public event Action<bool> IsTrackingChanged;

        /// <summary>For <see cref="GpsServiceProxy"/>: the same change, for whoever holds the proxy.</summary>
        public static event Action<bool>? TrackingChanged;

        public const string ExtraVehicleRouteId = "vehicle_route_id";
        public const string ExtraStop = "stop_tracking";

        /// <summary>RE-121: the route being tracked, kept so a restart by Android resumes it.</summary>
        private const string TrackedRouteKey = "gps_tracked_route";

        /// <summary>RE-121: the header the server answers with when the route's day is closed.</summary>
        private const string RouteClosedHeader = "X-Route-Closed";

        /// <summary>RE-121: standing still, a heartbeat every two minutes instead of every thirty seconds.</summary>
        private static readonly TimeSpan ParkedHeartbeat = TimeSpan.FromMinutes(2);
        private const double ParkedMeters = 40;
        private const double ParkedSpeed = 1.0;

        private Location? _lastSent;
        private DateTime _lastSentUtc;
        private string? _lastAddress;

        public GpsServiceAndroid()
        {
            // On Android, we resolve the client from the MAUI container
            var factory = IPlatformApplication.Current.Services.GetRequiredService<IHttpClientFactory>();
            _httpClient = factory.CreateClient("GpsClient");

            //_httpClient = new HttpClient();
            //_httpClient.BaseAddress = new Uri("https://krasnovbw-001-site1.rtempurl.com/");
        }

        public override IBinder OnBind(Intent intent)
        {
            _binder = new GpsServiceBinder(this);
            return _binder;
        }

        public override StartCommandResult OnStartCommand(Intent intent, StartCommandFlags flags, int startId)
        {
            // The service now starts "empty" and waits for orders.
            if (intent != null && intent.GetBooleanExtra(ExtraStop, false))
            {
                StopTracking();
                return StartCommandResult.NotSticky;
            }
            if (intent != null && intent.HasExtra("vehicle_route_id"))
            {
                int vehicleRouteId = intent.GetIntExtra("vehicle_route_id", 0);
                if (vehicleRouteId > 0 && !IsTracking)
                {
                    StartTracking(vehicleRouteId);
                }
            }
            // RE-121: Android restarted the service after killing the app (no intent). It used to come
            // back empty and track nothing for the rest of the route; now it resumes the route it had.
            else if (intent == null && !IsTracking)
            {
                var kept = Preferences.Default.Get(TrackedRouteKey, 0);
                if (kept > 0) StartTracking(kept);
                else { StopSelf(); return StartCommandResult.NotSticky; }
            }
            return StartCommandResult.Sticky;
        }

        public void StartTracking(int idVehicleRoute)
        {
            if (IsTracking) return;

            _idVehicleRoute = idVehicleRoute;
            Preferences.Default.Set(TrackedRouteKey, idVehicleRoute);
            _lastSent = null;
            // Started as well as bound, or it would die with the activity while tracking.
            StartService(new Intent(this, typeof(GpsServiceAndroid)));
            PromoteToForegroundService();

            _timer = new System.Timers.Timer(30000); // 30 segundos
            _timer.Elapsed += async (s, e) => await SendLocationAsync();
            _timer.Start();

            Task.Run(SendLocationAsync);

            IsTrackingChanged?.Invoke(true);
            TrackingChanged?.Invoke(true);
        }

        public void StopTracking()
        {
            Preferences.Default.Remove(TrackedRouteKey);
            _timer?.Stop();
            _timer?.Dispose();
            _timer = null;

            StopForeground(true);
            StopSelf();

            IsTrackingChanged?.Invoke(false);
            TrackingChanged?.Invoke(false);
        }

        private void PromoteToForegroundService()
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(NOTIFICATION_CHANNEL_ID, NOTIFICATION_CHANNEL_NAME, NotificationImportance.Low);
                var notificationManager = (NotificationManager)GetSystemService(NotificationService);
                notificationManager.CreateNotificationChannel(channel);
            }

            var notification = new Notification.Builder(this, NOTIFICATION_CHANNEL_ID)
                .SetContentTitle("Raphael Driver")
                .SetContentText("Sharing your location with dispatch while your route is in progress.")
                .SetSmallIcon(global::Raphael.Driver.Resource.Drawable.ic_stat_notification)
                .SetOngoing(true)
                .Build();

            if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            {
                StartForeground(SERVICE_RUNNING_NOTIFICATION_ID, notification, Android.Content.PM.ForegroundService.TypeLocation);
            }
            else
            {
                StartForeground(SERVICE_RUNNING_NOTIFICATION_ID, notification);
            }
        }

        public Task SendNowAsync() => IsTracking ? SendLocationAsync() : Task.CompletedTask;

        private async Task SendLocationAsync()
        {
            try
            {
                var location = await GetCurrentLocationAsync();
                if (location == null) return;

                // RE-121: standing still, only a heartbeat every two minutes, with the address it already
                // has. The server shows it as "parked", never as "no signal" (that starts after five minutes).
                var parked = _lastSent is not null && (location.Speed ?? 0) < ParkedSpeed
                             && Location.CalculateDistance(_lastSent, location, DistanceUnits.Kilometers) * 1000 < ParkedMeters;
                if (parked && DateTime.UtcNow - _lastSentUtc < ParkedHeartbeat) return;

                string fullAddress = parked && _lastAddress is not null
                    ? _lastAddress
                    : await GetReadableAddressAsync(location.Latitude, location.Longitude);

                var gpsData = new GpsDataDto
                {
                    IdVehicleRoute = _idVehicleRoute,
                    DateTime = DateTime.UtcNow,
                    Speed = location.Speed ?? 0,
                    Latitude = location.Latitude,
                    Longitude = location.Longitude,
                    Direction = GetCardinalDirection(location.Course),
                    Address = fullAddress
                };               

                // RE-062: a fix that cannot be sent is kept on the phone and goes with the next one
                // that can, so a stretch without coverage is not a stretch without miles.
                HttpResponseMessage? response = null;
                try { response = await _httpClient.PostAsJsonAsync("api/Gps", gpsData); }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { }

                var status = (int?)response?.StatusCode;
                if (response is null || status >= 500 || status is 401 or 408 or 429)
                {
                    Debug.WriteLine($"GPS fix kept on the phone: {response?.ReasonPhrase ?? "no connection"}");
                    Raphael.Driver.Services.Offline.GpsBuffer.Add(gpsData);
                }
                else if (response.IsSuccessStatusCode)
                {
                    if (!parked) _lastSent = location;
                    _lastSentUtc = DateTime.UtcNow;
                    _lastAddress = fullAddress;
                    _ = Raphael.Driver.Services.Offline.GpsBuffer.FlushAsync(_httpClient);

                    // RE-121: the server says the route's day is closed (a forgotten Pull-in the system
                    // closed): stop following the driver. Not while a Pull-out still waits in the outbox.
                    if (response.Headers.Contains(RouteClosedHeader) && !HasPendingWrites())
                    {
                        Debug.WriteLine("GPS: the route's day is closed; tracking stops.");
                        MainThread.BeginInvokeOnMainThread(StopTracking);
                    }
                }
                else
                {
                    Debug.WriteLine($"Error sending GPS data: {response.ReasonPhrase}");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Exception in SendLocationAsync: {ex.Message}");
            }
        }

        
        private static bool HasPendingWrites()
        {
            try
            {
                var outbox = IPlatformApplication.Current?.Services.GetService<Raphael.Driver.Services.Offline.Outbox>();
                return outbox?.PendingCount > 0;
            }
            catch (Exception)
            {
                return true; // in doubt, keep tracking
            }
        }

        public async Task<Location> GetCurrentLocationAsync()
        {
            try
            {
                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
                return await Geolocation.Default.GetLocationAsync(request);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Unable to get location: {ex.Message}");
                return null;
            }
        }

        
        private string GetCardinalDirection(double? bearing)
        {
            if (!bearing.HasValue) return "N/A";
            string[] directions = { "N", "NE", "E", "SE", "S", "SW", "W", "NW", "N" };
            return directions[(int)Math.Round(bearing.Value % 360 / 45)];
        }

        private async Task<string> GetReadableAddressAsync(double latitude, double longitude)
        {
            try
            {
                // Gets the possible directions for those coordinates
                var placemarks = await Geocoding.Default.GetPlacemarksAsync(latitude, longitude);
                var place = placemarks?.FirstOrDefault();

                if (place != null)
                {
                    // Expected format in the report: "6010 Pointe West Blvd, Bradenton, FL 34209, United States"
                    // Property mapping:
                    // SubThoroughfare = Número (6010)
                    // Thoroughfare = Calle (Pointe West Blvd)
                    // Locality = Ciudad (Bradenton)
                    // AdminArea = Estado (FL)
                    // PostalCode = CP (34209)
                    // CountryName = País (United States)

                    string street = $"{place.SubThoroughfare} {place.Thoroughfare}".Trim();

                    // If there is no street detected, sometimes FeatureName has the name of the place
                    if (string.IsNullOrEmpty(street))
                        street = place.FeatureName;

                    return $"{street}, {place.Locality}, {place.AdminArea} {place.PostalCode}, {place.CountryName}";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error getting address: {ex.Message}");
            }

            return "Address not available";
        }
    }

    // Binder class for communication
    public class GpsServiceBinder : Binder
    {
        public GpsServiceAndroid Service { get; }
        public GpsServiceBinder(GpsServiceAndroid service) => Service = service;
    }
}