using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;
using PagoDigital.Services;
using PagoDigital.ViewModels;

namespace PagoDigital.Controllers;

public class AutenticacionController : Controller
{
    private readonly SignInManager<Usuario> _gestorInicioSesion;
    private readonly IRegistroService _registroService;

    public AutenticacionController(
        SignInManager<Usuario> gestorInicioSesion,
        IRegistroService registroService)
    {
        _gestorInicioSesion = gestorInicioSesion;
        _registroService = registroService;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Registro()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        return View(new RegistroViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroViewModel modelo)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        var resultado = await _registroService.RegistrarAsync(modelo);
        if (!resultado.Succeeded)
        {
            foreach (var descripcion in resultado.Errors.Select(e => e.Description).Distinct())
            {
                ModelState.AddModelError(string.Empty, descripcion);
            }
            return View(modelo);
        }

        TempData["Exito"] = "Registro exitoso. Ya puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? urlRetorno = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        ViewData["UrlRetorno"] = urlRetorno;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel modelo, string? urlRetorno = null)
    {
        if (!ModelState.IsValid)
        {
            return View(modelo);
        }

        // lockoutOnFailure: cuenta los intentos fallidos y bloquea temporalmente
        var resultado = await _gestorInicioSesion.PasswordSignInAsync(
            modelo.Correo.Trim(), modelo.Contrasena, modelo.RecordarMe, lockoutOnFailure: true);

        if (resultado.Succeeded)
        {
            // IsLocalUrl evita que un atacante nos use para redirigir a un sitio externo
            if (!string.IsNullOrEmpty(urlRetorno) && Url.IsLocalUrl(urlRetorno))
            {
                return Redirect(urlRetorno);
            }
            return RedirectToAction("Index", "Home");
        }

        if (resultado.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty,
                "Cuenta bloqueada temporalmente por demasiados intentos fallidos. Intente de nuevo en unos minutos.");
            return View(modelo);
        }

        // Mensaje genérico: no revela si el correo existe o si falló la contraseña
        ModelState.AddModelError(string.Empty, "Correo o contraseña incorrectos.");
        return View(modelo);
    }

    // Cerrar sesión es POST con token antifalsificación, para que otro sitio no pueda cerrarla con un enlace
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _gestorInicioSesion.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccesoDenegado()
    {
        return View();
    }
}