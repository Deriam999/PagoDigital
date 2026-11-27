namespace PagoDigital.Models;

public class Pago
{
    public int Id { get; set; }

    public int CobroId { get; set; }
    public Cobro Cobro { get; set; } = null!;

    public string ClienteId { get; set; } = string.Empty;
    public Usuario Cliente { get; set; } = null!;

    public decimal Monto { get; set; }
    public DateTime FechaPago { get; set; } = DateTime.UtcNow;
}