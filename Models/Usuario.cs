using Microsoft.AspNetCore.Identity;

namespace PagoDigital.Models;

// Hereda de IdentityUser: ya trae Id, Email, PasswordHash (hash con sal), etc.
public class Usuario : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    public Cuenta? Cuenta { get; set; }
}