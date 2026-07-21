using ApiRequestZuir.Api.Models;
using ApiRequestZuir.Api.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ApiRequestZuir.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TipoMovimientoController : ControllerBase
{
    private readonly ITipoMovimientoRepository _repository;

    public TipoMovimientoController(ITipoMovimientoRepository repository)
    {
        _repository = repository;
    }

    [HttpGet]
    public ActionResult<IReadOnlyList<TipoMovimiento>> Get()
    {
        return Ok(_repository.GetAll());
    }

    [HttpPost]
    public ActionResult<TipoMovimiento> Post([FromBody] TipoMovimiento tipo)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        if (_repository.Exists(tipo.Codigo))
        {
            return Conflict($"Ya existe un tipo de movimiento con el código {tipo.Codigo}.");
        }

        _repository.Add(tipo);
        return CreatedAtAction(nameof(Get), tipo);
    }

    [HttpDelete("{codigo:int}")]
    public IActionResult Delete(int codigo)
    {
        if (!_repository.Delete(codigo))
        {
            return NotFound($"No existe un tipo de movimiento con el código {codigo}.");
        }

        return NoContent();
    }
}
