namespace PagoDigital.ViewModels;

public class MovimientoViewModel
{
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public decimal SaldoResultante { get; set; }

    // true si el dinero entra a la cuenta, false si sale
    public bool EsIngreso { get; set; }
}