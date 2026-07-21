using ApiRequestZuir.Models;

namespace ApiRequestZuir.Services;

public interface ITipoMovimientoService
{
    Task<List<TipoMovimiento>> GetTiposMovimientoAsync(CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error)> CrearTipoMovimientoAsync(TipoMovimiento tipo, CancellationToken cancellationToken = default);
    Task<(bool Success, string? Error)> EliminarTipoMovimientoAsync(int codigo, CancellationToken cancellationToken = default);
}
