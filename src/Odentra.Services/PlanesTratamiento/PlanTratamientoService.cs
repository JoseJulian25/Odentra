using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Odentra.Data;
using Odentra.Data.Entities;
using Odentra.Data.Repositories;
using Odentra.Services.Auditoria;
using Odentra.Services.PlanesTratamiento.DTOs;
using Odentra.Services.Tratamientos;

namespace Odentra.Services.PlanesTratamiento;

public sealed class PlanTratamientoService(
    IPlanTratamientoRepository repository,
    ITratamientoRepository tratamientoRepository,
    ApplicationDbContext dbContext,
    IAuditoriaService auditoriaService) : IPlanTratamientoService
{
    private const decimal PrecioMaximo = 9999999999.99m;

    public async Task<PlanTratamientoDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        var plan = await repository.GetByIdAsync(id, cancellationToken);
        return plan is null ? null : ToDto(plan);
    }

    public async Task<IReadOnlyList<PlanTratamientoDto>> GetByConsultaAsync(
        int consultaId,
        CancellationToken cancellationToken = default)
    {
        if (consultaId <= 0)
        {
            return [];
        }

        var planes = await repository.GetByConsultaAsync(consultaId, cancellationToken);
        return planes.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<PlanTratamientoDto>> GetByPacienteAsync(
        int pacienteId,
        CancellationToken cancellationToken = default)
    {
        if (pacienteId <= 0)
        {
            return [];
        }

        var planes = await repository.GetByPacienteAsync(pacienteId, cancellationToken);
        return planes.Select(ToDto).ToList();
    }

    public async Task<int> CreateAsync(
        PlanTratamientoFormDto model,
        CancellationToken cancellationToken = default)
    {
        Validar(model);
        if (model.Fecha == default)
        {
            throw new InvalidOperationException("La fecha del plan es obligatoria.");
        }
        if (model.Fecha.Date > DateTime.Today)
        {
            throw new InvalidOperationException("La fecha del plan no puede ser futura.");
        }

        var paciente = await tratamientoRepository.GetPacienteAsync(model.PacienteId, cancellationToken)
            ?? throw new InvalidOperationException("El paciente seleccionado no existe.");
        if (paciente.Estado != EstadoRegistro.Activo)
        {
            throw new InvalidOperationException("El paciente seleccionado está inactivo.");
        }

        var odontologo = await tratamientoRepository.GetOdontologoAsync(model.OdontologoId, cancellationToken)
            ?? throw new InvalidOperationException("El odontólogo seleccionado no existe.");
        if (odontologo.Estado != EstadoRegistro.Activo)
        {
            throw new InvalidOperationException("El odontólogo seleccionado está inactivo.");
        }

        if (model.ConsultaId.HasValue)
        {
            var consulta = (await tratamientoRepository.GetConsultasPacienteAsync(
                    model.PacienteId,
                    cancellationToken))
                .FirstOrDefault(item => item.Id == model.ConsultaId.Value)
                ?? throw new InvalidOperationException("La consulta seleccionada no pertenece al paciente.");

            if (consulta.OdontologoId != model.OdontologoId)
            {
                throw new InvalidOperationException("El odontólogo del plan debe coincidir con el de la consulta.");
            }
        }

        var plan = new PlanTratamiento
        {
            PacienteId = model.PacienteId,
            ConsultaId = model.ConsultaId,
            OdontologoId = model.OdontologoId,
            Fecha = ToUtcDate(model.Fecha),
            Estado = EstadoPlanTratamiento.Borrador,
            Observaciones = Normalizar(model.Observaciones)
        };

        await ExecuteInTransactionAsync(async () =>
        {
            await repository.AddAsync(plan, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Creó", nameof(PlanTratamiento), plan.Id,
                $"Creó un plan de tratamiento para {NombreCompleto(paciente.Nombres, paciente.Apellidos)}.",
                cancellationToken);
        }, cancellationToken);

        return plan.Id;
    }

    public async Task<int> AddItemAsync(
        PlanItemFormDto model,
        CancellationToken cancellationToken = default)
    {
        Validar(model);
        ValidarSubtotal(model.Precio, model.Sesiones);

        var plan = await ObtenerPlanParaEdicionAsync(model.PlanTratamientoId, cancellationToken);
        EnsureBorrador(plan);
        var tratamiento = await ObtenerTratamientoActivoAsync(model.TratamientoId, cancellationToken);
        await EnsurePiezaExisteAsync(model.PiezaDentalId, cancellationToken);

        var item = new PlanTratamientoItem
        {
            PlanTratamientoId = plan.Id,
            TratamientoId = tratamiento.Id,
            PiezaDentalId = model.PiezaDentalId,
            Precio = model.Precio,
            Sesiones = model.Sesiones,
            Estado = EstadoPlanItem.Pendiente,
            Observaciones = Normalizar(model.Observaciones)
        };

        plan.FechaModificacion = DateTime.UtcNow;
        await ExecuteInTransactionAsync(async () =>
        {
            await repository.AddItemAsync(item, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Agregó", nameof(PlanTratamientoItem), item.Id,
                $"Agregó '{tratamiento.Nombre}' al plan #{plan.Id}.",
                cancellationToken);
        }, cancellationToken);

        return item.Id;
    }

    public async Task UpdateItemAsync(
        PlanItemFormDto model,
        CancellationToken cancellationToken = default)
    {
        Validar(model);
        ValidarSubtotal(model.Precio, model.Sesiones);

        var plan = await ObtenerPlanParaEdicionAsync(model.PlanTratamientoId, cancellationToken);
        EnsureBorrador(plan);
        var item = plan.Items.FirstOrDefault(candidate => candidate.Id == model.Id)
            ?? throw new InvalidOperationException("El ítem no pertenece a este plan.");
        if (item.Estado != EstadoPlanItem.Pendiente || item.TratamientoRealizadoId.HasValue)
        {
            throw new InvalidOperationException("Solo se pueden editar ítems pendientes que no se hayan ejecutado.");
        }

        var tratamiento = await ObtenerTratamientoActivoAsync(model.TratamientoId, cancellationToken);
        await EnsurePiezaExisteAsync(model.PiezaDentalId, cancellationToken);

        item.TratamientoId = tratamiento.Id;
        item.PiezaDentalId = model.PiezaDentalId;
        item.Precio = model.Precio;
        item.Sesiones = model.Sesiones;
        item.Observaciones = Normalizar(model.Observaciones);
        plan.FechaModificacion = DateTime.UtcNow;

        await ExecuteInTransactionAsync(async () =>
        {
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Modificó", nameof(PlanTratamientoItem), item.Id,
                $"Modificó '{tratamiento.Nombre}' en el plan #{plan.Id}.",
                cancellationToken);
        }, cancellationToken);
    }

    public async Task RemoveItemAsync(
        int planId,
        int itemId,
        CancellationToken cancellationToken = default)
    {
        var plan = await ObtenerPlanParaEdicionAsync(planId, cancellationToken);
        EnsureBorrador(plan);
        var item = plan.Items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new InvalidOperationException("El ítem no pertenece a este plan.");
        if (item.Estado != EstadoPlanItem.Pendiente || item.TratamientoRealizadoId.HasValue)
        {
            throw new InvalidOperationException("Solo se pueden eliminar ítems pendientes que no se hayan ejecutado.");
        }

        repository.RemoveItem(item);
        plan.FechaModificacion = DateTime.UtcNow;
        await ExecuteInTransactionAsync(async () =>
        {
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Eliminó", nameof(PlanTratamientoItem), itemId,
                $"Eliminó un ítem del plan #{plan.Id}.",
                cancellationToken);
        }, cancellationToken);
    }

    public async Task AprobarAsync(int planId, CancellationToken cancellationToken = default)
    {
        var plan = await ObtenerPlanParaEdicionAsync(planId, cancellationToken);
        EnsureBorrador(plan);
        if (plan.Items.All(item => item.Estado != EstadoPlanItem.Pendiente))
        {
            throw new InvalidOperationException("El plan necesita al menos un ítem pendiente para poder aprobarse.");
        }

        plan.Estado = EstadoPlanTratamiento.Aprobado;
        plan.FechaModificacion = DateTime.UtcNow;
        await GuardarCambioPlanAsync(plan, "Aprobó", "Aprobó el plan de tratamiento.", cancellationToken);
    }

    public async Task<int> EjecutarItemAsync(
        int planId,
        int itemId,
        CancellationToken cancellationToken = default)
    {
        var plan = await ObtenerPlanParaEdicionAsync(planId, cancellationToken);
        if (plan.Estado is not (EstadoPlanTratamiento.Aprobado or EstadoPlanTratamiento.EnEjecucion))
        {
            throw new InvalidOperationException("El plan debe estar aprobado para ejecutar un ítem.");
        }

        var item = plan.Items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new InvalidOperationException("El ítem no pertenece a este plan.");
        if (item.Estado != EstadoPlanItem.Pendiente || item.TratamientoRealizadoId.HasValue)
        {
            throw new InvalidOperationException("Este ítem ya fue ejecutado o no está pendiente.");
        }

        var paciente = plan.Paciente;
        if (paciente.Estado != EstadoRegistro.Activo)
        {
            throw new InvalidOperationException("El paciente del plan está inactivo.");
        }
        if (plan.Odontologo.Estado != EstadoRegistro.Activo)
        {
            throw new InvalidOperationException("El odontólogo del plan está inactivo.");
        }

        var tratamiento = await ObtenerTratamientoActivoAsync(item.TratamientoId, cancellationToken);
        await EnsurePiezaExisteAsync(item.PiezaDentalId, cancellationToken);
        var precioTotal = item.Precio * item.Sesiones;
        ValidarSubtotal(item.Precio, item.Sesiones);

        var realizado = new TratamientoRealizado
        {
            PacienteId = plan.PacienteId,
            TratamientoId = item.TratamientoId,
            OdontologoId = plan.OdontologoId,
            PiezaDentalId = item.PiezaDentalId,
            ConsultaId = plan.ConsultaId,
            Fecha = DateTime.UtcNow,
            Precio = precioTotal,
            Estado = EstadoTratamiento.EnProceso,
            Observaciones = Normalizar(item.Observaciones)
        };

        item.TratamientoRealizado = realizado;
        item.Estado = EstadoPlanItem.EnProceso;
        plan.Estado = EstadoPlanTratamiento.EnEjecucion;
        plan.FechaModificacion = DateTime.UtcNow;

        await ExecuteInTransactionAsync(async () =>
        {
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Ejecutó", nameof(PlanTratamientoItem), item.Id,
                $"Ejecutó '{tratamiento.Nombre}' del plan #{plan.Id}.",
                cancellationToken);
            await AuditarAsync("Registró", nameof(TratamientoRealizado), realizado.Id,
                $"Registró '{tratamiento.Nombre}' desde el plan #{plan.Id}.",
                cancellationToken);
        }, cancellationToken);

        return realizado.Id;
    }

    public async Task CompletarItemAsync(
        int planId,
        int itemId,
        CancellationToken cancellationToken = default)
    {
        var plan = await ObtenerPlanParaEdicionAsync(planId, cancellationToken);
        var item = plan.Items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new InvalidOperationException("El ítem no pertenece a este plan.");
        if (item.Estado != EstadoPlanItem.EnProceso || item.TratamientoRealizado is null)
        {
            throw new InvalidOperationException("Solo se pueden completar ítems que estén en proceso.");
        }

        item.Estado = EstadoPlanItem.Completado;
        // Solo se completa clínicamente. Los pagos y su estado financiero son independientes:
        // este método no crea, modifica ni marca pagos como completados.
        item.TratamientoRealizado.Estado = EstadoTratamiento.Completado;
        plan.FechaModificacion = DateTime.UtcNow;
        MarcarPlanCompletadoSiCorresponde(plan);

        await ExecuteInTransactionAsync(async () =>
        {
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Completó", nameof(PlanTratamientoItem), item.Id,
                $"Completó un ítem del plan #{plan.Id}.",
                cancellationToken);
            await AuditarAsync("Completó", nameof(TratamientoRealizado), item.TratamientoRealizado.Id,
                $"Completó el tratamiento realizado desde el plan #{plan.Id}.",
                cancellationToken);
        }, cancellationToken);
    }

    public async Task CancelarItemAsync(
        int planId,
        int itemId,
        CancellationToken cancellationToken = default)
    {
        var plan = await ObtenerPlanParaEdicionAsync(planId, cancellationToken);
        var item = plan.Items.FirstOrDefault(candidate => candidate.Id == itemId)
            ?? throw new InvalidOperationException("El ítem no pertenece a este plan.");
        if (item.Estado is EstadoPlanItem.Completado or EstadoPlanItem.Cancelado)
        {
            throw new InvalidOperationException("El ítem ya está completado o cancelado.");
        }
        if (item.TratamientoRealizado is not null && item.TratamientoRealizado.Pagos.Count != 0)
        {
            throw new InvalidOperationException("No se puede cancelar un tratamiento que ya tiene pagos.");
        }

        item.Estado = EstadoPlanItem.Cancelado;
        if (item.TratamientoRealizado is not null)
        {
            item.TratamientoRealizado.Estado = EstadoTratamiento.Cancelado;
        }

        plan.FechaModificacion = DateTime.UtcNow;
        MarcarPlanCompletadoSiCorresponde(plan);
        await ExecuteInTransactionAsync(async () =>
        {
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync("Canceló", nameof(PlanTratamientoItem), item.Id,
                $"Canceló un ítem del plan #{plan.Id}.",
                cancellationToken);
            if (item.TratamientoRealizado is not null)
            {
                await AuditarAsync("Canceló", nameof(TratamientoRealizado), item.TratamientoRealizado.Id,
                    $"Canceló el tratamiento realizado desde el plan #{plan.Id}.",
                    cancellationToken);
            }
        }, cancellationToken);
    }

    public async Task CancelarAsync(int planId, CancellationToken cancellationToken = default)
    {
        var plan = await ObtenerPlanParaEdicionAsync(planId, cancellationToken);
        if (plan.Estado is EstadoPlanTratamiento.Completado or EstadoPlanTratamiento.Cancelado)
        {
            throw new InvalidOperationException("El plan ya está completado o cancelado.");
        }

        plan.Estado = EstadoPlanTratamiento.Cancelado;
        plan.FechaModificacion = DateTime.UtcNow;
        foreach (var item in plan.Items.Where(item => item.Estado == EstadoPlanItem.Pendiente))
        {
            item.Estado = EstadoPlanItem.Cancelado;
        }

        await GuardarCambioPlanAsync(plan, "Canceló", "Canceló el plan de tratamiento.", cancellationToken);
    }

    private async Task<PlanTratamiento> ObtenerPlanParaEdicionAsync(
        int planId,
        CancellationToken cancellationToken) =>
        planId <= 0
            ? throw new InvalidOperationException("El plan seleccionado no es válido.")
            : await repository.GetForUpdateAsync(planId, cancellationToken)
              ?? throw new InvalidOperationException("El plan de tratamiento no existe.");

    private async Task<Tratamiento> ObtenerTratamientoActivoAsync(
        int tratamientoId,
        CancellationToken cancellationToken)
    {
        var tratamiento = await tratamientoRepository.GetByIdAsync(tratamientoId, cancellationToken)
            ?? throw new InvalidOperationException("El tratamiento seleccionado no existe.");
        if (tratamiento.Estado != EstadoRegistro.Activo)
        {
            throw new InvalidOperationException("El tratamiento seleccionado está inactivo y no puede usarse en un plan.");
        }

        return tratamiento;
    }

    private async Task EnsurePiezaExisteAsync(int? piezaDentalId, CancellationToken cancellationToken)
    {
        if (piezaDentalId.HasValue &&
            !await tratamientoRepository.PiezaExisteAsync(piezaDentalId.Value, cancellationToken))
        {
            throw new InvalidOperationException("La pieza dental seleccionada no existe.");
        }
    }

    private async Task GuardarCambioPlanAsync(
        PlanTratamiento plan,
        string accion,
        string descripcion,
        CancellationToken cancellationToken)
    {
        await ExecuteInTransactionAsync(async () =>
        {
            await repository.SaveChangesAsync(cancellationToken);
            await AuditarAsync(accion, nameof(PlanTratamiento), plan.Id, descripcion, cancellationToken);
        }, cancellationToken);
    }

    private async Task AuditarAsync(
        string accion,
        string entidad,
        int id,
        string descripcion,
        CancellationToken cancellationToken) =>
        await auditoriaService.RegistrarAsync(
            accion,
            "Planes de tratamiento",
            entidad,
            id,
            descripcion,
            cancellationToken);

    private async Task ExecuteInTransactionAsync(
        Func<Task> operacion,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await operacion();
        await transaction.CommitAsync(cancellationToken);
    }

    private static PlanTratamientoDto ToDto(PlanTratamiento plan)
    {
        var items = plan.Items
            .OrderBy(item => item.Id)
            .Select(item => new PlanTratamientoItemDto(
                item.Id,
                item.TratamientoId,
                item.Tratamiento.Nombre,
                item.PiezaDentalId,
                item.PiezaDental is null ? null : $"{item.PiezaDental.NumeroFDI} · {item.PiezaDental.Nombre}",
                item.Precio,
                item.Sesiones,
                item.Precio * item.Sesiones,
                item.Estado,
                item.Observaciones,
                item.TratamientoRealizadoId))
            .ToList();

        return new PlanTratamientoDto(
            plan.Id,
            plan.PacienteId,
            NombreCompleto(plan.Paciente.Nombres, plan.Paciente.Apellidos),
            plan.ConsultaId,
            plan.OdontologoId,
            NombreCompleto(plan.Odontologo.Nombres, plan.Odontologo.Apellidos),
            plan.Fecha,
            plan.Estado,
            plan.Observaciones,
            plan.FechaCreacion,
            plan.FechaModificacion,
            items.Sum(item => item.Subtotal),
            items.Where(item => item.Estado is EstadoPlanItem.EnProceso or EstadoPlanItem.Completado)
                .Sum(item => item.Subtotal),
            items.Where(item => item.Estado == EstadoPlanItem.Pendiente).Sum(item => item.Subtotal),
            items);
    }

    private static void EnsureBorrador(PlanTratamiento plan)
    {
        if (plan.Estado != EstadoPlanTratamiento.Borrador)
        {
            throw new InvalidOperationException("Solo se puede modificar un plan en estado Borrador.");
        }
    }

    private static void MarcarPlanCompletadoSiCorresponde(PlanTratamiento plan)
    {
        if (plan.Estado != EstadoPlanTratamiento.Cancelado &&
            plan.Items.Count != 0 &&
            plan.Items.All(item => item.Estado is EstadoPlanItem.Completado or EstadoPlanItem.Cancelado))
        {
            plan.Estado = EstadoPlanTratamiento.Completado;
        }
    }

    private static void Validar(object model)
    {
        var resultados = new List<ValidationResult>();
        if (!Validator.TryValidateObject(
                model,
                new ValidationContext(model),
                resultados,
                validateAllProperties: true))
        {
            var mensaje = string.Join(" ", resultados.Select(resultado => resultado.ErrorMessage));
            throw new InvalidOperationException(mensaje);
        }
    }

    private static void ValidarSubtotal(decimal precio, int sesiones)
    {
        if (precio * sesiones > PrecioMaximo)
        {
            throw new InvalidOperationException("El total del ítem excede el máximo permitido.");
        }
    }

    private static string NombreCompleto(string nombres, string apellidos) =>
        $"{nombres} {apellidos}".Trim();

    private static string? Normalizar(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTime ToUtcDate(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
        };
}
