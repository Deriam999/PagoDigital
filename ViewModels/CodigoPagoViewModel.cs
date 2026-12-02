using System.ComponentModel.DataAnnotations;

namespace PagoDigital.ViewModels;

public class CodigoPagoViewModel
{
    [Required(ErrorMessage = "Debe ingresar el código.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "El código debe tener exactamente 6 dígitos.")]
    [Display(Name = "Código de pago")]
    public string Codigo { get; set; } = string.Empty;
}