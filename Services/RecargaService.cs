using Microsoft.EntityFrameworkCore;
using PagoDigital.Data;
using PagoDigital.Models;

namespace PagoDigital.Services;

public class RecargaService : IRecargaService
{
    private readonly AppDbContext _contexto;
    private readonly ILogger<RecargaService> _logger;

    public RecargaService(AppDbContext contexto, ILogger<RecargaService> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    public async Task<ResultadoOperacion> RecargarAsync(string usuarioId, decimal monto)
    {
        // Defensa en profundidad: el formulario ya valida, pero el servidor vuelve a validar
        // porque la petición se puede manipular desde fuera del navegador.
        var minimo = (decimal)LimitesRecarga.Minimo;
        var maximo = (decimal)LimitesRecarga.Maximo;

        if (monto < minimo || monto > maximo)
        {
            _logger.LogWarning("Recarga rechazada por monto fuera de rango. Usuario {UsuarioId}, monto {Monto}", usuarioId, monto);
            return ResultadoOperacion.Fallo($"El monto debe estar entre ${minimo:N0} y ${maximo:N0}.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            return ResultadoOperacion.Fallo("El monto no puede tener más de 2 decimales.");
        }

        try
        {
            // La cuenta se busca con el id del usuario que inició sesión,
            // nunca con un dato enviado desde el navegador (RNF-05).
            var cuenta = await _contexto.Cuentas.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId);
            if (cuenta is null)
            {
                return ResultadoOperacion.Fallo("No se encontró su cuenta.");
            }

            // El saldo solo se acredita aquí, en el servidor, después de validar
            cuenta.Saldo += monto;
            cuenta.FechaUltimaActualizacion = DateTime.UtcNow;

            _contexto.Recargas.Add(new Recarga
            {
                CuentaId = cuenta.Id,
                Monto = monto,
                Estado = EstadoRecarga.Exitosa
            });

            _contexto.Movimientos.Add(new Movimiento
            {
                CuentaId = cuenta.Id,
                Tipo = TipoMovimiento.Recarga,
                Monto = monto,
                SaldoResultante = cuenta.Saldo
            });

            // SaveChanges guarda los 3 cambios (saldo, recarga y movimiento) en una sola
            // transacción: o se guardan los tres o no se guarda ninguno.
            await _contexto.SaveChangesAsync();

            return ResultadoOperacion.Correcto($"Recarga de ${monto:N2} realizada correctamente.");
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra operación cambió el saldo al mismo tiempo (falló el token VersionFila)
            return ResultadoOperacion.Fallo("Su saldo cambió mientras se procesaba la recarga. Intente de nuevo.");
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Error de base de datos al recargar. Usuario {UsuarioId}", usuarioId);
            return ResultadoOperacion.Fallo("No se pudo completar la recarga. Intente de nuevo.");
        }
    }
}