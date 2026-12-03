namespace PagoDigital.ViewModels;

public class PagoRecibidoViewModel
{
    public DateTime FechaPago { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string NombreCliente { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public bool EstaValidado { get; set; }

    public string TextoValidacion => EstaValidado ? "Validado" : "Pendiente de validar";
}

public class ReportePagosRecibidosViewModel
{
    public FiltroFechasViewModel Filtro { get; set; } = new();
    public List<PagoRecibidoViewModel> Pagos { get; set; } = new();
}