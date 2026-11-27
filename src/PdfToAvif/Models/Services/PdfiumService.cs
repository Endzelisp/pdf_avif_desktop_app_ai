using System.Runtime.InteropServices;
using PdfToAvif.Interop;
using PdfToAvif.Models.DTOs;

namespace PdfToAvif.Models.Services;

public class PdfiumService : IPdfiumService
{
    private IntPtr _documentHandle = IntPtr.Zero;
    private bool _disposed = false;

    public bool OpenDocument(string filePath)
    {
        // Idempotente; lanza InvalidOperationException con mensaje amigable si pdfium.dll falta.
        PdfiumInterop.Initialize();

        // Cierra un documento abierto previamente para evitar fugas de handles.
        if (_documentHandle != IntPtr.Zero)
        {
            PdfiumInterop.FPDF_CloseDocument(_documentHandle);
            _documentHandle = IntPtr.Zero;
        }

        _documentHandle = PdfiumInterop.FPDF_LoadDocument(filePath, null);
        return _documentHandle != IntPtr.Zero;
    }

    public RenderedPage? RenderPage(int pageIndex, int dpi)
    {
        if (_documentHandle == IntPtr.Zero) return null;

        // La capa C# usa indexación 1-based (UI); pdfium usa 0-based.
        if (pageIndex < 1)
            throw new ArgumentOutOfRangeException(nameof(pageIndex), "El número de página debe ser 1-based (mayor o igual a 1).");

        IntPtr pageHandle = IntPtr.Zero;
        IntPtr bitmapHandle = IntPtr.Zero;

        try
        {
            pageHandle = PdfiumInterop.FPDF_LoadPage(_documentHandle, pageIndex - 1);
            if (pageHandle == IntPtr.Zero) return null;

            double widthPts = PdfiumInterop.FPDF_GetPageWidthF(pageHandle);
            double heightPts = PdfiumInterop.FPDF_GetPageHeightF(pageHandle);

            int widthPx = (int)(widthPts * (dpi / 72.0));
            int heightPx = (int)(heightPts * (dpi / 72.0));

            // BGRx (32 bpp, sin alfa): pdfium compone el contenido directamente sobre el
            // relleno blanco, evitando el alpha compositing en C# y el problema del fondo
            // negro que aparecía al preservar el canal alfa (INC-011).
            bitmapHandle = PdfiumInterop.FPDFBitmap_CreateEx(widthPx, heightPx, FPDFBitmapFormat.BGRx, IntPtr.Zero, 0);
            if (bitmapHandle == IntPtr.Zero) return null;

            PdfiumInterop.FPDFBitmap_FillRect(bitmapHandle, 0, 0, widthPx, heightPx, 0xFFFFFFFF);

            PdfiumInterop.FPDF_RenderPageBitmap(bitmapHandle, pageHandle, 0, 0, widthPx, heightPx, 0, 0);

            IntPtr bufferPtr = PdfiumInterop.FPDFBitmap_GetBuffer(bitmapHandle);
            if (bufferPtr == IntPtr.Zero) return null;

            int bufferSize = widthPx * heightPx * 4;
            byte[] pixels = new byte[bufferSize];
            Marshal.Copy(bufferPtr, pixels, 0, bufferSize);

            return new RenderedPage
            {
                // Orden BGRx; el codificador lo trata como BGRA con alfa ignorado.
                Pixels = pixels,
                Width = widthPx,
                Height = heightPx
            };
        }
        finally
        {
            if (bitmapHandle != IntPtr.Zero) PdfiumInterop.FPDFBitmap_Destroy(bitmapHandle);
            if (pageHandle != IntPtr.Zero) PdfiumInterop.FPDF_ClosePage(pageHandle);
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (_documentHandle != IntPtr.Zero)
        {
            PdfiumInterop.FPDF_CloseDocument(_documentHandle);
            _documentHandle = IntPtr.Zero;
        }
        _disposed = true;
    }

    ~PdfiumService()
    {
        Dispose(false);
    }
}
