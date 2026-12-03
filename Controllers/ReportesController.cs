using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;
using PagoDigital.Services;
using PagoDigital.ViewModels;

namespace PagoDigital.Controllers;

// Solo los conductores ven reportes, y cada uno solo ve los suyos
[Authorize(Roles = Roles.Conductor)]
public class ReportesController : Controller
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly IReporteService _reporteService;

    public ReportesController(UserManager<Usuario> gestorUsuarios, IReporteService reporteService)
    {
        _gestorUsuarios = gestorUsuarios;
        _reporteService = reporteService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> CobrosPorEstado(FiltroFechasViewModel filtro)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var modelo = new ReporteCobrosPorEstadoViewModel { Filtro = filtro };
        if (RangoValido(filtro))
        {
            modelo.Filas = await _reporteService.ObtenerCobrosPorEstadoAsync(conductorId, filtro);
        }

        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> IngresosPorPeriodo(FiltroIngresosViewModel filtro)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var modelo = new ReporteIngresosViewModel { Filtro = filtro };
        if (RangoValido(filtro))
        {
            modelo.Filas = await _reporteService.ObtenerIngresosPorPeriodoAsync(conductorId, filtro);
        }

        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> PagosRecibidos(FiltroFechasViewModel filtro)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var modelo = new ReportePagosRecibidosViewModel { Filtro = filtro };
        if (RangoValido(filtro))
        {
            modelo.Pagos = await _reporteService.ObtenerPagosRecibidosAsync(conductorId, filtro);
        }

        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> ExportarPagosCsv(FiltroFechasViewModel filtro)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        if (!RangoValido(filtro))
        {
            return RedirectToAction(nameof(PagosRecibidos));
        }

        var contenido = await _reporteService.GenerarCsvPagosRecibidosAsync(conductorId, filtro);
        var nombreArchivo = $"pagos-recibidos-{DateTime.Now:yyyyMMdd-HHmmss}.csv";

        return File(contenido, "text/csv", nombreArchivo);
    }

    // La fecha "Desde" no puede ser posterior a "Hasta"
    private bool RangoValido(FiltroFechasViewModel filtro)
    {
        if (filtro.Desde.HasValue && filtro.Hasta.HasValue && filtro.Desde > filtro.Hasta)
        {
            ModelState.AddModelError(string.Empty, "La fecha 'Desde' no puede ser posterior a la fecha 'Hasta'.");
            return false;
        }

        return true;
    }
}