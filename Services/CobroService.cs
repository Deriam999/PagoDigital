using System.Linq.Expressions;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using PagoDigital.Data;
using PagoDigital.Models;
using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public class CobroService : ICobroService
{
    private const int MaximoIntentosCodigo = 5;

    private readonly AppDbContext _contexto;
    private readonly ILogger<CobroService> _logger;

    // Convierte un Cobro en CobroViewModel directamente en la consulta SQL:
    // solo se leen las columnas necesarias y no se exponen las entidades.
    private static readonly Expression<Func<Cobro, CobroViewModel>> _proyeccion = c => new CobroViewModel
    {
        Id = c.Id,
        Codigo = c.Codigo,
        Descripcion = c.Descripcion,
        Monto = c.Monto,
        FechaCreacion = c.FechaCreacion,
        FechaExpiracion = c.FechaExpiracion,
        Estado = c.Estado,
        NombreCliente = c.Pago != null ? c.Pago.Cliente.NombreCompleto : null,
        FechaPago = c.Pago != null ? c.Pago.FechaPago : (DateTime?)null
    };

    public CobroService(AppDbContext contexto, ILogger<CobroService> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    // Pasa a Expirado todo cobro Pendiente cuya vigencia terminó (RF-09).
    // Es una sola sentencia UPDATE en SQL Server, sin cargar los cobros en memoria.
    public async Task ExpirarCobrosVencidosAsync()
    {
        var ahora = DateTime.UtcNow;

        await _contexto.Cobros
            .Where(c => c.Estado == EstadoCobro.Pendiente && c.FechaExpiracion <= ahora)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, EstadoCobro.Expirado));
    }

    public async Task<ResultadoOperacion<int>> CrearCobroAsync(string conductorId, decimal monto, string descripcion)
    {
        // El servidor vuelve a validar, aunque el formulario ya lo hizo
        var minimo = (decimal)ReglasCobro.MontoMinimo;
        var maximo = (decimal)ReglasCobro.MontoMaximo;

        if (monto < minimo || monto > maximo)
        {
            return ResultadoOperacion<int>.Fallo($"El monto debe estar entre ${minimo:N2} y ${maximo:N2}.");
        }

        if (decimal.Round(monto, 2) != monto)
        {
            return ResultadoOperacion<int>.Fallo("El monto no puede tener más de 2 decimales.");
        }

        descripcion = (descripcion ?? string.Empty).Trim();
        if (descripcion.Length == 0 || descripcion.Length > 200)
        {
            return ResultadoOperacion<int>.Fallo("La descripción es obligatoria y no puede superar los 200 caracteres.");
        }

        // Libera los códigos de cobros vencidos para que puedan volver a usarse
        await ExpirarCobrosVencidosAsync();

        for (var intento = 0; intento < MaximoIntentosCodigo; intento++)
        {
            var codigo = GenerarCodigo();

            // Primera defensa: el código no debe repetirse entre cobros Pendientes
            var codigoEnUso = await _contexto.Cobros
                .AnyAsync(c => c.Codigo == codigo && c.Estado == EstadoCobro.Pendiente);
            if (codigoEnUso)
            {
                continue;
            }

            var ahora = DateTime.UtcNow;
            var cobro = new Cobro
            {
                ConductorId = conductorId,
                Descripcion = descripcion,
                Monto = monto,
                Codigo = codigo,
                FechaCreacion = ahora,
                FechaExpiracion = ahora.AddMinutes(ReglasCobro.MinutosVigencia),
                Estado = EstadoCobro.Pendiente
            };

            _contexto.Cobros.Add(cobro);

            try
            {
                await _contexto.SaveChangesAsync();
                return ResultadoOperacion<int>.Correcto(cobro.Id, "Cobro creado correctamente.");
            }
            catch (DbUpdateException ex)
            {
                // Segunda defensa: el índice único de la base de datos. Pasa si otro conductor
                // generó el mismo código en el mismo instante. Se descarta y se prueba otro código.
                _logger.LogWarning(ex, "Conflicto al guardar el cobro con el código generado. Intento {Intento}", intento + 1);
                _contexto.Entry(cobro).State = EntityState.Detached;
            }
        }

        return ResultadoOperacion<int>.Fallo("No se pudo generar un código único. Intente de nuevo.");
    }

    public async Task<ResultadoOperacion> CancelarCobroAsync(string conductorId, int cobroId)
    {
        await ExpirarCobrosVencidosAsync();

        // Se filtra por conductor: un conductor no puede cancelar cobros de otro (RNF-07)
        var cobro = await _contexto.Cobros
            .FirstOrDefaultAsync(c => c.Id == cobroId && c.ConductorId == conductorId);

        if (cobro is null)
        {
            return ResultadoOperacion.Fallo("No se encontró el cobro.");
        }

        // RF-10: solo se puede cancelar un cobro Pendiente (uno Pagado o Validado no)
        if (cobro.Estado != EstadoCobro.Pendiente)
        {
            return ResultadoOperacion.Fallo($"Solo se puede cancelar un cobro Pendiente. Estado actual: {cobro.Estado}.");
        }

        cobro.Estado = EstadoCobro.Cancelado;

        try
        {
            await _contexto.SaveChangesAsync();
            return ResultadoOperacion.Correcto("El cobro fue cancelado.");
        }
        catch (DbUpdateConcurrencyException)
        {
            // Mientras se cancelaba, el cobro cambió (por ejemplo, el cliente lo pagó justo en ese momento)
            return ResultadoOperacion.Fallo("El cobro cambió de estado mientras se cancelaba. Revise su estado actual.");
        }
    }

    // RF-16: el conductor confirma que recibió el pago (Pagado pasa a Validado)
    public async Task<ResultadoOperacion> ValidarPagoAsync(string conductorId, int cobroId)
    {
        // Se filtra por conductor: solo quien creó el cobro puede validarlo (RNF-07)
        var cobro = await _contexto.Cobros
            .FirstOrDefaultAsync(c => c.Id == cobroId && c.ConductorId == conductorId);

        if (cobro is null)
        {
            return ResultadoOperacion.Fallo("No se encontró el cobro.");
        }

        // Solo un cobro en estado Pagado puede pasar a Validado
        if (cobro.Estado != EstadoCobro.Pagado)
        {
            return ResultadoOperacion.Fallo($"Solo se puede validar un cobro en estado Pagado. Estado actual: {cobro.Estado}.");
        }

        cobro.Estado = EstadoCobro.Validado;
        cobro.FechaValidacion = DateTime.UtcNow;

        try
        {
            await _contexto.SaveChangesAsync();

            // RNF-09: queda registrado quién validó y cuándo
            _logger.LogInformation("Cobro {CobroId} validado por el conductor {ConductorId}", cobroId, conductorId);
            return ResultadoOperacion.Correcto("Pago validado correctamente.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ResultadoOperacion.Fallo("El cobro cambió mientras se validaba. Revise su estado actual.");
        }
    }

    public async Task<CobroViewModel?> ObtenerDetalleAsync(string conductorId, int cobroId)
    {
        await ExpirarCobrosVencidosAsync();

        return await _contexto.Cobros
            .AsNoTracking()
            .Where(c => c.Id == cobroId && c.ConductorId == conductorId)
            .Select(_proyeccion)
            .FirstOrDefaultAsync();
    }

    public async Task<List<CobroViewModel>> ListarCobrosAsync(string conductorId, FiltroCobrosViewModel filtro)
    {
        await ExpirarCobrosVencidosAsync();

        var consulta = _contexto.Cobros
            .AsNoTracking()
            .Where(c => c.ConductorId == conductorId);

        if (filtro.Estado.HasValue)
        {
            consulta = consulta.Where(c => c.Estado == filtro.Estado.Value);
        }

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

        return await consulta
            .OrderByDescending(c => c.FechaCreacion)
            .Select(_proyeccion)
            .ToListAsync();
    }

    public async Task<PanelConductorViewModel> ObtenerPanelAsync(string conductorId)
    {
        await ExpirarCobrosVencidosAsync();

        var inicioHoyUtc = DateTime.Today.ToUniversalTime();

        var cobros = _contexto.Cobros
            .AsNoTracking()
            .Where(c => c.ConductorId == conductorId);

        return new PanelConductorViewModel
        {
            CobrosHoy = await cobros.CountAsync(c => c.FechaCreacion >= inicioHoyUtc),
            PendientesVigentes = await cobros.CountAsync(c => c.Estado == EstadoCobro.Pendiente),
            TotalRecaudado = await cobros
                .Where(c => c.Estado == EstadoCobro.Pagado || c.Estado == EstadoCobro.Validado)
                .SumAsync(c => c.Monto)
        };
    }

    // RNF-06: RandomNumberGenerator es un generador criptográficamente seguro.
    // System.Random es predecible y no sirve para códigos de pago.
    private static string GenerarCodigo()
    {
        var numero = RandomNumberGenerator.GetInt32(0, 1_000_000);

        // "D6" rellena con ceros a la izquierda: 4821 se guarda como "004821"
        return numero.ToString("D6");
    }
}