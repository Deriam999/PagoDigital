using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public interface ICuentaService
{
    Task<decimal> ObtenerSaldoAsync(string usuarioId);
    Task<List<MovimientoViewModel>> ObtenerMovimientosAsync(string usuarioId, int? cantidad = null);
}