namespace PagoDigital.Models;

public class Recarga
{
    public int Id { get; set; }

    public int CuentaId { get; set; }
    public Cuenta Cuenta { get; set; } = null!;

    public decimal Monto { get; set; }
    public EstadoRecarga Estado { get; set; }
    public DateTime FechaRecarga { get; set; } = DateTime.UtcNow;
}