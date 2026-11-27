using PdfToAvif.Models.DTOs;

namespace PdfToAvif.Models.Services;

public interface IConversionOrchestrator
{
    Task<ConversionResult> ExecuteAsync(ConversionSettings settings, IProgress<ConversionProgress> progress, CancellationToken token);
}
