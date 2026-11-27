using System.IO;
using System.IO.Compression;

namespace PdfToAvif.Models.Services;

public class ZipService : IZipService
{
    public void CreateFromDirectory(string sourceDir, string destinationPath)
    {
        // Sobrescribe un ZIP existente para mantener coherencia con el caso de página
        // única (que usa File.Move con overwrite). Fastest: AVIF ya está comprimido.
        if (File.Exists(destinationPath))
            File.Delete(destinationPath);

        ZipFile.CreateFromDirectory(sourceDir, destinationPath, CompressionLevel.Fastest, false);
    }
}
