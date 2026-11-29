using System.ComponentModel.DataAnnotations;
using Odentra.Data.Entities;

namespace Odentra.Services.PlanesTratamiento.DTOs;

public sealed class PlanTratamientoFormDto
{
    [Range(1, int.MaxValue, ErrorMessage = "El paciente es obligatorio.")]
    public int PacienteId { get; set; }

    public int? ConsultaId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "El odontólogo es obligatorio.")]
    public int OdontologoId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Today;

    [StringLength(2000, ErrorMessage = "Las observaciones no pueden superar 2000 caracteres.")]
    public string? Observaciones { get; set; }
}

public sealed class PlanItemFormDto
{
    public int Id { get; set; }
    public int PlanTratamientoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un tratamiento.")]
    public int TratamientoId { get; set; }

    public int? PiezaDentalId { get; set; }

    [Range(typeof(decimal), "0", "9999999999.99", ErrorMessage = "El precio debe ser cero o mayor.")]
    public decimal Precio { get; set; }

    [Range(1, 100, ErrorMessage = "Las sesiones deben estar entre 1 y 100.")]
    public int Sesiones { get; set; } = 1;

    [StringLength(1000, ErrorMessage = "Las observaciones no pueden superar 1000 caracteres.")]
    public string? Observaciones { get; set; }
}

public sealed record PlanTratamientoItemDto(
    int Id,
    int TratamientoId,
    string Tratamiento,
    int? PiezaDentalId,
    string? Pieza,
    decimal Precio,
    int Sesiones,
    decimal Subtotal,
    EstadoPlanItem Estado,
    string? Observaciones,
    int? TratamientoRealizadoId);

public sealed record PlanTratamientoDto(
    int Id,
    int PacienteId,
    string Paciente,
    int? ConsultaId,
    int OdontologoId,
    string Odontologo,
    DateTime Fecha,
    EstadoPlanTratamiento Estado,
    string? Observaciones,
    DateTime FechaCreacion,
    DateTime? FechaModificacion,
    decimal Total,
    decimal TotalEjecutado,
    decimal TotalPendiente,
    IReadOnlyList<PlanTratamientoItemDto> Items);
