namespace PdfToAvif.Models.Services;

public class FileNamingService : IFileNamingService
{
    public string Generate(string prefix, int sequentialIndex)
    {
        // RF-08: Formato {prefix}_{NNN}.avif
        return $"{prefix}_{sequentialIndex:D3}.avif";
    }
}
