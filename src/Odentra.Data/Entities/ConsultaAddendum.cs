namespace Odentra.Data.Entities;

public class ConsultaAddendum
{
    public int Id { get; set; }
    public int ConsultaClinicaId { get; set; }
    public string Texto { get; set; } = string.Empty;
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string UsuarioId { get; set; } = string.Empty;

    public ConsultaClinica ConsultaClinica { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
