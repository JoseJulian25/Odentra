using System.ComponentModel.DataAnnotations;

namespace Odentra.Services.Configuracion.DTOs;

/// <summary>
/// Datos institucionales de la clínica que se usarán en facturas y documentos.
/// Es un único registro de configuración: no representa una entidad de negocio
/// por cada paciente ni por cada tratamiento.
/// </summary>
public sealed class InformacionClinicaDto
{
    [Required(ErrorMessage = "El nombre comercial es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre comercial no puede superar los 150 caracteres.")]
    public string NombreComercial { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "El RNC no puede superar los 20 caracteres.")]
    [RegularExpression(@"^[0-9\-]+$", ErrorMessage = "El RNC solo puede contener números y guiones.")]
    public string? Rnc { get; set; }

    [StringLength(150, ErrorMessage = "El eslogan no puede superar los 150 caracteres.")]
    public string? Eslogan { get; set; }

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(30, ErrorMessage = "El teléfono no puede superar los 30 caracteres.")]
    public string Telefono { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
    [StringLength(150, ErrorMessage = "El correo no puede superar los 150 caracteres.")]
    public string Correo { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "El horario no puede superar los 150 caracteres.")]
    public string? Horario { get; set; }

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    [StringLength(300, ErrorMessage = "La dirección no puede superar los 300 caracteres.")]
    public string Direccion { get; set; } = string.Empty;
}
