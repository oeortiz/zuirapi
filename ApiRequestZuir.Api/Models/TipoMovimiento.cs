using System.ComponentModel.DataAnnotations;

namespace ApiRequestZuir.Api.Models;

public class TipoMovimiento
{
    [Range(1, int.MaxValue, ErrorMessage = "El código debe ser mayor que 0.")]
    public int Codigo { get; set; }

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [MaxLength(200)]
    public string Descripcion { get; set; } = string.Empty;

    public bool VActiva { get; set; }
}
