using ApiRequestZuir.Api.Models;

namespace ApiRequestZuir.Api.Repositories;

public interface ITipoMovimientoRepository
{
    IReadOnlyList<TipoMovimiento> GetAll();
    bool Exists(int codigo);
    void Add(TipoMovimiento tipo);
    bool Delete(int codigo);
}
