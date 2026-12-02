using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PagoDigital.Models;
using PagoDigital.Services;

namespace PagoDigital.Controllers;

// Solo los usuarios con rol Conductor pueden entrar a este controlador
[Authorize(Roles = Roles.Conductor)]
public class ConductorController : Controller
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly ICobroService _cobroService;
    private readonly ICuentaService _cuentaService;

    public ConductorController(
        UserManager<Usuario> gestorUsuarios,
        ICobroService cobroService,
        ICuentaService cuentaService)
    {
        _gestorUsuarios = gestorUsuarios;
        _cobroService = cobroService;
        _cuentaService = cuentaService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var usuario = await _gestorUsuarios.GetUserAsync(User);
        if (usuario is null)
        {
            return Challenge();
        }

        var panel = await _cobroService.ObtenerPanelAsync(usuario.Id);
        panel.NombreCompleto = usuario.NombreCompleto;
        panel.Saldo = await _cuentaService.ObtenerSaldoAsync(usuario.Id);

        return View(panel);
    }
}