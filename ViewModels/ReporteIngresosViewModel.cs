namespace PagoDigital.ViewModels;

public class FilaIngresoViewModel
{
    public string Periodo { get; set; } = string.Empty;
    public int CantidadPagos { get; set; }
    public decimal Total { get; set; }
}

public class ReporteIngresosViewModel
{
    public FiltroIngresosViewModel Filtro { get; set; } = new();
    public List<FilaIngresoViewModel> Filas { get; set; } = new();
}