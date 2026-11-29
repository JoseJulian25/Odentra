namespace Odentra.Data.Entities;

/// <summary>
/// Información institucional de la clínica. Es un registro único de configuración
/// (no una entidad por paciente ni por documento).
/// </summary>
public class InformacionClinica
{
    public int Id { get; set; }
    public string NombreComercial { get; set; } = string.Empty;
    public string? Rnc { get; set; }
    public string? Eslogan { get; set; }
    public string Telefono { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Horario { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public DateTime FechaActualizacion { get; set; }
}
