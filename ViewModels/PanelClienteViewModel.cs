namespace PagoDigital.ViewModels;

public class PanelClienteViewModel
{
    public string NombreCompleto { get; set; } = string.Empty;
    public decimal Saldo { get; set; }
    public List<MovimientoViewModel> UltimosMovimientos { get; set; } = new();
}