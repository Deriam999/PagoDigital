using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;

namespace PagoDigital.Controllers;

// Solo los usuarios con rol Conductor pueden entrar a este controlador
[Authorize(Roles = Roles.Conductor)]
public class ConductorController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}