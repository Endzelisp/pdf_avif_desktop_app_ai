namespace PdfToAvif.Models.Services;

public interface IFileNamingService
{
    string Generate(string prefix, int sequentialIndex);
}
