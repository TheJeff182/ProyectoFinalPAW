using Microsoft.EntityFrameworkCore;
using ProyectoFinalPAW.Core.Entities;
using ProyectoFinalPAW.Core.Interfaces;

namespace ProyectoFinalPAW.Infrastructure.Persistence;

// Se guardan y consultan los usuarios en la tabla Usuarios.
public class UsuarioRepository(AppDbContext db) : IUsuarioRepository
{
    public async Task<Usuario?> GetByNombreUsuarioAsync(string nombreUsuario, CancellationToken ct = default)
    {
        // Los nombres de usuario se guardan en minúsculas, por eso se compara en minúsculas.
        var normalizado = Normalizar(nombreUsuario);
        return await db.Usuarios.FirstOrDefaultAsync(u => u.NombreUsuario == normalizado, ct);
    }

    public async Task AddAsync(Usuario usuario, CancellationToken ct = default)
    {
        usuario.NombreUsuario = Normalizar(usuario.NombreUsuario);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(Usuario usuario, CancellationToken ct = default)
    {
        db.Usuarios.Update(usuario);
        await db.SaveChangesAsync(ct);
    }

    // Se quita el espacio de los lados y se pasa a minúsculas.
    public static string Normalizar(string nombreUsuario) => nombreUsuario.Trim().ToLowerInvariant();
}
