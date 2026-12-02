namespace PagoDigital.ViewModels;

public class PanelConductorViewModel
{
    public string NombreCompleto { get; set; } = string.Empty;
    public decimal Saldo { get; set; }
    public int CobrosHoy { get; set; }
    public int PendientesVigentes { get; set; }
    public decimal TotalRecaudado { get; set; }
}