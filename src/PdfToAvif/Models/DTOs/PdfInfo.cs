namespace PdfToAvif.Models.DTOs;

/// <summary>
/// Resultado de la validación unificada de un PDF.
/// Permite obtener IsValid, IsProtected y PageCount abriendo el documento una sola vez.
/// </summary>
public class PdfInfo
{
    public bool IsValid { get; set; }
    public bool IsProtected { get; set; }
    public int PageCount { get; set; }
}
