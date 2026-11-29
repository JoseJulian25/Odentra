namespace Odentra.Services.Pendientes.DTOs;

public sealed record ConsultaPendienteDto(
    int ConsultaId,
    int PacienteId,
    string Paciente,
    DateTime Fecha,
    string Odontologo,
    string? Motivo,
    int? CitaId);

public sealed record TratamientoPendienteDto(
    int TratamientoRealizadoId,
    int PacienteId,
    string Paciente,
    string Tratamiento,
    DateTime Fecha,
    string Odontologo,
    decimal Precio,
    decimal Pagado);

public sealed record CitaPendienteDto(
    int CitaId,
    int PacienteId,
    string Paciente,
    DateOnly Fecha,
    TimeOnly HoraInicio,
    string Odontologo,
    string? Motivo);

public sealed record PendientesClinicosDto(
    IReadOnlyList<ConsultaPendienteDto> ConsultasAbiertas,
    IReadOnlyList<TratamientoPendienteDto> TratamientosEnProceso,
    int CitasConfirmadasHoy,
    IReadOnlyList<CitaPendienteDto> CitasPorAtender);
