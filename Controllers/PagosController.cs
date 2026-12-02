using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;
using PagoDigital.Services;
using PagoDigital.ViewModels;

namespace PagoDigital.Controllers;

// Solo los clientes pueden pagar
[Authorize(Roles = Roles.Cliente)]
public class PagosController : Controller
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly IPagoService _pagoService;

    public PagosController(UserManager<Usuario> gestorUsuarios, IPagoService pagoService)
    {
        _gestorUsuarios = gestorUsuarios;
        _pagoService = pagoService;
    }

    // Pantalla donde se escribe el código
    [HttpGet]
    public IActionResult Index()
    {
        return View(new CodigoPagoViewModel());
    }

    // Valida el código y muestra el detalle antes de pagar
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verificar(CodigoPagoViewModel modelo)
    {
        var clienteId = _gestorUsuarios.GetUserId(User);
        if (clienteId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(Index), modelo);
        }

        var resultado = await _pagoService.VerificarCodigoAsync(clienteId, modelo.Codigo);
        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return View(nameof(Index), modelo);
        }

        return View("Confirmar", resultado.Valor);
    }

    // El cliente confirmó: se ejecuta el pago
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(CodigoPagoViewModel modelo)
    {
        var clienteId = _gestorUsuarios.GetUserId(User);
        if (clienteId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "El código no es válido.";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _pagoService.PagarAsync(clienteId, modelo.Codigo);
        if (!resultado.Exito)
        {
            TempData["Error"] = resultado.Mensaje;
            return RedirectToAction(nameof(Index));
        }

        // Post-Redirect-Get: si el usuario refresca la página, no se repite el pago
        TempData["Exito"] = resultado.Mensaje;
        return RedirectToAction("Index", "Cliente");
    }
}