using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Raphael.Driver.DTOs;

namespace Raphael.Driver.Services
{
    /// <summary>
    /// What the vehicle of the driver's line today needs (RE-112). Read only and online only: the driver never
    /// registers a service, and nothing of the route waits for this. A failure is silence, never an error on screen.
    /// </summary>
    public interface IMaintenanceService
    {
        /// <param name="odometer">The reading just typed at the Pull-out, which may still be in the outbox.</param>
        Task<MyVehicleMaintenanceDto?> GetMineAsync(long? odometer = null);

        /// <summary>The newest answer of this session, so the Dashboard shows it at once on return.</summary>
        MyVehicleMaintenanceDto? Last { get; }

        /// <summary>Raised with each new answer.</summary>
        event EventHandler? Changed;
    }

    public sealed class MaintenanceService : IMaintenanceService
    {
        private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
        private readonly HttpClient _http;

        // Static: the service is created per consumer (AddHttpClient); the Pull-out's answer must reach the Dashboard.
        private static MyVehicleMaintenanceDto? _last;
        private static event EventHandler? AnyChanged;

        public MaintenanceService(HttpClient http) => _http = http;

        public MyVehicleMaintenanceDto? Last => _last;

        public event EventHandler? Changed
        {
            add => AnyChanged += value;
            remove => AnyChanged -= value;
        }

        public async Task<MyVehicleMaintenanceDto?> GetMineAsync(long? odometer = null)
        {
            try
            {
                var url = odometer is long o ? $"api/maintenance/me?odometer={o}" : "api/maintenance/me";
                var response = await _http.GetAsync(url);
                // 404 from a server without RE-112, 403 and the rest: nothing to say.
                if (!response.IsSuccessStatusCode) return null;
                var answer = await response.Content.ReadFromJsonAsync<MyVehicleMaintenanceDto>(Json);
                _last = answer;
                AnyChanged?.Invoke(this, EventArgs.Empty);
                return answer;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Maintenance: {ex.GetType().Name}");
                return null;
            }
        }

        /// <summary>"Tires Rotation — 246 mi past", one line per item, worst first.</summary>
        public static string Describe(MyVehicleMaintenanceDto answer) =>
            string.Join(Environment.NewLine, answer.Items.Select(i => $"• {i.Title} — {Distance(i)}"));

        public static string Distance(VehicleMaintenanceItemDto item) => item.MilesLeft switch
        {
            long left when left > 0 => $"due in {left:N0} mi",
            long left when left < 0 => item.Status == "OVERDUE" ? $"{-left:N0} mi overdue" : $"due now ({-left:N0} mi past)",
            _ => "due now"
        };
    }
}
