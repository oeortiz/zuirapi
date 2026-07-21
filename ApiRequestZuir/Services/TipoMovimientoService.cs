using ApiRequestZuir.Models;
using Microsoft.Extensions.Options;

namespace ApiRequestZuir.Services;

public class TipoMovimientoService : ITipoMovimientoService
{
    private readonly HttpClient _httpClient;
    private readonly string _endpoint;

    public TipoMovimientoService(HttpClient httpClient, IOptions<ApiSettings> options)
    {
        _httpClient = httpClient;
        _endpoint = options.Value.TipoMovimientoEndpoint;
    }

    public async Task<List<TipoMovimiento>> GetTiposMovimientoAsync(CancellationToken cancellationToken = default)
    {
        var result = await _httpClient.GetFromJsonAsync<List<TipoMovimiento>>(_endpoint, cancellationToken);
        return result ?? [];
    }

    public async Task<(bool Success, string? Error)> CrearTipoMovimientoAsync(TipoMovimiento tipo, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(_endpoint, tipo, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var error = await response.Content.ReadAsStringAsync(cancellationToken);
        return (false, string.IsNullOrWhiteSpace(error) ? response.ReasonPhrase : error);
    }

    public async Task<(bool Success, string? Error)> EliminarTipoMovimientoAsync(int codigo, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.DeleteAsync($"{_endpoint}/{codigo}", cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var error = await response.Content.ReadAsStringAsync(cancellationToken);
        return (false, string.IsNullOrWhiteSpace(error) ? response.ReasonPhrase : error);
    }
}
