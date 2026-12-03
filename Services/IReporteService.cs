using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public interface IReporteService
{
    Task<List<FilaCobrosPorEstadoViewModel>> ObtenerCobrosPorEstadoAsync(string conductorId, FiltroFechasViewModel filtro);
    Task<List<FilaIngresoViewModel>> ObtenerIngresosPorPeriodoAsync(string conductorId, FiltroIngresosViewModel filtro);
    Task<List<PagoRecibidoViewModel>> ObtenerPagosRecibidosAsync(string conductorId, FiltroFechasViewModel filtro);
    Task<byte[]> GenerarCsvPagosRecibidosAsync(string conductorId, FiltroFechasViewModel filtro);
}