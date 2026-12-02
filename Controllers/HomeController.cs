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

    // Sin [Authorize] a propósito: la página de error debe verse aunque no haya sesión
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}