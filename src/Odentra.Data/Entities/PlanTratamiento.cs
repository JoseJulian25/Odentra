namespace Odentra.Data.Entities;

public class PlanTratamiento
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public int? ConsultaId { get; set; }
    public int OdontologoId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public EstadoPlanTratamiento Estado { get; set; } = EstadoPlanTratamiento.Borrador;
    public string? Observaciones { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime? FechaModificacion { get; set; }

    public Paciente Paciente { get; set; } = null!;
    public ConsultaClinica? Consulta { get; set; }
    public Odontologo Odontologo { get; set; } = null!;
    public ICollection<PlanTratamientoItem> Items { get; set; } = [];
}
