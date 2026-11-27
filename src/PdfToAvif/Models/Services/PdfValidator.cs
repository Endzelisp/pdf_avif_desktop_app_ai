using System.IO;
using PdfToAvif.Interop;
using PdfToAvif.Models.DTOs;

namespace PdfToAvif.Models.Services;

public class PdfValidator : IPdfValidator
{
    /// <inheritdoc/>
    public PdfInfo GetPdfInfo(string filePath)
    {
        if (!File.Exists(filePath) || !string.Equals(Path.GetExtension(filePath), ".pdf", StringComparison.OrdinalIgnoreCase))
            return new PdfInfo { IsValid = false };

        // Lanza InvalidOperationException con mensaje amigable si pdfium.dll no está disponible.
        PdfiumInterop.Initialize();

        var doc = PdfiumInterop.FPDF_LoadDocument(filePath, null);
        if (doc == IntPtr.Zero)
            return new PdfInfo { IsValid = false }; // Corrupto o inválido (RF-15)

        try
        {
            uint permissions = PdfiumInterop.FPDF_GetDocPermissions(doc);
            int count = PdfiumInterop.FPDF_GetPageCount(doc);
            return new PdfInfo
            {
                IsValid = true,
                // FPDF_GetDocPermissions devuelve 0xFFFFFFFF (-1) cuando el documento
                // no tiene gestor de seguridad (no está cifrado). Cualquier otro valor
                // indica un PDF cifrado/protegido.
                IsProtected = permissions != unchecked((uint)-1),
                PageCount = count
            };
        }
        finally
        {
            PdfiumInterop.FPDF_CloseDocument(doc);
        }
    }
}
