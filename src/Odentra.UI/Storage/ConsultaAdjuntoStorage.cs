using Odentra.Services.HistoriasClinicas;

namespace Odentra.UI.Storage;

public sealed class ConsultaAdjuntoStorage : IConsultaAdjuntoStorage
{
    private static readonly HashSet<string> ExtensionesPermitidas =
        [".jpg", ".jpeg", ".png", ".webp", ".pdf"];

    private readonly string _directorioDatos;

    public ConsultaAdjuntoStorage(IWebHostEnvironment environment)
    {
        var raizContenido = Path.GetFullPath(environment.ContentRootPath);
        _directorioDatos = Path.GetFullPath(Path.Combine(raizContenido, "App_Data"));
        var raizWeb = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(raizContenido, "wwwroot"))
            .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (_directorioDatos.StartsWith(raizWeb, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("El almacenamiento de adjuntos debe permanecer fuera de wwwroot.");
        }
    }

    public async Task<ConsultaAdjuntoStorageResult> GuardarAsync(
        int consultaId,
        string extension,
        Stream contenido,
        long tamanoMaximo,
        CancellationToken cancellationToken = default)
    {
        if (consultaId <= 0 || !ExtensionesPermitidas.Contains(extension) || !contenido.CanRead)
        {
            throw new InvalidOperationException("No se puede almacenar el archivo de la consulta.");
        }
        if (tamanoMaximo <= 0 || tamanoMaximo > ConsultaAdjuntoRules.TamanoMaximoBytes)
        {
            throw new InvalidOperationException("El límite de tamaño del archivo no es válido.");
        }

        var rutaRelativa = Path.Combine("consultas", consultaId.ToString(), $"{Guid.NewGuid():N}{extension}")
            .Replace(Path.DirectorySeparatorChar, '/');
        var rutaCompleta = ResolverRuta(rutaRelativa);
        Directory.CreateDirectory(Path.GetDirectoryName(rutaCompleta)!);

        var completado = false;
        long totalBytes = 0;
        try
        {
            await using (var destino = new FileStream(
                rutaCompleta,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                var buffer = new byte[81920];
                int leidos;
                while ((leidos = await contenido.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
                {
                    totalBytes += leidos;
                    if (totalBytes > tamanoMaximo)
                    {
                        throw new InvalidOperationException("El archivo supera el límite de 10 MB.");
                    }

                    await destino.WriteAsync(buffer.AsMemory(0, leidos), cancellationToken);
                }

                await destino.FlushAsync(cancellationToken);
            }

            if (totalBytes == 0)
            {
                throw new InvalidOperationException("El archivo está vacío.");
            }

            completado = true;
            return new ConsultaAdjuntoStorageResult(rutaRelativa, totalBytes);
        }
        finally
        {
            if (!completado && File.Exists(rutaCompleta))
            {
                File.Delete(rutaCompleta);
            }
        }
    }

    public Task<Stream?> AbrirLecturaAsync(
        string rutaRelativa,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rutaCompleta = ResolverRuta(rutaRelativa);
        if (!File.Exists(rutaCompleta))
        {
            return Task.FromResult<Stream?>(null);
        }

        Stream contenido = new FileStream(
            rutaCompleta,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult<Stream?>(contenido);
    }

    public Task EliminarAsync(string rutaRelativa, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var rutaCompleta = ResolverRuta(rutaRelativa);
        if (File.Exists(rutaCompleta))
        {
            File.Delete(rutaCompleta);
        }

        return Task.CompletedTask;
    }

    private string ResolverRuta(string rutaRelativa)
    {
        var partes = rutaRelativa?.Split('/') ?? [];
        if (string.IsNullOrWhiteSpace(rutaRelativa)
            || Path.IsPathRooted(rutaRelativa)
            || rutaRelativa.Contains("..", StringComparison.Ordinal)
            || rutaRelativa.Contains('\\')
            || partes.Length != 3
            || partes[0] != "consultas"
            || !int.TryParse(partes[1], out var consultaId)
            || consultaId <= 0
            || !EsNombreAlmacenadoValido(partes[2]))
        {
            throw new InvalidOperationException("La ruta del adjunto no es válida.");
        }

        var rutaRaiz = Path.GetFullPath(_directorioDatos);
        var rutaCompleta = Path.GetFullPath(Path.Combine(
            rutaRaiz,
            rutaRelativa.Replace('/', Path.DirectorySeparatorChar)));
        var prefijoRaiz = rutaRaiz.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!rutaCompleta.StartsWith(prefijoRaiz, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La ruta del adjunto está fuera del almacenamiento privado.");
        }

        return rutaCompleta;
    }

    private static bool EsNombreAlmacenadoValido(string nombre)
    {
        var extension = Path.GetExtension(nombre).ToLowerInvariant();
        return ExtensionesPermitidas.Contains(extension)
               && Guid.TryParseExact(Path.GetFileNameWithoutExtension(nombre), "N", out _);
    }
}
