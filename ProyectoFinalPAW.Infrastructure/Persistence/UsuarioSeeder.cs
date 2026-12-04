using Microsoft.AspNetCore.Identity;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Persistence;

public class UsuarioSeeder(IUsuarioRepository usuarios, IPasswordHasher<Usuario> hasher)
{
    // Usuarios predefinidos: (nombre de usuario, nombre completo, contraseña inicial).
    private static readonly (string NombreUsuario, string NombreCompleto, string Contrasena)[] Predefinidos =
    [
        ("admin", "Administrador", "Admin123*"),
    ];

    public async Task SeedAsync(CancellationToken ct = default)
    {
        foreach (var (nombreUsuario, nombreCompleto, contrasena) in Predefinidos)
        {
            if (await usuarios.GetByNombreUsuarioAsync(nombreUsuario, ct) is not null)
                continue;

            var usuario = new Usuario
            {
                NombreUsuario = nombreUsuario,
                NombreCompleto = nombreCompleto
            };
            usuario.PasswordHash = hasher.HashPassword(usuario, contrasena);

            await usuarios.AddAsync(usuario, ct);
        }
    }
}
