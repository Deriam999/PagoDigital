using Microsoft.AspNetCore.Identity;
using PagoDigital.Data;
using PagoDigital.Models;
using PagoDigital.ViewModels;

namespace PagoDigital.Services;

public class RegistroService : IRegistroService
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly AppDbContext _contexto;
    private readonly ILogger<RegistroService> _logger;

    public RegistroService(
        UserManager<Usuario> gestorUsuarios,
        AppDbContext contexto,
        ILogger<RegistroService> logger)
    {
        _gestorUsuarios = gestorUsuarios;
        _contexto = contexto;
        _logger = logger;
    }

    public async Task<IdentityResult> RegistrarAsync(RegistroViewModel modelo)
    {
        // Lista blanca: solo se aceptan los dos roles del sistema.
        // Nunca se confía en el valor que llega desde el navegador.
        if (modelo.Rol != Roles.Cliente && modelo.Rol != Roles.Conductor)
        {
            return IdentityResult.Failed(new IdentityError { Description = "El rol seleccionado no es válido." });
        }

        // Transacción: se crean usuario, rol y cuenta, o no se crea nada.
        // Si se sale sin hacer Commit, la transacción se revierte sola al liberarse.
        await using var transaccion = await _contexto.Database.BeginTransactionAsync();

        try
        {
            var correo = modelo.Correo.Trim();
            var usuario = new Usuario
            {
                UserName = correo,
                Email = correo,
                NombreCompleto = modelo.NombreCompleto.Trim()
            };

            // Identity guarda la contraseña como hash con sal, nunca en texto plano
            var resultado = await _gestorUsuarios.CreateAsync(usuario, modelo.Contrasena);
            if (!resultado.Succeeded)
            {
                return resultado;
            }

            resultado = await _gestorUsuarios.AddToRoleAsync(usuario, modelo.Rol);
            if (!resultado.Succeeded)
            {
                return resultado;
            }

            // RF-04: cada usuario recibe su cuenta con saldo inicial de 0
            _contexto.Cuentas.Add(new Cuenta { UsuarioId = usuario.Id, Saldo = 0m });
            await _contexto.SaveChangesAsync();

            await transaccion.CommitAsync();
            return IdentityResult.Success;
        }
        catch (Exception ex)
        {
            // El detalle técnico va al log, no al usuario
            _logger.LogError(ex, "Error al registrar el usuario {Correo}", modelo.Correo);
            return IdentityResult.Failed(new IdentityError
            {
                Description = "No se pudo completar el registro. Intente de nuevo."
            });
        }
    }
}