using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public interface IPagoService
{
    Task<ResultadoOperacion<CobroPorPagarViewModel>> VerificarCodigoAsync(string clienteId, string codigo);
    Task<ResultadoOperacion> PagarAsync(string clienteId, string codigo);
}