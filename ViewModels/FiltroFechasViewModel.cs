using System.Globalization;

namespace PagoDigital.ViewModels;

public class FiltroFechasViewModel
{
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }

    // Formato aceptado por <input type="date"> y por los enlaces de exportación
    public string? DesdeIso => Desde?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string? HastaIso => Hasta?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}