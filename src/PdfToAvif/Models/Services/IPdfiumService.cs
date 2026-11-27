using PdfToAvif.Models.DTOs;

namespace PdfToAvif.Models.Services;

public interface IPdfiumService : IDisposable
{
    bool OpenDocument(string filePath);
    RenderedPage? RenderPage(int pageIndex, int dpi);
}
