using Odentra.Services.Configuracion.DTOs;

namespace Odentra.Services.Configuracion;

/// <summary>
/// Configuración institucional de la clínica (nombre, RNC, contacto y dirección).
/// La usa el módulo de configuración y, más adelante, la generación de facturas.
/// </summary>
public interface IInformacionClinicaService
{
    /// <summary>Devuelve los datos guardados o un formulario vacío si aún no hay ninguno.</summary>
    Task<InformacionClinicaDto> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Guarda los datos institucionales de la clínica.</summary>
    Task SaveAsync(InformacionClinicaDto model, CancellationToken cancellationToken = default);
}
