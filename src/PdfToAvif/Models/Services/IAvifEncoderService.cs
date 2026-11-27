using PdfToAvif.Models.DTOs;
using PdfToAvif.Models.Enums;

namespace PdfToAvif.Models.Services;

public interface IAvifEncoderService
{
    byte[]? Encode(RenderedPage page, AvifQuality quality);
}
