namespace Odentra.Services.Expedientes.DTOs;

public enum TipoEventoExpediente
{
    Cita,
    Consulta,
    Tratamiento,
    Pago,
    Odontograma
}

public sealed record ExpedienteEventoDto(
    DateTime Fecha,
    TipoEventoExpediente Tipo,
    string Titulo,
    string? Descripcion,
    string? Estado,
    int ReferenciaId,
    int? ReferenciaSecundariaId,
    decimal? Monto);

public sealed record ExpedienteTimelineDto(
    int PacienteId,
    string PacienteNombre,
    IReadOnlyList<ExpedienteEventoDto> Eventos);
