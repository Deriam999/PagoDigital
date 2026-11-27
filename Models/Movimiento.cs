namespace PagoDigital.Models;

public class Movimiento
{
    public int Id { get; set; }

    public int CuentaId { get; set; }
    public Cuenta Cuenta { get; set; } = null!;

    public TipoMovimiento Tipo { get; set; }
    public decimal Monto { get; set; }

    // Foto del saldo justo después del movimiento (sirve para auditar)
    public decimal SaldoResultante { get; set; }

    public DateTime FechaMovimiento { get; set; } = DateTime.UtcNow;
}