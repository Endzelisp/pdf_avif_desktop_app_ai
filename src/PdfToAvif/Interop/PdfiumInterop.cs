using System.Runtime.InteropServices;

namespace PdfToAvif.Interop;

public static class PdfiumInterop
{
    private const string DllName = "pdfium.dll";

    private const string LoadFailureMessage =
        "No se pudo cargar la librería nativa 'pdfium.dll'. Asegúrese de que las dependencias existen en el directorio de la aplicación.";

    private static readonly object SyncRoot = new();
    private static bool _initialized;

    /// <summary>
    /// Inicializa pdfium de forma explícita, idempotente y thread-safe.
    /// No usa constructor estático: un fallo de carga no rompe el tipo ni produce
    /// TypeInitializationException; el error se traduce a un mensaje amigable y se
    /// puede reintentar sin reiniciar la aplicación.
    /// </summary>
    public static void Initialize()
    {
        lock (SyncRoot)
        {
            if (_initialized) return;

            try
            {
                FPDF_InitLibrary();
            }
            catch (Exception ex) when (IsNativeLoadFailure(ex))
            {
                throw new InvalidOperationException(LoadFailureMessage, Unwrap(ex));
            }

            _initialized = true;
        }
    }

    /// <summary>
    /// Libera pdfium si fue inicializado. No-op si Initialize() nunca se ejecutó.
    /// Nunca propaga excepciones (limpieza best-effort durante el cierre).
    /// </summary>
    public static void Shutdown()
    {
        lock (SyncRoot)
        {
            if (!_initialized) return;

            try
            {
                FPDF_DestroyLibrary();
            }
            catch
            {
                // best-effort: no interrumpir el cierre por un error de liberación.
            }
            finally
            {
                _initialized = false;
            }
        }
    }

    private static bool IsNativeLoadFailure(Exception ex)
    {
        var real = Unwrap(ex);
        return real is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException;
    }

    private static Exception Unwrap(Exception ex)
    {
        // TypeInitializationException envuelve la causa real en InnerException.
        while (ex is TypeInitializationException tie && tie.InnerException != null)
            ex = tie.InnerException;
        return ex;
    }

    // Los P/Invoke de ciclo de vida son privados: solo Initialize()/Shutdown() los gestionan.
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FPDF_InitLibrary();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FPDF_DestroyLibrary();

    // D-1: Marshaling UTF-8 para soportar rutas con caracteres no-ASCII.
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "FPDF_LoadDocument")]
    public static extern IntPtr FPDF_LoadDocument(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string filePath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? password);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_CloseDocument(IntPtr document);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int FPDF_GetPageCount(IntPtr document);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern uint FPDF_GetDocPermissions(IntPtr document);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr FPDF_LoadPage(IntPtr document, int page_index);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_ClosePage(IntPtr page);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern float FPDF_GetPageWidthF(IntPtr page);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern float FPDF_GetPageHeightF(IntPtr page);

    // D-3: Nombre correcto es FPDFBitmap_CreateEx
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "FPDFBitmap_CreateEx")]
    public static extern IntPtr FPDFBitmap_CreateEx(int width, int height, int format, IntPtr scanline, int stride);

    // D-4: Nombre correcto es FPDFBitmap_Destroy
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "FPDFBitmap_Destroy")]
    public static extern void FPDFBitmap_Destroy(IntPtr bitmap);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void FPDF_RenderPageBitmap(IntPtr bitmap, IntPtr page, int start_x, int start_y, int size_x, int size_y, int rotate, int flags);

    // D-5: Nombre correcto es FPDFBitmap_GetBuffer
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "FPDFBitmap_GetBuffer")]
    public static extern IntPtr FPDFBitmap_GetBuffer(IntPtr bitmap);

    // FPDFBitmap_FillRect: llena una región del bitmap con un color sólido (0xAARRGGBB).
    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "FPDFBitmap_FillRect")]
    public static extern void FPDFBitmap_FillRect(IntPtr bitmap, int left, int top, int width, int height, uint color);
}

/// <summary>Formatos de píxel aceptados por FPDFBitmap_CreateEx.</summary>
public static class FPDFBitmapFormat
{
    public const int Unknown = 0;
    public const int Gray = 1;
    public const int BGR = 2;
    public const int BGRx = 3; // 32 bpp, sin canal alfa (pdfium compone sobre el fondo)
    public const int BGRA = 4; // 32 bpp, con canal alfa
}
