using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PagoDigital.Data;
using PagoDigital.Models;
using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public class PagoService : IPagoService
{
    private const int MaximoReintentos = 3;

    // Mensaje único para código inexistente, vencido o ya usado: no revela datos del cobro (RF-11)
    private const string MensajeCodigoInvalido = "El código no es válido, ya venció o ya fue utilizado.";

    private readonly AppDbContext _contexto;
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly ICobroService _cobroService;
    private readonly IControlIntentosService _controlIntentos;
    private readonly ILogger<PagoService> _logger;

    public PagoService(
        AppDbContext contexto,
        UserManager<Usuario> gestorUsuarios,
        ICobroService cobroService,
        IControlIntentosService controlIntentos,
        ILogger<PagoService> logger)
    {
        _contexto = contexto;
        _gestorUsuarios = gestorUsuarios;
        _cobroService = cobroService;
        _controlIntentos = controlIntentos;
        _logger = logger;
    }

    // Paso 1 del pago: el cliente escribió un código y se le muestra el detalle para confirmar (RF-11)
    public async Task<ResultadoOperacion<CobroPorPagarViewModel>> VerificarCodigoAsync(string clienteId, string codigo)
    {
        if (EstaBloqueado(clienteId, out var mensajeBloqueo))
        {
            return ResultadoOperacion<CobroPorPagarViewModel>.Fallo(mensajeBloqueo);
        }

        await _cobroService.ExpirarCobrosVencidosAsync();

        var (cobro, error) = await ValidarCobroAsync(clienteId, codigo);
        if (cobro is null)
        {
            return ResultadoOperacion<CobroPorPagarViewModel>.Fallo(error!);
        }

        var saldo = await _contexto.Cuentas
            .AsNoTracking()
            .Where(c => c.UsuarioId == clienteId)
            .Select(c => c.Saldo)
            .FirstOrDefaultAsync();

        return ResultadoOperacion<CobroPorPagarViewModel>.Correcto(new CobroPorPagarViewModel
        {
            Codigo = cobro.Codigo,
            NombreConductor = cobro.Conductor.NombreCompleto,
            Descripcion = cobro.Descripcion,
            Monto = cobro.Monto,
            SaldoActual = saldo
        });
    }

    // Paso 2 del pago: el cliente confirmó. Aquí se mueve el dinero.
    public async Task<ResultadoOperacion> PagarAsync(string clienteId, string codigo)
    {
        if (EstaBloqueado(clienteId, out var mensajeBloqueo))
        {
            return ResultadoOperacion.Fallo(mensajeBloqueo);
        }

        await _cobroService.ExpirarCobrosVencidosAsync();

        for (var intento = 1; intento <= MaximoReintentos; intento++)
        {
            try
            {
                return await EjecutarPagoAsync(clienteId, codigo);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Otra operación modificó el cobro o una de las cuentas al mismo tiempo.
                // Se descartan los datos leídos y se reintenta con datos frescos. Si el cobro ya
                // fue pagado por otra petición, el reintento lo rechaza como código ya utilizado.
                _logger.LogWarning(ex, "Conflicto de concurrencia al pagar. Intento {Intento}", intento);
                _contexto.ChangeTracker.Clear();
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Error de base de datos al pagar. Cliente {ClienteId}", clienteId);
                return ResultadoOperacion.Fallo("No se pudo completar el pago. No se descontó ningún dinero.");
            }
        }

        return ResultadoOperacion.Fallo("No se pudo procesar el pago por exceso de operaciones simultáneas. Intente de nuevo.");
    }

    private async Task<ResultadoOperacion> EjecutarPagoAsync(string clienteId, string codigo)
    {
        // Transacción (RF-13): o se hacen todas las operaciones de abajo, o no se hace ninguna.
        // Si se sale sin hacer Commit (por un return o una excepción), se revierte sola.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        // Se vuelve a validar todo: entre "verificar" y "confirmar" el cobro pudo vencer,
        // cancelarse o ser pagado por otra persona. Nunca se confía en lo que mostró la pantalla anterior.
        var (cobro, error) = await ValidarCobroAsync(clienteId, codigo);
        if (cobro is null)
        {
            return ResultadoOperacion.Fallo(error!);
        }

        var cuentaCliente = await _contexto.Cuentas.FirstOrDefaultAsync(c => c.UsuarioId == clienteId);
        var cuentaConductor = await _contexto.Cuentas.FirstOrDefaultAsync(c => c.UsuarioId == cobro.ConductorId);

        if (cuentaCliente is null || cuentaConductor is null)
        {
            _logger.LogError("Falta una cuenta para el pago del cobro {CobroId}", cobro.Id);
            return ResultadoOperacion.Fallo("No se pudo completar el pago. Contacte al administrador.");
        }

        // RF-12: validación de fondos. El monto sale del cobro guardado en la base de datos,
        // nunca de un dato enviado por el navegador.
        if (cuentaCliente.Saldo < cobro.Monto)
        {
            return ResultadoOperacion.Fallo(
                $"Saldo insuficiente: su saldo es ${cuentaCliente.Saldo:N2} y el cobro es de ${cobro.Monto:N2}. Recargue su saldo e intente de nuevo.");
        }

        var ahora = DateTime.UtcNow;

        // Se descuenta al cliente y se acredita al conductor
        cuentaCliente.Saldo -= cobro.Monto;
        cuentaCliente.FechaUltimaActualizacion = ahora;
        cuentaConductor.Saldo += cobro.Monto;
        cuentaConductor.FechaUltimaActualizacion = ahora;

        // RF-14: al pasar a Pagado, el código ya no puede usarse otra vez
        cobro.Estado = EstadoCobro.Pagado;

        var pago = new Pago
        {
            CobroId = cobro.Id,
            ClienteId = clienteId,
            Monto = cobro.Monto,
            FechaPago = ahora
        };
        _contexto.Pagos.Add(pago);

        // RNF-09: un movimiento para cada cuenta, con el saldo resultante
        _contexto.Movimientos.Add(new Movimiento
        {
            CuentaId = cuentaCliente.Id,
            Tipo = TipoMovimiento.PagoRealizado,
            Monto = cobro.Monto,
            SaldoResultante = cuentaCliente.Saldo,
            FechaMovimiento = ahora
        });
        _contexto.Movimientos.Add(new Movimiento
        {
            CuentaId = cuentaConductor.Id,
            Tipo = TipoMovimiento.CobroRecibido,
            Monto = cobro.Monto,
            SaldoResultante = cuentaConductor.Saldo,
            FechaMovimiento = ahora
        });

        // Si otra petición modificó el cobro o una cuenta desde que se leyeron (VersionFila),
        // esta línea lanza DbUpdateConcurrencyException y no se guarda nada.
        await _contexto.SaveChangesAsync();
        await transaccion.CommitAsync();

        _controlIntentos.Reiniciar(clienteId);

        _logger.LogInformation(
            "Pago {PagoId} realizado: cliente {ClienteId} pagó ${Monto} al conductor {ConductorId} (cobro {CobroId})",
            pago.Id, clienteId, cobro.Monto, cobro.ConductorId, cobro.Id);

        return ResultadoOperacion.Correcto(
            $"Pago de ${cobro.Monto:N2} a {cobro.Conductor.NombreCompleto} realizado. Su nuevo saldo es ${cuentaCliente.Saldo:N2}.");
    }

    // Revisa que el código corresponda a un cobro que este cliente puede pagar.
    // Devuelve el cobro, o null con el mensaje de error.
    private async Task<(Cobro? Cobro, string? Error)> ValidarCobroAsync(string clienteId, string codigo)
    {
        // Solo se buscan cobros Pendientes: así un cobro ya pagado, cancelado o expirado no se puede usar
        var cobro = await _contexto.Cobros
            .Include(c => c.Conductor)
            .FirstOrDefaultAsync(c => c.Codigo == codigo && c.Estado == EstadoCobro.Pendiente);

        // También se compara la fecha, por si venció hace un instante y todavía no se marcó como Expirado
        if (cobro is null || cobro.FechaExpiracion <= DateTime.UtcNow)
        {
            _controlIntentos.RegistrarFallo(clienteId);
            _logger.LogWarning("Código inválido o vencido ingresado por el usuario {ClienteId}", clienteId);
            return (null, MensajeCodigoInvalido);
        }

        // RF-15: no se puede pagar un cobro propio
        if (cobro.ConductorId == clienteId)
        {
            _logger.LogWarning("El usuario {ClienteId} intentó pagar un cobro propio ({CobroId})", clienteId, cobro.Id);
            return (null, "No puede pagar un cobro creado por usted.");
        }

        // RF-15: el cobro debe ser de un usuario con rol Conductor
        if (!await _gestorUsuarios.IsInRoleAsync(cobro.Conductor, Roles.Conductor))
        {
            _logger.LogWarning("El usuario {ClienteId} intentó pagar un cobro de un usuario que no es Conductor ({CobroId})", clienteId, cobro.Id);
            return (null, "Este cobro no puede ser pagado.");
        }

        return (cobro, null);
    }

    private bool EstaBloqueado(string clienteId, out string mensaje)
    {
        if (_controlIntentos.EstaBloqueado(clienteId, out var restante))
        {
            var minutos = Math.Ceiling(restante.TotalMinutes);
            mensaje = $"Demasiados intentos con códigos incorrectos. Intente de nuevo en {minutos} minuto(s).";
            return true;
        }

        mensaje = string.Empty;
        return false;
    }
}