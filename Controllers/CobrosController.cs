using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;
using PagoDigital.Services;
using PagoDigital.ViewModels;

namespace PagoDigital.Controllers;

// Solo los usuarios con rol Conductor pueden entrar a este controlador
[Authorize(Roles = Roles.Conductor)]
public class CobrosController : Controller
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly ICobroService _cobroService;

    public CobrosController(UserManager<Usuario> gestorUsuarios, ICobroService cobroService)
    {
        _gestorUsuarios = gestorUsuarios;
        _cobroService = cobroService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(FiltroCobrosViewModel filtro)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var modelo = new ListaCobrosViewModel
        {
            Filtro = filtro,
            Cobros = await _cobroService.ListarCobrosAsync(conductorId, filtro)
        };

        return View(modelo);
    }

    [HttpGet]
    public IActionResult Crear()
    {
        return View(new CrearCobroViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(CrearCobroViewModel modelo)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var resultado = await _cobroService.CrearCobroAsync(
            conductorId, modelo.Monto.GetValueOrDefault(), modelo.Descripcion);

        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return View(modelo);
        }

        // Post-Redirect-Get: evita crear cobros duplicados si se refresca la página
        return RedirectToAction(nameof(Detalle), new { id = resultado.Valor });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var cobro = await _cobroService.ObtenerDetalleAsync(conductorId, id);

        // Si el cobro no existe o es de otro conductor, la respuesta es la misma (404):
        // así no se revela que ese cobro existe.
        if (cobro is null)
        {
            return NotFound();
        }

        return View(cobro);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var resultado = await _cobroService.CancelarCobroAsync(conductorId, id);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Validar(int id)
    {
        var conductorId = _gestorUsuarios.GetUserId(User);
        if (conductorId is null)
        {
            return Challenge();
        }

        var resultado = await _cobroService.ValidarPagoAsync(conductorId, id);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Mensaje;

        return RedirectToAction(nameof(Detalle), new { id });
    }
}