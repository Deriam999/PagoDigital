namespace PagoDigital.Services;

public interface IRecargaService
{
    Task<ResultadoOperacion> RecargarAsync(string usuarioId, decimal monto);
}