using System.ComponentModel.DataAnnotations;
using PagoDigital.Models;

namespace PagoDigital.ViewModels;

public class CrearCobroViewModel
{
    [Required(ErrorMessage = "Debe ingresar el monto.")]
    [Range(ReglasCobro.MontoMinimo, ReglasCobro.MontoMaximo, ErrorMessage = "El monto debe estar entre ${1} y ${2}.")]
    [Display(Name = "Monto")]
    public decimal? Monto { get; set; }

    [Required(ErrorMessage = "Debe ingresar una descripción.")]
    [StringLength(200, ErrorMessage = "La descripción no puede superar los 200 caracteres.")]
    [Display(Name = "Descripción")]
    public string Descripcion { get; set; } = string.Empty;
}