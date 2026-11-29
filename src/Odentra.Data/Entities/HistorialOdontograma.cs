namespace Odentra.Data.Entities;

public class HistorialOdontograma
{
    public int Id { get; set; }
    public int PacienteId { get; set; }
    public int PiezaDentalId { get; set; }
    public EstadoOdontograma EstadoAnterior { get; set; }
    public EstadoOdontograma EstadoNuevo { get; set; }
    public string? Observaciones { get; set; }
    public int OdontologoId { get; set; }
    public int? ConsultaId { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;

    public Paciente Paciente { get; set; } = null!;
    public PiezaDental PiezaDental { get; set; } = null!;
    public Odontologo Odontologo { get; set; } = null!;
    public ConsultaClinica? Consulta { get; set; }
}
