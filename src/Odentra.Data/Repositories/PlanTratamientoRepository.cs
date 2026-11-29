using Microsoft.EntityFrameworkCore;
using Odentra.Data.Entities;

namespace Odentra.Data.Repositories;

public sealed class PlanTratamientoRepository(ApplicationDbContext dbContext)
    : IPlanTratamientoRepository
{
    public Task<PlanTratamiento?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        QueryDetails()
            .AsNoTracking()
            .FirstOrDefaultAsync(plan => plan.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PlanTratamiento>> GetByConsultaAsync(
        int consultaId,
        CancellationToken cancellationToken = default) =>
        await QueryDetails()
            .AsNoTracking()
            .Where(plan => plan.ConsultaId == consultaId)
            .OrderByDescending(plan => plan.Fecha)
            .ThenByDescending(plan => plan.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PlanTratamiento>> GetByPacienteAsync(
        int pacienteId,
        CancellationToken cancellationToken = default) =>
        await QueryDetails()
            .AsNoTracking()
            .Where(plan => plan.PacienteId == pacienteId)
            .OrderByDescending(plan => plan.Fecha)
            .ThenByDescending(plan => plan.Id)
            .ToListAsync(cancellationToken);

    public Task<PlanTratamiento?> GetForUpdateAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        QueryDetails()
            .FirstOrDefaultAsync(plan => plan.Id == id, cancellationToken);

    public async Task AddAsync(PlanTratamiento plan, CancellationToken cancellationToken = default) =>
        await dbContext.PlanesTratamiento.AddAsync(plan, cancellationToken);

    public async Task AddItemAsync(
        PlanTratamientoItem item,
        CancellationToken cancellationToken = default) =>
        await dbContext.PlanesTratamientoItems.AddAsync(item, cancellationToken);

    public void RemoveItem(PlanTratamientoItem item) =>
        dbContext.PlanesTratamientoItems.Remove(item);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<PlanTratamiento> QueryDetails() =>
        dbContext.PlanesTratamiento
            .Include(plan => plan.Paciente)
            .Include(plan => plan.Consulta)
            .Include(plan => plan.Odontologo)
            .Include(plan => plan.Items)
                .ThenInclude(item => item.Tratamiento)
            .Include(plan => plan.Items)
                .ThenInclude(item => item.PiezaDental)
            .Include(plan => plan.Items)
                .ThenInclude(item => item.TratamientoRealizado)
                    .ThenInclude(realizado => realizado!.Pagos)
            .AsSplitQuery();
}
