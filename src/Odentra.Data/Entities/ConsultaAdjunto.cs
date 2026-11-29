namespace Odentra.Data.Entities;

public class ConsultaAdjunto
{
    public int Id { get; set; }
    public int ConsultaClinicaId { get; set; }
    public string NombreOriginal { get; set; } = string.Empty;
    public string RutaRelativa { get; set; } = string.Empty;
    public string TipoMime { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
    public DateTime Fecha { get; set; } = DateTime.UtcNow;
    public string UsuarioId { get; set; } = string.Empty;

    public ConsultaClinica ConsultaClinica { get; set; } = null!;
    public Usuario Usuario { get; set; } = null!;
}
