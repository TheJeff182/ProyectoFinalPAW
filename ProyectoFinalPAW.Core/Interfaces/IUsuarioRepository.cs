using ProyectoFinalPAW.Core.Entities;

namespace ProyectoFinalPAW.Core.Interfaces;

// Se define el contrato para consultar y guardar usuarios en la tabla Usuarios.
public interface IUsuarioRepository
{
    // Se busca un usuario por su nombre de usuario (sin importar mayúsculas). Devuelve null si no existe.
    Task<Usuario?> GetByNombreUsuarioAsync(string nombreUsuario, CancellationToken ct = default);

    // Se agrega un usuario nuevo (lo usa la carga de usuarios predefinidos).
    Task AddAsync(Usuario usuario, CancellationToken ct = default);

    // Se guardan los cambios de un usuario ya existente (por ejemplo, un hash de contraseña actualizado).
    Task UpdateAsync(Usuario usuario, CancellationToken ct = default);
}
