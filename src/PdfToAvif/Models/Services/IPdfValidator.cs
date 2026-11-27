using PdfToAvif.Models.DTOs;

namespace PdfToAvif.Models.Services;

public interface IPdfValidator
{
    /// <summary>
    /// Abre el documento PDF una sola vez y devuelve validez, protección y número de páginas.
    /// </summary>
    PdfInfo GetPdfInfo(string filePath);
}
