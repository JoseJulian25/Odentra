namespace Odentra.Services.Autorizacion;

public static class PermissionCatalog
{
    public const string ClaimType = "odentra.permission";

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        new("Pacientes.Ver", "Pacientes", "Consultar pacientes"),
        new("Pacientes.Crear", "Pacientes", "Registrar pacientes"),
        new("Pacientes.Editar", "Pacientes", "Editar pacientes"),
        new("Pacientes.Desactivar", "Pacientes", "Activar o desactivar pacientes"),
        new("Expedientes.Ver", "Expedientes", "Consultar expediente cronológico del paciente"),
        new("Odontologos.Ver", "Odontólogos", "Consultar odontólogos"),
        new("Odontologos.Crear", "Odontólogos", "Registrar odontólogos"),
        new("Odontologos.Editar", "Odontólogos", "Editar odontólogos"),
        new("Odontologos.Desactivar", "Odontólogos", "Activar o desactivar odontólogos"),
        new("Citas.Ver", "Citas", "Consultar citas"),
        new("Citas.Crear", "Citas", "Crear citas"),
        new("Citas.Editar", "Citas", "Editar citas"),
        new("Citas.Cancelar", "Citas", "Cancelar citas y marcar inasistencia"),
        new("Citas.Atender", "Citas", "Atender citas"),
        new("HistoriaClinica.Ver", "Historia Clínica", "Consultar historias clínicas, consultas y adjuntos"),
        new("HistoriaClinica.Crear", "Historia Clínica", "Registrar y cerrar consultas clínicas"),
        new("HistoriaClinica.Editar", "Historia Clínica", "Editar antecedentes, completar consultas, agregar enmiendas y adjuntos"),
        new("HistoriaClinica.Cancelar", "Historia Clínica", "Cancelar consultas clínicas abiertas"),
        new("Pendientes.Ver", "Pendientes", "Consultar bandeja de pendientes clínicos"),
        new("Odontograma.Ver", "Odontograma", "Consultar odontogramas"),
        new("Odontograma.Editar", "Odontograma", "Editar odontogramas"),
        new("Tratamientos.Ver", "Tratamientos", "Consultar tratamientos"),
        new("Tratamientos.Crear", "Tratamientos", "Registrar tratamientos"),
        new("Tratamientos.Editar", "Tratamientos", "Editar tratamientos"),
        new("PlanesTratamiento.Ver", "Planes de Tratamiento", "Consultar planes de tratamiento estructurados"),
        new("PlanesTratamiento.Crear", "Planes de Tratamiento", "Crear planes y agregar tratamientos al plan"),
        new("PlanesTratamiento.Editar", "Planes de Tratamiento", "Editar, aprobar y completar planes de tratamiento"),
        new("PlanesTratamiento.Cancelar", "Planes de Tratamiento", "Cancelar planes o ítems de tratamiento"),
        new("Pagos.Ver", "Pagos", "Consultar pagos"),
        new("Pagos.Crear", "Pagos", "Registrar pagos"),
        new("Pagos.Editar", "Pagos", "Editar pagos"),
        new("Reportes.Ver", "Reportes", "Consultar reportes"),
        new("Reportes.Exportar", "Reportes", "Exportar reportes en PDF"),
        new("Clinica.Ver", "Información Clínica", "Consultar datos institucionales de la clínica"),
        new("Clinica.Editar", "Información Clínica", "Editar datos institucionales de la clínica"),
        new("Usuarios.Ver", "Usuarios", "Consultar usuarios"),
        new("Usuarios.Crear", "Usuarios", "Crear usuarios"),
        new("Usuarios.Editar", "Usuarios", "Editar usuarios y roles"),
        new("Usuarios.Desactivar", "Usuarios", "Activar o desactivar usuarios"),
        new("Roles.Ver", "Roles y Permisos", "Consultar roles y permisos"),
        new("Roles.Editar", "Roles y Permisos", "Crear roles y asignar permisos"),
        new("Auditoria.Ver", "Auditoría", "Consultar auditoría")
    ];

    public static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> DefaultRolePermissions =
        new Dictionary<string, IReadOnlySet<string>>
        {
            [RolesOdentra.Administrador] = All.Select(permission => permission.Nombre).ToHashSet(),
            [RolesOdentra.Recepcionista] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Pacientes.Ver", "Pacientes.Crear", "Pacientes.Editar", "Pacientes.Desactivar",
                "Expedientes.Ver",
                "Odontologos.Ver",
                "Citas.Ver", "Citas.Crear", "Citas.Editar", "Citas.Cancelar",
                "HistoriaClinica.Ver",
                "Pendientes.Ver",
                "Odontograma.Ver",
                "Tratamientos.Ver",
                "PlanesTratamiento.Ver",
                "Pagos.Ver", "Pagos.Crear",
                "Reportes.Ver", "Reportes.Exportar",
                "Clinica.Ver"
            },
            [RolesOdentra.Odontologo] = new HashSet<string>(StringComparer.Ordinal)
            {
                "Pacientes.Ver",
                "Expedientes.Ver",
                "Odontologos.Ver",
                "Citas.Ver", "Citas.Atender",
                "HistoriaClinica.Ver", "HistoriaClinica.Crear", "HistoriaClinica.Editar", "HistoriaClinica.Cancelar",
                "Pendientes.Ver",
                "Odontograma.Ver", "Odontograma.Editar",
                "Tratamientos.Ver", "Tratamientos.Crear", "Tratamientos.Editar",
                "PlanesTratamiento.Ver", "PlanesTratamiento.Crear", "PlanesTratamiento.Editar", "PlanesTratamiento.Cancelar",
                "Reportes.Ver", "Reportes.Exportar",
                "Clinica.Ver"
            }
        };
}

public sealed record PermissionDefinition(string Nombre, string Modulo, string Descripcion);
