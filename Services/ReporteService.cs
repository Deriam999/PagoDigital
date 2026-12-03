using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PagoDigital.Data;
using PagoDigital.Models;
using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public class ReporteService : IReporteService
{
    private readonly AppDbContext _contexto;
    private readonly ICobroService _cobroService;

    public ReporteService(AppDbContext contexto, ICobroService cobroService)
    {
        _contexto = contexto;
        _cobroService = cobroService;
    }

    // Reporte 1: cantidad de cobros en cada estado, dentro de un rango de fechas
    public async Task<List<FilaCobrosPorEstadoViewModel>> ObtenerCobrosPorEstadoAsync(string conductorId, FiltroFechasViewModel filtro)
    {
        // Se actualizan los vencidos para que los conteos estén al día
        await _cobroService.ExpirarCobrosVencidosAsync();

        // RF-18: los reportes solo muestran información del conductor que inició sesión
        var consulta = AplicarRango(
            _contexto.Cobros.AsNoTracking().Where(c => c.ConductorId == conductorId), filtro);

        // GROUP BY en SQL Server: la base de datos hace el conteo
        var datos = await consulta
            .GroupBy(c => c.Estado)
            .Select(g => new { Estado = g.Key, Cantidad = g.Count(), Monto = g.Sum(c => c.Monto) })
            .ToListAsync();

        var porEstado = datos.ToDictionary(d => d.Estado);

        // Se muestran los 5 estados, incluso los que tienen 0 cobros
        return Enum.GetValues<EstadoCobro>().Select(estado =>
        {
            porEstado.TryGetValue(estado, out var fila);
            return new FilaCobrosPorEstadoViewModel
            {
                Estado = estado,
                Cantidad = fila?.Cantidad ?? 0,
                MontoTotal = fila?.Monto ?? 0m
            };
        }).ToList();
    }

    // Reporte 2: total recaudado por día, semana o mes
    public async Task<List<FilaIngresoViewModel>> ObtenerIngresosPorPeriodoAsync(string conductorId, FiltroIngresosViewModel filtro)
    {
        var consulta = AplicarRango(
            _contexto.Pagos.AsNoTracking().Where(p => p.Cobro.ConductorId == conductorId), filtro);

        var pagos = await consulta
            .Select(p => new { p.FechaPago, p.Monto })
            .ToListAsync();

        // La agrupación se hace en memoria, con la fecha en hora local, para que un pago hecho
        // a las 8 p. m. no cuente como del día siguiente (en UTC ya sería otro día).
        return pagos
            .Select(p => new { Fecha = p.FechaPago.ToLocalTime(), p.Monto })
            .GroupBy(p => ObtenerInicioPeriodo(p.Fecha, filtro.Agrupacion))
            .OrderBy(g => g.Key)
            .Select(g => new FilaIngresoViewModel
            {
                Periodo = ObtenerEtiqueta(g.Key, filtro.Agrupacion),
                CantidadPagos = g.Count(),
                Total = g.Sum(p => p.Monto)
            })
            .ToList();
    }

    // Reporte 3: detalle de los pagos recibidos
    public async Task<List<PagoRecibidoViewModel>> ObtenerPagosRecibidosAsync(string conductorId, FiltroFechasViewModel filtro)
    {
        var consulta = AplicarRango(
            _contexto.Pagos.AsNoTracking().Where(p => p.Cobro.ConductorId == conductorId), filtro);

        return await consulta
            .OrderByDescending(p => p.FechaPago)
            .Select(p => new PagoRecibidoViewModel
            {
                FechaPago = p.FechaPago,
                Codigo = p.Cobro.Codigo,
                NombreCliente = p.Cliente.NombreCompleto,
                Monto = p.Monto,
                EstaValidado = p.Cobro.Estado == EstadoCobro.Validado
            })
            .ToListAsync();
    }

    // RF-20: el mismo reporte 3, convertido a un archivo CSV
    public async Task<byte[]> GenerarCsvPagosRecibidosAsync(string conductorId, FiltroFechasViewModel filtro)
    {
        var pagos = await ObtenerPagosRecibidosAsync(conductorId, filtro);

        var encabezados = new[] { "Fecha de pago", "Código", "Cliente", "Monto", "Estado de validación" };

        var filas = pagos.Select(p => (IReadOnlyList<string>)new[]
        {
            p.FechaPago.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            GeneradorCsv.ComoTexto(p.Codigo),
            p.NombreCliente,
            p.Monto.ToString("0.00", CultureInfo.InvariantCulture),
            p.TextoValidacion
        });

        return GeneradorCsv.Generar(encabezados, filas);
    }

    // Filtro por fechas de los cobros (por fecha de creación)
    private static IQueryable<Cobro> AplicarRango(IQueryable<Cobro> consulta, FiltroFechasViewModel filtro)
    {
        if (filtro.Desde.HasValue)
        {
            var desdeUtc = ConversorFechas.DiaLocalAUtc(filtro.Desde.Value);
            consulta = consulta.Where(c => c.FechaCreacion >= desdeUtc);
        }

        if (filtro.Hasta.HasValue)
        {
            // "Hasta" incluye todo ese día: se compara contra el inicio del día siguiente
            var hastaUtc = ConversorFechas.DiaLocalAUtc(filtro.Hasta.Value.AddDays(1));
            consulta = consulta.Where(c => c.FechaCreacion < hastaUtc);
        }

        return consulta;
    }

    // Filtro por fechas de los pagos (por fecha de pago)
    private static IQueryable<Pago> AplicarRango(IQueryable<Pago> consulta, FiltroFechasViewModel filtro)
    {
        if (filtro.Desde.HasValue)
        {
            var desdeUtc = ConversorFechas.DiaLocalAUtc(filtro.Desde.Value);
            consulta = consulta.Where(p => p.FechaPago >= desdeUtc);
        }

        if (filtro.Hasta.HasValue)
        {
            var hastaUtc = ConversorFechas.DiaLocalAUtc(filtro.Hasta.Value.AddDays(1));
            consulta = consulta.Where(p => p.FechaPago < hastaUtc);
        }

        return consulta;
    }

    private static DateTime ObtenerInicioPeriodo(DateTime fecha, AgrupacionIngresos agrupacion) => agrupacion switch
    {
        // La semana empieza el lunes
        AgrupacionIngresos.Semana => fecha.Date.AddDays(-(((int)fecha.DayOfWeek + 6) % 7)),
        AgrupacionIngresos.Mes => new DateTime(fecha.Year, fecha.Month, 1),
        _ => fecha.Date
    };

    private static string ObtenerEtiqueta(DateTime inicio, AgrupacionIngresos agrupacion) => agrupacion switch
    {
        AgrupacionIngresos.Semana => $"Semana del {inicio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}",
        AgrupacionIngresos.Mes => inicio.ToString("MMMM yyyy", new CultureInfo("es-GT")),
        _ => inicio.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
    };
}