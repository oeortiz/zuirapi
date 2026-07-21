using ApiRequestZuir.Api.Models;

namespace ApiRequestZuir.Api.Repositories;

public class InMemoryTipoMovimientoRepository : ITipoMovimientoRepository
{
    private readonly object _lock = new();

    private readonly List<TipoMovimiento> _tipos =
    [
        new() { Codigo = 29, Descripcion = "Ajuste al Inventario", VActiva = false },
        new() { Codigo = 51, Descripcion = "Avance Produccion", VActiva = false },
        new() { Codigo = 17, Descripcion = "Balance Inicial", VActiva = false },
        new() { Codigo = 1, Descripcion = "Compra", VActiva = true },
        new() { Codigo = 2, Descripcion = "Venta", VActiva = true },
        new() { Codigo = 33, Descripcion = "Devolucion", VActiva = true },
    ];

    public IReadOnlyList<TipoMovimiento> GetAll()
    {
        lock (_lock)
        {
            return _tipos.ToList();
        }
    }

    public bool Exists(int codigo)
    {
        lock (_lock)
        {
            return _tipos.Any(t => t.Codigo == codigo);
        }
    }

    public void Add(TipoMovimiento tipo)
    {
        lock (_lock)
        {
            _tipos.Add(tipo);
        }
    }

    public bool Delete(int codigo)
    {
        lock (_lock)
        {
            return _tipos.RemoveAll(t => t.Codigo == codigo) > 0;
        }
    }
}
