using PagoDigital.Models;

namespace PagoDigital.ViewModels;

public class FiltroCobrosViewModel
{
    public EstadoCobro? Estado { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}