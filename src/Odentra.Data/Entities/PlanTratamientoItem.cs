namespace Odentra.Data.Entities;

public class PlanTratamientoItem
{
    public int Id { get; set; }
    public int PlanTratamientoId { get; set; }
    public int TratamientoId { get; set; }
    public int? PiezaDentalId { get; set; }
    public decimal Precio { get; set; }
    public int Sesiones { get; set; } = 1;
    public EstadoPlanItem Estado { get; set; } = EstadoPlanItem.Pendiente;
    public string? Observaciones { get; set; }
    public int? TratamientoRealizadoId { get; set; }

    public PlanTratamiento PlanTratamiento { get; set; } = null!;
    public Tratamiento Tratamiento { get; set; } = null!;
    public PiezaDental? PiezaDental { get; set; }
    public TratamientoRealizado? TratamientoRealizado { get; set; }
}
