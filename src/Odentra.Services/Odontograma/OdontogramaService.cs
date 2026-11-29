using Microsoft.AspNetCore.Identity;
using Odentra.Data.Entities;
using Odentra.Data.Repositories;
using Odentra.Services.Autorizacion;
using Odentra.Services.Odontograma.DTOs;

namespace Odentra.Services.Odontograma;

/// <summary>
/// Lógica (el "cerebro") del módulo de Odontograma.
///
/// ¿Qué hace este archivo?
/// Atiende los pedidos de la pantalla del odontograma: buscar pacientes para el panel,
/// leer las 32 piezas dentales de un paciente con su estado, y guardar el estado de una pieza.
/// Es la capa del medio de la aplicación:
///
///     Pantalla (UI)  →  Service (este archivo)  →  Repository  →  Base de datos
///
/// Idea clave para entender el odontograma:
///  - Las 32 piezas existen SIEMPRE en la tabla "PiezasDentales" (es un catálogo fijo).
///  - Lo que cambia por paciente es la tabla "RegistrosOdontograma": una fila por cada pieza
///    que alguien ha tocado (con su estado: sano, caries, etc.).
///  - Al mostrar el odontograma se cruzan las dos: para cada pieza se busca si el paciente
///    tiene registro; si no lo tiene, la pieza se pinta como sana y sin datos.
///
/// Orden de lectura del archivo:
///  1) Buscar pacientes                     → GetActivePatientsAsync
///  2) Leer las 32 piezas de un paciente    → GetByPatientAsync
///  3) Guardar el estado de una pieza       → SaveAsync
/// </summary>
public sealed class OdontogramaService(
    IOdontogramaRepository repository,
    IPacienteRepository pacienteRepository,
    UserManager<Usuario> userManager) : IOdontogramaService
{
    // =========================================================================================
    // 1) BUSCAR PACIENTES  →  alimenta el panel de búsqueda de la pantalla del odontograma
    // =========================================================================================

    /// <summary>
    /// Pacientes activos para el panel de búsqueda del odontograma. Con un texto de búsqueda
    /// filtra por nombre o apellido; sin texto devuelve todos, en orden alfabético.
    /// </summary>
    public async Task<IReadOnlyList<OdontogramaPacienteDto>> GetActivePatientsAsync(
        string? searchTerm = null,
        CancellationToken cancellationToken = default)
    {
        // Paso 1: pedirle al repositorio los pacientes ACTIVOS que coincidan con el texto.
        // (Solo activos: a un paciente desactivado no se le sigue trabajando el odontograma.)
        var patients = await repository.GetActivePatientsAsync(searchTerm, cancellationToken);

        // Paso 2: quedarse solo con lo que la pantalla necesita: id y nombre completo.
        return patients.Select(patient => new OdontogramaPacienteDto(patient.Id, $"{patient.Nombres} {patient.Apellidos}")).ToList();
    }

    // =========================================================================================
    // 2) LEER LAS 32 PIEZAS DE UN PACIENTE  →  dibuja el odontograma completo
    // =========================================================================================

    /// <summary>
    /// Las 32 piezas dentales con el estado que tienen para ese paciente. Las piezas que el
    /// paciente todavía no tiene registradas vienen "sanas" y sin observaciones.
    /// </summary>
    public async Task<IReadOnlyList<OdontogramaPiezaDto>> GetByPatientAsync(int pacienteId, CancellationToken cancellationToken = default)
    {
        // Paso 1: traer las dos listas por separado.
        //   pieces  = el catálogo de las 32 piezas dentales (siempre las mismas).
        //   records = los registros que ESTE paciente tiene (solo las piezas que se han tocado).
        var pieces = await repository.GetPiecesAsync(cancellationToken);
        var records = (await repository.GetRecordsAsync(pacienteId, cancellationToken)).ToDictionary(record => record.PiezaDentalId);

        // Paso 2: cruzar las dos listas. Se recorre el catálogo de las 32 piezas y, para cada
        // una, se busca su registro con el diccionario (que es rápido porque está indexado
        // por el id de la pieza).
        return pieces.Select(piece => records.TryGetValue(piece.Id, out var record)
            // Caso A: el paciente SÍ tiene registro de esta pieza → se usa su estado real.
            ? new OdontogramaPiezaDto
            {
                Id = piece.Id,
                NumeroFDI = piece.NumeroFDI,
                Nombre = piece.Nombre,
                Estado = record.Estado,
                Observaciones = record.Observaciones,
                FechaModificacion = record.FechaModificacion,
                Odontologo = record.Odontologo is null
                    ? "Administrador (ver auditoría)"
                    : $"{record.Odontologo.Nombres} {record.Odontologo.Apellidos}".Trim()
            }
            // Caso B: no hay registro → la pieza se muestra sin estado (sana, sin datos).
            : new OdontogramaPiezaDto { Id = piece.Id, NumeroFDI = piece.NumeroFDI, Nombre = piece.Nombre })
            .ToList();
    }

    public async Task<IReadOnlyList<HistorialOdontogramaDto>> GetHistoryByPieceAsync(
        int pacienteId,
        int piezaDentalId,
        CancellationToken cancellationToken = default)
    {
        if (pacienteId <= 0 || piezaDentalId <= 0)
        {
            return [];
        }

        var history = await repository.GetHistoryByPieceAsync(
            pacienteId,
            piezaDentalId,
            cantidad: 10,
            cancellationToken: cancellationToken);

        return history
            .Select(item => new HistorialOdontogramaDto(
                item.Fecha,
                item.EstadoAnterior,
                item.EstadoNuevo,
                item.Odontologo is null
                    ? "Administrador (ver auditoría)"
                    : $"{item.Odontologo.Nombres} {item.Odontologo.Apellidos}".Trim(),
                item.Observaciones))
            .ToList();
    }

    // =========================================================================================
    // 3) GUARDAR EL ESTADO DE UNA PIEZA  →  cuando un usuario autorizado edita un diente
    // =========================================================================================

    /// <summary>
    /// Cambia el estado de una pieza dental del paciente (sano, caries, restauración, etc.).
    /// Si es la primera vez que se toca esa pieza, crea el registro; si ya existía, lo actualiza.
    /// Deja el movimiento anotado en la auditoría.
    /// </summary>
    public async Task SaveAsync(
        int pacienteId,
        int piezaDentalId,
        EstadoOdontograma estado,
        string? observaciones,
        string userId,
        CancellationToken cancellationToken = default,
        int? consultaId = null)
    {
        if (pacienteId <= 0 || piezaDentalId <= 0)
        {
            throw new InvalidOperationException("Selecciona un paciente y una pieza dental válidos.");
        }
        if (!Enum.IsDefined(estado))
        {
            throw new InvalidOperationException("El estado seleccionado no es válido.");
        }
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("No se pudo identificar al usuario actual.");
        }

        // Los odontólogos se registran como responsables clínicos. Si el usuario es
        // administrador y no tiene perfil odontológico, el autor queda en auditoría.
        var odontologoId = await repository.GetOdontologoIdByUserAsync(userId, cancellationToken);
        if (odontologoId is null)
        {
            var usuario = await userManager.FindByIdAsync(userId);
            if (usuario is null || !await userManager.IsInRoleAsync(usuario, RolesOdentra.Administrador))
            {
                throw new InvalidOperationException("El usuario actual no está asociado a un odontólogo.");
            }
        }

        var paciente = await pacienteRepository.GetByIdAsync(pacienteId, cancellationToken)
            ?? throw new InvalidOperationException("El paciente seleccionado no existe.");
        if (paciente.Estado != EstadoRegistro.Activo)
        {
            throw new InvalidOperationException("No se puede actualizar el odontograma de un paciente inactivo.");
        }

        var piezas = await repository.GetPiecesAsync(cancellationToken);
        var pieza = piezas.FirstOrDefault(item => item.Id == piezaDentalId)
            ?? throw new InvalidOperationException("La pieza dental seleccionada no existe.");

        if (consultaId.HasValue &&
            !await repository.ConsultaPerteneceAPacienteAsync(consultaId.Value, pacienteId, cancellationToken))
        {
            throw new InvalidOperationException("La consulta seleccionada no pertenece al paciente.");
        }

        // Buscar el estado anterior antes de modificar el registro actual.
        var record = await repository.GetRecordAsync(pacienteId, piezaDentalId, cancellationToken);
        var estadoAnterior = record?.Estado ?? EstadoOdontograma.Sano;
        var nombrePaciente = $"{paciente.Nombres} {paciente.Apellidos}".Trim();
        var fecha = DateTime.UtcNow;
        var observacionesNormalizadas = string.IsNullOrWhiteSpace(observaciones) ? null : observaciones.Trim();

        // Si no existe, es el primer registro de la pieza para este paciente.
        if (record is null)
        {
            record = new RegistroOdontograma
            {
                PacienteId = pacienteId,
                PiezaDentalId = piezaDentalId,
                OdontologoId = odontologoId
            };
            await repository.AddAsync(record, cancellationToken);
        }

        record.Estado = estado;
        record.Observaciones = observacionesNormalizadas;
        record.OdontologoId = odontologoId;
        record.FechaModificacion = fecha;

        await repository.SaveChangesWithAuditAsync(
            record,
            new HistorialOdontograma
            {
                PacienteId = pacienteId,
                PiezaDentalId = piezaDentalId,
                EstadoAnterior = estadoAnterior,
                EstadoNuevo = estado,
                Observaciones = observacionesNormalizadas,
                OdontologoId = odontologoId,
                ConsultaId = consultaId,
                Fecha = fecha
            },
            new RegistroAuditoria
            {
                UsuarioId = userId,
                Accion = "Modificó",
                Modulo = "Odontograma",
                Entidad = nameof(RegistroOdontograma),
                Descripcion = $"Actualizó la pieza dental {pieza.NumeroFDI} del paciente {nombrePaciente} " +
                              $"({estadoAnterior} → {estado})."
            },
            cancellationToken);
    }
}
