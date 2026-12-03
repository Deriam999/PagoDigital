using PagoDigital.Models;

namespace PagoDigital.ViewModels;

public class FilaCobrosPorEstadoViewModel
{
    public EstadoCobro Estado { get; set; }
    public int Cantidad { get; set; }
    public decimal MontoTotal { get; set; }
}

public class ReporteCobrosPorEstadoViewModel
{
    public FiltroFechasViewModel Filtro { get; set; } = new();
    public List<FilaCobrosPorEstadoViewModel> Filas { get; set; } = new();
}