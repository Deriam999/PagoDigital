using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;

namespace PagoDigital.Controllers;

public class HomeController : Controller
{
    // Punto de entrada: envía a cada usuario a su panel según su rol
    [Authorize]
    public IActionResult Index()
    {
        if (User.IsInRole(Roles.Conductor))
        {
            return RedirectToAction("Index", "Conductor");
        }
        return RedirectToAction("Index", "Cliente");
    }

    // Página para errores inesperados (excepciones). Sin [Authorize] a propósito:
    // debe verse aunque no haya sesión. Solo muestra un código de referencia, nunca el detalle técnico.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Página amigable para códigos como 404 (no encontrado) o 403 (prohibido)
    public IActionResult CodigoEstado(int codigo)
    {
        ViewData["Codigo"] = codigo;
        ViewData["Mensaje"] = codigo switch
        {
            404 => "La página que busca no existe o ya no está disponible.",
            403 => "No tiene permiso para ver esta página.",
            _ => "No pudimos completar su solicitud."
        };

        return View();
    }
}