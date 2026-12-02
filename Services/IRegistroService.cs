using Microsoft.AspNetCore.Identity;
using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public interface IRegistroService
{
    Task<IdentityResult> RegistrarAsync(RegistroViewModel modelo);
}