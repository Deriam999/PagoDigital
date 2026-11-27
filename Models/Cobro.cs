using System.ComponentModel.DataAnnotations;

namespace PagoDigital.Models;

public class Cobro
{
    public int Id { get; set; }

    public string ConductorId { get; set; } = string.Empty;
    public Usuario Conductor { get; set; } = null!;

    public string Descripcion { get; set; } = string.Empty;
    public decimal Monto { get; set; }

    // string y no int: así se conservan los ceros a la izquierda (ej. "004821")
    public string Codigo { get; set; } = string.Empty;

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime FechaExpiracion { get; set; }
    public DateTime? FechaValidacion { get; set; }

    public EstadoCobro Estado { get; set; } = EstadoCobro.Pendiente;

    public Pago? Pago { get; set; }

    // Evita que dos pagos simultáneos con el mismo código se apliquen a la vez
    [Timestamp]
    public byte[] VersionFila { get; set; } = Array.Empty<byte>();
}