using System.IO;
using PdfToAvif.Models.DTOs;

namespace PdfToAvif.Models.Services;

public class ConversionOrchestrator : IConversionOrchestrator
{
    private readonly IPdfiumService _pdfiumService;
    private readonly IAvifEncoderService _avifEncoder;
    private readonly IFileNamingService _fileNaming;
    private readonly IZipService _zipService;

    public ConversionOrchestrator(IPdfiumService pdfiumService, IAvifEncoderService avifEncoder, IFileNamingService fileNaming, IZipService zipService)
    {
        _pdfiumService = pdfiumService;
        _avifEncoder = avifEncoder;
        _fileNaming = fileNaming;
        _zipService = zipService;
    }

    public async Task<ConversionResult> ExecuteAsync(ConversionSettings settings, IProgress<ConversionProgress> progress, CancellationToken token)
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "PdfToAvif_" + Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempDir);

            if (!_pdfiumService.OpenDocument(settings.PdfFilePath))
                return new ConversionResult { Success = false, Message = "No se pudo abrir el PDF." };

            int totalPages = settings.PagesToConvert.Count;
            int currentCount = 0;

            foreach (var pageNum in settings.PagesToConvert)
            {
                if (token.IsCancellationRequested)
                    break;

                // Si una página falla, la conversión falla de forma explícita en lugar de
                // omitirla silenciosamente (lo que desalineaba los nombres de archivo).
                var renderedPage = _pdfiumService.RenderPage(pageNum, (int)settings.Resolution);
                if (renderedPage == null)
                    return new ConversionResult { Success = false, Message = $"No se pudo renderizar la página {pageNum}." };

                byte[]? avifBytes = _avifEncoder.Encode(renderedPage, settings.Quality);
                if (avifBytes == null)
                    return new ConversionResult { Success = false, Message = $"No se pudo codificar la página {pageNum} en AVIF." };

                currentCount++;
                string fileName = _fileNaming.Generate(settings.Prefix, currentCount);
                string filePath = Path.Combine(tempDir, fileName);
                await File.WriteAllBytesAsync(filePath, avifBytes, token);

                progress.Report(new ConversionProgress { CurrentPage = currentCount, TotalPages = totalPages });
            }

            if (token.IsCancellationRequested)
                return new ConversionResult { Success = false, Message = "Operación cancelada. Resultados parciales eliminados." };

            if (currentCount == 0)
                return new ConversionResult { Success = false, Message = "No hay páginas para convertir. Revise el rango de páginas." };

            if (currentCount == 1)
            {
                string singleFile = Directory.GetFiles(tempDir)[0];
                string destFile = Path.Combine(settings.OutputPath, Path.GetFileName(singleFile));
                File.Move(singleFile, destFile, true);
                return new ConversionResult { Success = true, Message = "Conversión completada." };
            }

            string zipName = $"{Path.GetFileNameWithoutExtension(settings.PdfFilePath)}.zip";
            string zipPath = Path.Combine(settings.OutputPath, zipName);
            _zipService.CreateFromDirectory(tempDir, zipPath);
            return new ConversionResult { Success = true, Message = "Conversión empaquetada en ZIP." };
        }
        catch (OperationCanceledException)
        {
            return new ConversionResult { Success = false, Message = "Operación cancelada. Resultados parciales eliminados." };
        }
        catch (Exception ex)
        {
            return new ConversionResult { Success = false, Message = $"Error: {ex.Message}" };
        }
        finally
        {
            TryDeleteDirectory(tempDir);
            _pdfiumService.Dispose();
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, true);
        }
        catch
        {
            // Limpieza best-effort: no debe enmascarar el error real de la conversión.
        }
    }
}
