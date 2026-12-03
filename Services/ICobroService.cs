using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public interface ICobroService
{
    Task ExpirarCobrosVencidosAsync();
    Task<ResultadoOperacion<int>> CrearCobroAsync(string conductorId, decimal monto, string descripcion);
    Task<ResultadoOperacion> CancelarCobroAsync(string conductorId, int cobroId);
    Task<ResultadoOperacion> ValidarPagoAsync(string conductorId, int cobroId);
    Task<CobroViewModel?> ObtenerDetalleAsync(string conductorId, int cobroId);
    Task<List<CobroViewModel>> ListarCobrosAsync(string conductorId, FiltroCobrosViewModel filtro);
    Task<PanelConductorViewModel> ObtenerPanelAsync(string conductorId);
}