using System.Globalization;
using PagoDigital.Models;

namespace PagoDigital.ViewModels;

// Se usa tanto para la lista como para el detalle de un cobro
public class CobroViewModel
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime FechaExpiracion { get; set; }
    public EstadoCobro Estado { get; set; }

    // Datos del pago (solo si el cobro ya fue pagado)
    public string? NombreCliente { get; set; }
    public DateTime? FechaPago { get; set; }

    // Fecha en formato ISO con "Z" (UTC) para que el JavaScript calcule bien la cuenta regresiva
    public string FechaExpiracionIso =>
        FechaExpiracion.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
}