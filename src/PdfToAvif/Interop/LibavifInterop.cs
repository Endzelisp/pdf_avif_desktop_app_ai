using System.Runtime.InteropServices;

namespace PdfToAvif.Interop;

public static class LibavifInterop
{
    private const string DllName = "libavif.dll";

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr avifImageCreate(uint width, uint height, uint depth, uint yuvFormat);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void avifImageDestroy(IntPtr image);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int avifImageRGBToYUV(IntPtr image, IntPtr rgb);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern IntPtr avifEncoderCreate();

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void avifEncoderDestroy(IntPtr encoder);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern int avifEncoderWrite(IntPtr encoder, IntPtr image, out AvifRWData output);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    public static extern void avifRWDataFree(ref AvifRWData raw);
}

/// <summary>
/// Prefijo de la estructura avifEncoder de libavif 1.x (campos hasta autoTiling).
/// Solo se usa para que el marshaller calcule los offsets de los campos que se
/// modifican desde C#; evita números mágicos escritos a mano. El orden de los
/// campos debe coincidir exactamente con avif/avif.h.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct AvifEncoderLayout
{
    public int CodecChoice;        // avifCodecChoice (enum, 4 bytes)
    public int MaxThreads;         // int
    public int Speed;              // int
    public int KeyframeInterval;   // int
    public ulong Timescale;        // uint64_t
    public int RepetitionCount;    // int
    public uint ExtraLayerCount;   // uint32_t
    public int Quality;            // int
    public int QualityAlpha;       // int
    public int MinQuantizer;       // int
    public int MaxQuantizer;       // int
    public int MinQuantizerAlpha;  // int
    public int MaxQuantizerAlpha;  // int
    public int TileRowsLog2;       // int
    public int TileColsLog2;       // int
    public int AutoTiling;         // avifBool (int)
}

/// <summary>Offsets (en bytes) de los campos de avifEncoder que modifica el codificador.</summary>
public static class AvifEncoderOffsets
{
    public static readonly int Quality      = (int)Marshal.OffsetOf<AvifEncoderLayout>(nameof(AvifEncoderLayout.Quality));
    public static readonly int QualityAlpha = (int)Marshal.OffsetOf<AvifEncoderLayout>(nameof(AvifEncoderLayout.QualityAlpha));
    public static readonly int Speed        = (int)Marshal.OffsetOf<AvifEncoderLayout>(nameof(AvifEncoderLayout.Speed));
    public static readonly int MaxThreads   = (int)Marshal.OffsetOf<AvifEncoderLayout>(nameof(AvifEncoderLayout.MaxThreads));
}
