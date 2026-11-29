using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Odentra.Data;
using Odentra.Data.Entities;
using Odentra.Data.Repositories;
using Odentra.Services.Autenticacion;
using Odentra.Services.Autorizacion;
using Odentra.Services.Odontograma;
using Odentra.Services.Citas;
using Odentra.Services.Configuracion;
using Odentra.Services.Dashboard;
using Odentra.Services.Expedientes;
using Odentra.Services.Odontologos;
using Odentra.Services.Pacientes;
using Odentra.Services.Pagos;
using Odentra.Services.HistoriasClinicas;
using Odentra.Services.Tratamientos;
using Odentra.Services.Usuarios;
using Odentra.Services.Auditoria;
using Odentra.Services.Reportes;
using Odentra.Services.Tratamientos;
using Odentra.Services.Pendientes;
using Odentra.Services.PlanesTratamiento;

namespace Odentra.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddOdentraServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("No se configuro DefaultConnection.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
            options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
        })
        .AddIdentityCookies(options =>
        {
            options.ApplicationCookie?.Configure(cookieOptions =>
            {
                cookieOptions.LoginPath = "/login";
                // Sin parametros en la ruta: si se agrega un "?" aqui, el framework
                // construye mal la URL de redireccion y el usuario termina en un 404.
                cookieOptions.AccessDeniedPath = "/acceso-denegado";
                // Revalida la cookie en cada peticion para que los permisos se vuelvan a
                // calcular desde la base y los cambios lleguen a las sesiones abiertas.
                cookieOptions.Events.OnValidatePrincipal = SecurityStampValidator.ValidatePrincipalAsync;
            });
        });

        services.AddIdentityCore<Usuario>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.SignIn.RequireConfirmedAccount = false;
        })
        .AddRoles<Rol>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddSignInManager()
        .AddDefaultTokenProviders();

        services.AddScoped<IUserClaimsPrincipalFactory<Usuario>, UsuarioClaimsPrincipalFactory>();

        // Sin esto la cookie dura 30 minutos sin recargar los permisos; con el intervalo
        // en cero se regeneran los claims en cada peticion y el cambio es inmediato.
        services.AddScoped<ISecurityStampValidator, SecurityStampValidator<Usuario>>();
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = TimeSpan.Zero);

        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IRolService, RolService>();

        services.AddAuthorization(options =>
        {
            foreach (var permission in PermissionCatalog.All)
            {
                options.AddPolicy(permission.Nombre, policy =>
                    policy.RequireClaim(PermissionCatalog.ClaimType, permission.Nombre));
            }
        });

        services.AddScoped<IPacienteRepository, PacienteRepository>();
        services.AddScoped<IPacienteService, PacienteService>();
        services.AddScoped<IOdontologoRepository, OdontologoRepository>();
        services.AddScoped<IOdontologoService, OdontologoService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IOdontogramaRepository, OdontogramaRepository>();
        services.AddScoped<IOdontogramaService, OdontogramaService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ICitaRepository, CitaRepository>();
        services.AddScoped<ICitaService, CitaService>();
        services.AddScoped<IAuditoriaRepository, AuditoriaRepository>();
        services.AddScoped<IAuditoriaService, AuditoriaService>();
        // Módulo de Tratamientos:
        // el repositorio accede a EF Core y el servicio contiene las reglas de negocio.
        // Ambos son Scoped: viven lo que dura la solicitud/circuito de Blazor Server.
        services.AddScoped<ITratamientoRepository, TratamientoRepository>();
        services.AddScoped<ITratamientoService, TratamientoService>();
        services.AddScoped<IPagoRepository, PagoRepository>();
        services.AddScoped<IPagoService, PagoService>();
        services.AddScoped<IHistoriaClinicaRepository, HistoriaClinicaRepository>();
        services.AddScoped<IHistoriaClinicaService, HistoriaClinicaService>();
        services.AddScoped<IExpedienteRepository, ExpedienteRepository>();
        services.AddScoped<IExpedienteService, ExpedienteService>();
        services.AddScoped<IPendientesClinicosRepository, PendientesClinicosRepository>();
        services.AddScoped<IPendientesClinicosService, PendientesClinicosService>();
        services.AddScoped<IPlanTratamientoRepository, PlanTratamientoRepository>();
        services.AddScoped<IPlanTratamientoService, PlanTratamientoService>();
        services.AddScoped<IReporteRepository, ReporteRepository>();
        services.AddScoped<IReporteService, ReporteService>();
        services.AddScoped<IReportePdfService, ReportePdfService>();
        // Configuración institucional de la clínica (datos para facturas y documentos).
        services.AddScoped<IInformacionClinicaService, InformacionClinicaService>();

        return services;
    }
}