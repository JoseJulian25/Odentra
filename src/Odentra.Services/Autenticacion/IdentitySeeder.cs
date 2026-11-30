using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Odentra.Data;
using Odentra.Data.Entities;
using Odentra.Services.Autorizacion;

namespace Odentra.Services.Autenticacion;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<Rol>>();
        var userManager = services.GetRequiredService<UserManager<Usuario>>();
        var dbContext = services.GetRequiredService<ApplicationDbContext>();

        var createdRoles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (roleName, description) in new[]
        {
            (RolesOdentra.Administrador, "Acceso completo a la configuración, administración y operación de la clínica."),
            (RolesOdentra.Recepcionista, "Gestión administrativa de pacientes, agenda de citas, cobros y consulta general."),
            (RolesOdentra.Odontologo, "Atención clínica, historias, consultas, planes de tratamiento y odontograma.")
        })
        {
            var existingRole = await roleManager.FindByNameAsync(roleName);
            if (existingRole is null)
            {
                var result = await roleManager.CreateAsync(new Rol
                {
                    Name = roleName,
                    Descripcion = description,
                    Estado = EstadoRegistro.Activo
                });
                EnsureSucceeded(result, $"crear el rol {roleName}");
                createdRoles.Add(roleName);
            }
            else if (string.IsNullOrWhiteSpace(existingRole.Descripcion))
            {
                existingRole.Descripcion = description;
                await roleManager.UpdateAsync(existingRole);
            }
        }

        var existingPermissions = await dbContext.Permisos
            .ToDictionaryAsync(item => item.Nombre, StringComparer.Ordinal);
        var permissions = new Dictionary<string, Permiso>(StringComparer.Ordinal);
        var newlyAddedPermissions = new HashSet<string>(StringComparer.Ordinal);

        foreach (var definition in PermissionCatalog.All)
        {
            if (!existingPermissions.TryGetValue(definition.Nombre, out var permission))
            {
                permission = new Permiso
                {
                    Nombre = definition.Nombre,
                    Modulo = definition.Modulo,
                    Descripcion = definition.Descripcion
                };
                dbContext.Permisos.Add(permission);
                newlyAddedPermissions.Add(definition.Nombre);
            }
            else if (permission.Modulo != definition.Modulo || permission.Descripcion != definition.Descripcion)
            {
                permission.Modulo = definition.Modulo;
                permission.Descripcion = definition.Descripcion;
            }

            permissions[definition.Nombre] = permission;
        }

        await dbContext.SaveChangesAsync();

        // Para roles nuevos se asignan todos sus permisos por defecto.
        // Para roles existentes se respeta la configuracion guardada por el administrador,
        // agregando unicamente permisos recien incorporados al catalogo (y manteniendo al
        // Administrador siempre sincronizado con el catalogo completo).
        foreach (var rolePermissions in PermissionCatalog.DefaultRolePermissions)
        {
            var role = await roleManager.FindByNameAsync(rolePermissions.Key);
            if (role is null) continue;

            var isNewRole = createdRoles.Contains(rolePermissions.Key);
            var isAdmin = string.Equals(rolePermissions.Key, RolesOdentra.Administrador, StringComparison.Ordinal);

            if (!isNewRole && !isAdmin && newlyAddedPermissions.Count == 0)
            {
                continue;
            }

            var currentPermissionIds = await dbContext.RolesPermisos
                .Where(item => item.RolId == role.Id)
                .Select(item => item.PermisoId)
                .ToHashSetAsync();

            var targetNames = isNewRole || isAdmin
                ? rolePermissions.Value
                : rolePermissions.Value.Where(newlyAddedPermissions.Contains);

            var toAdd = targetNames
                .Where(permissions.ContainsKey)
                .Select(name => permissions[name].Id)
                .Where(id => !currentPermissionIds.Contains(id))
                .Distinct()
                .Select(id => new RolPermiso
                {
                    RolId = role.Id,
                    PermisoId = id
                })
                .ToList();

            if (toAdd.Count > 0)
            {
                await dbContext.RolesPermisos.AddRangeAsync(toAdd);
                await dbContext.SaveChangesAsync();
            }
        }

        var email = configuration["Authentication:AdminEmail"] ?? "admin@odentra.com";
        var password = configuration["Authentication:AdminPassword"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Authentication:AdminPassword no esta configurada; no se creo el administrador inicial.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new Usuario { UserName = email, Email = email, Nombre = "Administrador", Estado = EstadoRegistro.Activo, EmailConfirmed = true };
            var result = await userManager.CreateAsync(admin, password);
            EnsureSucceeded(result, "crear el administrador inicial");
        }

        if (!await userManager.IsInRoleAsync(admin, RolesOdentra.Administrador))
        {
            var result = await userManager.AddToRoleAsync(admin, RolesOdentra.Administrador);
            EnsureSucceeded(result, "asignar el rol Administrador");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"No se pudo {operation}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
