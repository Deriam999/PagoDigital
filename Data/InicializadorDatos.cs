using Microsoft.AspNetCore.Identity;
using PagoDigital.Models;

namespace PagoDigital.Data;

public static class InicializadorDatos
{
    // Crea los roles Cliente y Conductor si todavía no existen
    public static async Task CrearRolesAsync(IServiceProvider proveedorServicios)
    {
        var gestorRoles = proveedorServicios.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var nombreRol in new[] { Roles.Cliente, Roles.Conductor })
        {
            if (!await gestorRoles.RoleExistsAsync(nombreRol))
            {
                await gestorRoles.CreateAsync(new IdentityRole(nombreRol));
            }
        }
    }
}