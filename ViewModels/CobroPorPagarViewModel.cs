namespace PagoDigital.ViewModels;

// Datos que ve el Cliente antes de confirmar el pago
public class CobroPorPagarViewModel
{
    public string Codigo { get; set; } = string.Empty;
    public string NombreConductor { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public decimal SaldoActual { get; set; }

    public bool FondosSuficientes => SaldoActual >= Monto;
    public decimal SaldoDespues => SaldoActual - Monto;
}