using Odentra.Data.Entities;

namespace Odentra.Services.Autorizacion;

public interface IRolService
{
    Task<IReadOnlyList<RolePermissionDto>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PermissionDefinition>> GetPermissionsAsync(CancellationToken cancellationToken = default);
    Task<string> CreateRoleAsync(string nombre, string? descripcion, IEnumerable<string>? permissionNames = null, CancellationToken cancellationToken = default);
    Task UpdateRoleAsync(string roleId, string nombre, string? descripcion, EstadoRegistro estado, CancellationToken cancellationToken = default);
    Task UpdatePermissionsAsync(string roleId, IEnumerable<string> permissionNames, CancellationToken cancellationToken = default);
    Task ResetDefaultPermissionsAsync(string roleId, CancellationToken cancellationToken = default);
}

public sealed record RolePermissionDto(
    string Id,
    string Nombre,
    string? Descripcion,
    IReadOnlyList<string> Permisos,
    EstadoRegistro Estado = EstadoRegistro.Activo,
    bool EsSistema = false);
