using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Raphael.Driver.DTOs;

namespace Raphael.Driver.Services
{
    /// <summary>
    /// The driver's own pay (RE-115): the rate in force and what each day earns. Read only and online
    /// only; nothing of the route waits for it. The server works the figures out, never this app.
    /// </summary>
    public interface IEarningsService
    {
        /// <summary>Null when it could not be read (no signal, server down): the screen says so.</summary>
        Task<DriverEarningsDto?> GetAsync(DateTime from, DateTime to, CancellationToken ct = default);
    }

    public sealed class EarningsService : IEarningsService
    {
        private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
        private readonly HttpClient _http;

        public EarningsService(HttpClient http) => _http = http;

        public async Task<DriverEarningsDto?> GetAsync(DateTime from, DateTime to, CancellationToken ct = default)
        {
            try
            {
                var url = $"api/drivers/me/earnings?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
                var response = await _http.GetAsync(url, ct);
                if (!response.IsSuccessStatusCode)
                {
                    Debug.WriteLine($"[Earnings] {(int)response.StatusCode}");
                    return null;
                }
                return await response.Content.ReadFromJsonAsync<DriverEarningsDto>(Json, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Earnings] {ex.GetType().Name}");
                return null;
            }
        }
    }
}
