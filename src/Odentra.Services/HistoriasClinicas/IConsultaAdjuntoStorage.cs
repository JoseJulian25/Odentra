namespace Odentra.Services.HistoriasClinicas;

public interface IConsultaAdjuntoStorage
{
    Task<ConsultaAdjuntoStorageResult> GuardarAsync(
        int consultaId,
        string extension,
        Stream contenido,
        long tamanoMaximo,
        CancellationToken cancellationToken = default);

    Task<Stream?> AbrirLecturaAsync(string rutaRelativa, CancellationToken cancellationToken = default);

    Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default);
}

public sealed record ConsultaAdjuntoStorageResult(string RutaRelativa, long TamanoBytes);

public static class ConsultaAdjuntoRules
{
    public const long TamanoMaximoBytes = 10 * 1024 * 1024;
}
