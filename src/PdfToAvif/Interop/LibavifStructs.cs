using System.Runtime.InteropServices;

namespace PdfToAvif.Interop;

[StructLayout(LayoutKind.Sequential)]
public struct AvifRWData
{
    public IntPtr data;
    public UIntPtr size; // size_t en C
}

[StructLayout(LayoutKind.Sequential)]
public struct AvifRGBImage
{
    public uint width;                        // offset 0
    public uint height;                       // offset 4
    public uint depth;                        // offset 8
    public uint format;                       // offset 12 (avifRGBFormat)
    public uint chromaUpsampling;             // offset 16 (avifChromaUpsampling) — NUEVO
    public uint chromaDownsampling;           // offset 20 (avifChromaDownsampling) — NUEVO
    public uint avoidLibYUV;                  // offset 24 (avifBool) — NUEVO
    public uint ignoreAlpha;                  // offset 28 (avifBool) — NUEVO
    public uint alphaPremultiplied;           // offset 32 (avifBool)
    public uint isFloat;                      // offset 36 (avifBool) — NUEVO
    public int maxThreads;                    // offset 40 — NUEVO
    // [4 bytes de padding implícito]         // offset 44 (alineación de pixels a 8 bytes)
    public IntPtr pixels;                     // offset 48 (uint8_t *)
    public uint rowBytes;                     // offset 56
    // [4 bytes de padding implícito]         // offset 60 (tamaño total múltiplo de 8)
}

/* Constantes de avifPixelFormat */
public static class AvifPixelFormat
{
    public const uint NONE   = 0;
    public const uint YUV444 = 1;
    public const uint YUV422 = 2;
    public const uint YUV420 = 3;
    public const uint YUV400 = 4;
}

/* Constantes de avifRGBFormat */
public static class AvifRGBFormat
{
    public const uint RGB    = 0;
    public const uint RGBA   = 1;
    public const uint ARGB   = 2;
    public const uint BGR    = 3;
    public const uint BGRA   = 4;
    public const uint ABGR   = 5;
}

/* Constantes de avifChromaUpsampling — NUEVO */
public static class AvifChromaUpsampling
{
    public const uint AUTOMATIC = 0;
    public const uint FASTEST = 1;
    public const uint BEST_QUALITY = 2;
    public const uint NEAREST = 3;
    public const uint AVERAGE = 4;
}

/* Constantes de avifChromaDownsampling */
public static class AvifChromaDownsampling
{
    public const uint AUTOMATIC = 0;
    public const uint FASTEST = 1;
    public const uint BEST_QUALITY = 2;
    public const uint AVERAGE = 3;
    public const uint SHARP_YUV = 4;
}
