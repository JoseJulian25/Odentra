using System.Globalization;
using Odentra.Data.Entities;
using Odentra.Data.Repositories;
using Odentra.Services.Expedientes.DTOs;

namespace Odentra.Services.Expedientes;

public sealed class ExpedienteService(IExpedienteRepository repository) : IExpedienteService
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-DO");

    public async Task<ExpedienteTimelineDto?> GetTimelineAsync(
        int pacienteId,
        CancellationToken cancellationToken = default)
    {
        var paciente = await repository.GetPacienteAsync(pacienteId, cancellationToken);
        if (paciente is null)
        {
            return null;
        }

        var eventos = new List<ExpedienteEventoDto>();

        var citas = await repository.GetCitasAsync(pacienteId, cancellationToken);
        eventos.AddRange(citas.Select(cita => new ExpedienteEventoDto(
            cita.Fecha.ToDateTime(cita.HoraInicio),
            TipoEventoExpediente.Cita,
            $"Cita #{cita.Id} — {EstadoCitaTexto(cita.Estado)}",
            $"{Texto(cita.Motivo, "Sin motivo especificado")} · Odontólogo: {Nombre(cita.Odontologo.Nombres, cita.Odontologo.Apellidos)}",
            EstadoCitaTexto(cita.Estado),
            cita.Id,
            cita.ConsultaClinica?.Id,
            null)));

        var consultas = await repository.GetConsultasAsync(pacienteId, cancellationToken);
        eventos.AddRange(consultas.Select(consulta => new ExpedienteEventoDto(
            consulta.Fecha,
            TipoEventoExpediente.Consulta,
            $"Consulta clínica — {EstadoConsultaTexto(consulta.Estado)}",
            $"{Texto(consulta.Diagnostico, "Diagnóstico pendiente")} · Odontólogo: {Nombre(consulta.Odontologo.Nombres, consulta.Odontologo.Apellidos)}",
            EstadoConsultaTexto(consulta.Estado),
            consulta.Id,
            consulta.CitaId,
            null)));

        var tratamientos = await repository.GetTratamientosAsync(pacienteId, cancellationToken);
        eventos.AddRange(tratamientos.Select(tratamiento =>
        {
            var pieza = tratamiento.PiezaDental is null
                ? "Sin pieza específica"
                : $"Pieza {tratamiento.PiezaDental.NumeroFDI}";
            var estado = EstadoTratamientoTexto(tratamiento.Estado);

            return new ExpedienteEventoDto(
                FechaLocalDesdeUtc(tratamiento.Fecha),
                TipoEventoExpediente.Tratamiento,
                $"Tratamiento: {tratamiento.Tratamiento.Nombre}",
                $"{pieza} · Odontólogo: {Nombre(tratamiento.Odontologo.Nombres, tratamiento.Odontologo.Apellidos)} · {estado}",
                estado,
                tratamiento.Id,
                tratamiento.ConsultaId,
                tratamiento.Precio);
        }));

        var pagos = await repository.GetPagosAsync(pacienteId, cancellationToken);
        eventos.AddRange(pagos.Select(pago => new ExpedienteEventoDto(
            pago.Fecha,
            TipoEventoExpediente.Pago,
            $"Pago RD$ {pago.Monto.ToString("N2", Cultura)}",
            $"Método: {pago.MetodoPago} · Tratamiento: {pago.TratamientoRealizado.Tratamiento.Nombre} · Registrado por: {Texto(pago.Usuario.Nombre, "Usuario no identificado")}",
            null,
            pago.Id,
            pago.TratamientoRealizadoId,
            pago.Monto)));

        var registrosOdontograma = await repository.GetOdontogramaAsync(pacienteId, cancellationToken);
        eventos.AddRange(registrosOdontograma.Select(registro =>
        {
            var estado = EstadoOdontogramaTexto(registro.Estado);
            var autor = registro.Odontologo is null
                ? "Administrador (ver auditoría)"
                : Nombre(registro.Odontologo.Nombres, registro.Odontologo.Apellidos);
            return new ExpedienteEventoDto(
                FechaLocalDesdeUtc(registro.FechaModificacion),
                TipoEventoExpediente.Odontograma,
                $"Odontograma: pieza {registro.PiezaDental.NumeroFDI} — {estado}",
                $"{Texto(registro.Observaciones, "Sin observaciones")} · Autor del cambio: {autor}",
                estado,
                registro.Id,
                registro.PiezaDentalId,
                null);
        }));

        var eventosOrdenados = eventos
            .OrderByDescending(evento => evento.Fecha)
            .ThenByDescending(evento => evento.ReferenciaId)
            .ToList();

        return new ExpedienteTimelineDto(
            paciente.Id,
            $"{paciente.Nombres} {paciente.Apellidos}".Trim(),
            eventosOrdenados);
    }

    private static string Nombre(string nombres, string apellidos) => $"{nombres} {apellidos}".Trim();

    private static string Texto(string? texto, string alternativo) =>
        string.IsNullOrWhiteSpace(texto) ? alternativo : texto.Trim();

    private static DateTime FechaLocalDesdeUtc(DateTime fechaUtc) =>
        DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc).ToLocalTime();

    private static string EstadoCitaTexto(EstadoCita estado) => estado switch
    {
        EstadoCita.Programada => "Programada",
        EstadoCita.Confirmada => "Confirmada",
        EstadoCita.Atendida => "Atendida",
        EstadoCita.Cancelada => "Cancelada",
        EstadoCita.NoAsistio => "No asistió",
        _ => estado.ToString()
    };

    private static string EstadoConsultaTexto(EstadoConsulta estado) => estado switch
    {
        EstadoConsulta.Abierta => "Abierta",
        EstadoConsulta.Cerrada => "Cerrada",
        EstadoConsulta.Cancelada => "Cancelada",
        _ => estado.ToString()
    };

    private static string EstadoTratamientoTexto(EstadoTratamiento estado) => estado switch
    {
        EstadoTratamiento.EnProceso => "En proceso",
        EstadoTratamiento.Completado => "Completado",
        EstadoTratamiento.Cancelado => "Cancelado",
        _ => estado.ToString()
    };

    private static string EstadoOdontogramaTexto(EstadoOdontograma estado) => estado switch
    {
        EstadoOdontograma.Sano => "Sano",
        EstadoOdontograma.Caries => "Caries",
        EstadoOdontograma.Restauracion => "Restauración",
        EstadoOdontograma.Ausente => "Ausente",
        EstadoOdontograma.Fracturado => "Fracturado",
        EstadoOdontograma.TratamientoRealizado => "Tratamiento realizado",
        _ => estado.ToString()
    };
}
