using Odentra.Data.Repositories;
using Odentra.Services.Pendientes.DTOs;

namespace Odentra.Services.Pendientes;

public sealed class PendientesClinicosService(IPendientesClinicosRepository repository)
    : IPendientesClinicosService
{
    public async Task<PendientesClinicosDto> GetPendientesAsync(
        CancellationToken cancellationToken = default)
    {
        var consultas = await repository.GetConsultasAbiertasAsync(cancellationToken);
        var tratamientos = await repository.GetTratamientosEnProcesoAsync(cancellationToken);
        var citas = await repository.GetCitasConfirmadasHastaAsync(
            DateOnly.FromDateTime(DateTime.Today),
            cancellationToken);

        return new PendientesClinicosDto(
            consultas
                .Select(consulta => new ConsultaPendienteDto(
                    consulta.Id,
                    consulta.PacienteId,
                    NombreCompleto(consulta.Paciente.Nombres, consulta.Paciente.Apellidos),
                    consulta.Fecha,
                    NombreCompleto(consulta.Odontologo.Nombres, consulta.Odontologo.Apellidos),
                    consulta.Motivo,
                    consulta.CitaId))
                .ToList(),
            tratamientos
                .Select(tratamiento => new TratamientoPendienteDto(
                    tratamiento.Id,
                    tratamiento.PacienteId,
                    NombreCompleto(tratamiento.Paciente.Nombres, tratamiento.Paciente.Apellidos),
                    tratamiento.Tratamiento.Nombre,
                    tratamiento.Fecha,
                    NombreCompleto(tratamiento.Odontologo.Nombres, tratamiento.Odontologo.Apellidos),
                    tratamiento.Precio,
                    tratamiento.Pagos.Sum(pago => pago.Monto)))
                .ToList(),
            citas.Count,
            citas
                .Select(cita => new CitaPendienteDto(
                    cita.Id,
                    cita.PacienteId,
                    NombreCompleto(cita.Paciente.Nombres, cita.Paciente.Apellidos),
                    cita.Fecha,
                    cita.HoraInicio,
                    NombreCompleto(cita.Odontologo.Nombres, cita.Odontologo.Apellidos),
                    cita.Motivo))
                .ToList());
    }

    private static string NombreCompleto(string nombres, string apellidos) =>
        $"{nombres} {apellidos}".Trim();
}
