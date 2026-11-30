using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Odentra.Data;
using Odentra.Data.Entities;
using Odentra.Services.Auditoria;

namespace Odentra.Services.Autorizacion;

public sealed class RolService(
    ApplicationDbContext dbContext,
    RoleManager<Rol> roleManager,
    IAuditoriaService auditoriaService) : IRolService
{
    /// <summary>
    /// El rol Administrador nunca pierde estos permisos: si se quitaran, nadie podría
    /// volver a entrar a "Roles y permisos" para corregirlo.
    /// </summary>
    private static readonly string[] PermisosQueAdministradorConserva = ["Roles.Ver", "Roles.Editar"];

    private static readonly HashSet<string> RolesDelSistema = new(StringComparer.OrdinalIgnoreCase)
    {
        RolesOdentra.Administrador,
        RolesOdentra.Recepcionista,
        RolesOdentra.Odontologo
    };

    public async Task<IReadOnlyList<RolePermissionDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await roleManager.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);

        var rolePermissions = await dbContext.RolesPermisos
            .AsNoTracking()
            .Select(rolePermission => new
            {
                rolePermission.RolId,
                Permiso = rolePermission.Permiso.Nombre
            })
            .ToListAsync(cancellationToken);

        var lookup = rolePermissions.ToLookup(item => item.RolId, item => item.Permiso);

        return roles.Select(role =>
        {
            var nombre = role.Name ?? string.Empty;
            return new RolePermissionDto(
                role.Id,
                nombre,
                role.Descripcion,
                lookup[role.Id].OrderBy(item => item, StringComparer.Ordinal).ToList(),
                role.Estado,
                RolesDelSistema.Contains(nombre));
        }).ToList();
    }

    public Task<IReadOnlyList<PermissionDefinition>> GetPermissionsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(PermissionCatalog.All);

    public async Task<string> CreateRoleAsync(
        string nombre,
        string? descripcion,
        IEnumerable<string>? permissionNames = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = nombre.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new InvalidOperationException("El nombre del rol es obligatorio.");
        }

        if (normalizedName.Length > 50)
        {
            throw new InvalidOperationException("El nombre del rol no puede exceder los 50 caracteres.");
        }

        if (await roleManager.RoleExistsAsync(normalizedName))
        {
            throw new InvalidOperationException($"Ya existe un rol llamado '{normalizedName}'.");
        }

        var normalizedDescription = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        var names = (permissionNames ?? []).ToHashSet(StringComparer.Ordinal);
        var permissions = await ObtenerPermisosValidosAsync(names, cancellationToken);

        var role = new Rol
        {
            Name = normalizedName,
            Descripcion = normalizedDescription,
            Estado = EstadoRegistro.Activo
        };

        var result = await roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        if (permissions.Count > 0)
        {
            await dbContext.RolesPermisos.AddRangeAsync(
                permissions.Select(permission => new RolPermiso { RolId = role.Id, PermisoId = permission.Id }),
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await auditoriaService.RegistrarAsync(
            "Creó", "Roles y Permisos", nameof(Rol), null,
            $"Creó el rol {role.Name} ({permissions.Count} permiso(s))", cancellationToken);

        return role.Id;
    }

    public async Task UpdateRoleAsync(
        string roleId,
        string nombre,
        string? descripcion,
        EstadoRegistro estado,
        CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(roleId)
            ?? throw new InvalidOperationException("El rol no existe.");

        var currentName = role.Name ?? string.Empty;
        var isSystemRole = RolesDelSistema.Contains(currentName);
        var normalizedName = nombre.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
        {
            throw new InvalidOperationException("El nombre del rol es obligatorio.");
        }

        if (normalizedName.Length > 50)
        {
            throw new InvalidOperationException("El nombre del rol no puede exceder los 50 caracteres.");
        }

        if (isSystemRole)
        {
            if (!string.Equals(currentName, normalizedName, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Los roles base del sistema no pueden cambiar de nombre.");
            }

            if (estado != EstadoRegistro.Activo)
            {
                throw new InvalidOperationException("Los roles base del sistema deben permanecer activos.");
            }
        }
        else if (!string.Equals(currentName, normalizedName, StringComparison.OrdinalIgnoreCase) &&
                 await roleManager.RoleExistsAsync(normalizedName))
        {
            throw new InvalidOperationException($"Ya existe un rol llamado '{normalizedName}'.");
        }

        role.Name = normalizedName;
        role.Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
        role.Estado = estado;

        var result = await roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        await auditoriaService.RegistrarAsync(
            "Modificó", "Roles y Permisos", nameof(Rol), null,
            $"Actualizó la información del rol {role.Name} ({role.Estado})", cancellationToken);
    }

    public async Task UpdatePermissionsAsync(string roleId, IEnumerable<string> permissionNames, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(roleId)
            ?? throw new InvalidOperationException("El rol no existe.");
        var names = permissionNames.ToHashSet(StringComparer.Ordinal);

        if (string.Equals(role.Name, RolesOdentra.Administrador, StringComparison.Ordinal))
        {
            names.UnionWith(PermisosQueAdministradorConserva);
        }

        var permissions = await ObtenerPermisosValidosAsync(names, cancellationToken);

        var current = await dbContext.RolesPermisos
            .Where(rolePermission => rolePermission.RolId == role.Id)
            .ToListAsync(cancellationToken);
        dbContext.RolesPermisos.RemoveRange(current);
        await dbContext.RolesPermisos.AddRangeAsync(
            permissions.Select(permission => new RolPermiso { RolId = role.Id, PermisoId = permission.Id }),
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditoriaService.RegistrarAsync(
            "Modificó", "Roles y Permisos", nameof(Rol), null,
            $"Actualizó los permisos del rol {role.Name} ({permissions.Count} permiso(s))", cancellationToken);
    }

    public async Task ResetDefaultPermissionsAsync(string roleId, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(roleId)
            ?? throw new InvalidOperationException("El rol no existe.");

        if (string.IsNullOrWhiteSpace(role.Name) ||
            !PermissionCatalog.DefaultRolePermissions.TryGetValue(role.Name, out var defaults))
        {
            throw new InvalidOperationException("Este rol no tiene una plantilla de permisos predeterminada.");
        }

        await UpdatePermissionsAsync(roleId, defaults, cancellationToken);
    }

    private async Task<List<Permiso>> ObtenerPermisosValidosAsync(
        HashSet<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0)
        {
            return [];
        }

        var permissions = await dbContext.Permisos
            .Where(permission => names.Contains(permission.Nombre))
            .ToListAsync(cancellationToken);

        if (permissions.Count != names.Count)
        {
            throw new InvalidOperationException("Uno o más permisos no existen.");
        }

        return permissions;
    }
}
