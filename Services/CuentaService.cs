using Microsoft.EntityFrameworkCore;
using PagoDigital.Data;
using PagoDigital.Models;
using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public class CuentaService : ICuentaService
{
    private readonly AppDbContext _contexto;

    public CuentaService(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<decimal> ObtenerSaldoAsync(string usuarioId)
    {
        // AsNoTracking: solo lectura, es más rápido porque EF no vigila los cambios
        return await _contexto.Cuentas
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .Select(c => c.Saldo)
            .FirstOrDefaultAsync();
    }

    public async Task<List<MovimientoViewModel>> ObtenerMovimientosAsync(string usuarioId, int? cantidad = null)
    {
        // El filtro por usuario garantiza que cada cliente solo vea sus propios movimientos (RNF-07)
        var consulta = _contexto.Movimientos
            .AsNoTracking()
            .Where(m => m.Cuenta.UsuarioId == usuarioId)
            .OrderByDescending(m => m.FechaMovimiento)   // del más reciente al más antiguo (RF-07)
            .ThenByDescending(m => m.Id)
            .AsQueryable();

        if (cantidad.HasValue)
        {
            consulta = consulta.Take(cantidad.Value);
        }

        var movimientos = await consulta.ToListAsync();

        // Se convierten a ViewModel para no exponer las entidades a las vistas
        return movimientos.Select(m => new MovimientoViewModel
        {
            Fecha = m.FechaMovimiento,
            Tipo = ObtenerTextoTipo(m.Tipo),
            Monto = m.Monto,
            SaldoResultante = m.SaldoResultante,
            EsIngreso = m.Tipo != TipoMovimiento.PagoRealizado
        }).ToList();
    }

    private static string ObtenerTextoTipo(TipoMovimiento tipo) => tipo switch
    {
        TipoMovimiento.Recarga => "Recarga",
        TipoMovimiento.PagoRealizado => "Pago realizado",
        TipoMovimiento.CobroRecibido => "Cobro recibido",
        _ => tipo.ToString()
    };
}