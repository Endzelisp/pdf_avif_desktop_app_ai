namespace PdfToAvif.Models.Services;

public interface IZipService
{
    void CreateFromDirectory(string sourceDir, string destinationPath);
}
