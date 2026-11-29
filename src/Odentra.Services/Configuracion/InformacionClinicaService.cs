using Microsoft.EntityFrameworkCore;
using Odentra.Data;
using Odentra.Data.Entities;
using Odentra.Services.Configuracion.DTOs;

namespace Odentra.Services.Configuracion;

/// <summary>
/// Lee y guarda la información institucional de la clínica en la base de datos.
/// Es un único registro de configuración: se actualiza el existente o se crea el primero.
/// </summary>
public sealed class InformacionClinicaService(ApplicationDbContext dbContext) : IInformacionClinicaService
{
    public async Task<InformacionClinicaDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var entidad = await dbContext.InformacionClinica
            .AsNoTracking()
            .OrderBy(info => info.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return entidad is null ? new InformacionClinicaDto() : Mapear(entidad);
    }

    public async Task SaveAsync(InformacionClinicaDto model, CancellationToken cancellationToken = default)
    {
        var entidad = await dbContext.InformacionClinica
            .OrderBy(info => info.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (entidad is null)
        {
            entidad = new InformacionClinica();
            dbContext.InformacionClinica.Add(entidad);
        }

        entidad.NombreComercial = model.NombreComercial.Trim();
        entidad.Rnc = Normalizar(model.Rnc);
        entidad.Eslogan = Normalizar(model.Eslogan);
        entidad.Telefono = model.Telefono.Trim();
        entidad.Correo = model.Correo.Trim();
        entidad.Horario = Normalizar(model.Horario);
        entidad.Direccion = model.Direccion.Trim();
        entidad.FechaActualizacion = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static InformacionClinicaDto Mapear(InformacionClinica entidad) => new()
    {
        NombreComercial = entidad.NombreComercial,
        Rnc = entidad.Rnc,
        Eslogan = entidad.Eslogan,
        Telefono = entidad.Telefono,
        Correo = entidad.Correo,
        Horario = entidad.Horario,
        Direccion = entidad.Direccion
    };

    private static string? Normalizar(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
}
