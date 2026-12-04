using Microsoft.AspNetCore.Identity;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Services;

// Se validan las credenciales del login contra la tabla Usuarios.
public class AuthService(IUsuarioRepository usuarios, IPasswordHasher<Usuario> hasher)
{
    // Hash de una contraseña cualquiera. Se usa cuando el usuario no existe, para que la respuesta tarde
    // lo mismo que con un usuario real y no se pueda adivinar qué nombres de usuario existen.
    private static readonly string HashFicticio =
        new PasswordHasher<Usuario>().HashPassword(new Usuario(), "contrasena-ficticia");

    // Devuelve el usuario si el nombre y la contraseña son correctos y está activo; si no, null.
    public async Task<Usuario?> ValidarCredencialesAsync(string nombreUsuario, string contrasena, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrEmpty(contrasena))
            return null;

        var usuario = await usuarios.GetByNombreUsuarioAsync(nombreUsuario, ct);

        if (usuario is null)
        {
            hasher.VerifyHashedPassword(new Usuario(), HashFicticio, contrasena);
            return null;
        }

        var resultado = hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, contrasena);

        if (resultado == PasswordVerificationResult.Failed || !usuario.Activo)
            return null;

        // Si el hash fue creado con una configuración antigua, se vuelve a cifrar con la actual.
        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.PasswordHash = hasher.HashPassword(usuario, contrasena);
            await usuarios.UpdateAsync(usuario, ct);
        }

        return usuario;
    }
}
