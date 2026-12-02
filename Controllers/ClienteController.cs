using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;
using PagoDigital.Services;
using PagoDigital.ViewModels;

namespace PagoDigital.Controllers;

// Solo los usuarios con rol Cliente pueden entrar a este controlador
[Authorize(Roles = Roles.Cliente)]
public class ClienteController : Controller
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly ICuentaService _cuentaService;
    private readonly IRecargaService _recargaService;

    public ClienteController(
        UserManager<Usuario> gestorUsuarios,
        ICuentaService cuentaService,
        IRecargaService recargaService)
    {
        _gestorUsuarios = gestorUsuarios;
        _cuentaService = cuentaService;
        _recargaService = recargaService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var usuario = await _gestorUsuarios.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        var modelo = new PanelClienteViewModel
        {
            NombreCompleto = usuario.NombreCompleto,
            Saldo = await _cuentaService.ObtenerSaldoAsync(usuario.Id),
            UltimosMovimientos = await _cuentaService.ObtenerMovimientosAsync(usuario.Id, 5)
        };

        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> Recargar()
    {
        var usuarioId = _gestorUsuarios.GetUserId(User);
        if (usuarioId is null)
        {
            return Challenge();
        }

        return View(new RecargaViewModel { SaldoActual = await _cuentaService.ObtenerSaldoAsync(usuarioId) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recargar(RecargaViewModel modelo)
    {
        var usuarioId = _gestorUsuarios.GetUserId(User);
        if (usuarioId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            modelo.SaldoActual = await _cuentaService.ObtenerSaldoAsync(usuarioId);
            return View(modelo);
        }

        var resultado = await _recargaService.RecargarAsync(usuarioId, modelo.Monto.GetValueOrDefault());
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            modelo.SaldoActual = await _cuentaService.ObtenerSaldoAsync(usuarioId);
            return View(modelo);
        }

        // Patrón Post-Redirect-Get: al redirigir, si el usuario refresca la página (F5)
        // no se vuelve a enviar el formulario ni se repite la recarga.
        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Historial()
    {
        var usuarioId = _gestorUsuarios.GetUserId(User);
        if (usuarioId is null)
        {
            return Challenge();
        }

        var movimientos = await _cuentaService.ObtenerMovimientosAsync(usuarioId);
        return View(movimientos);
    }
}