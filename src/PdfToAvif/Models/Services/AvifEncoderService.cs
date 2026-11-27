using System.Runtime.InteropServices;
using PdfToAvif.Interop;
using PdfToAvif.Models.DTOs;
using PdfToAvif.Models.Enums;

namespace PdfToAvif.Models.Services;

public class AvifEncoderService : IAvifEncoderService
{
    public byte[]? Encode(RenderedPage page, AvifQuality quality)
    {
        IntPtr imagePtr = IntPtr.Zero;
        IntPtr encoderPtr = IntPtr.Zero;
        IntPtr rgbPixelsPtr = IntPtr.Zero;
        IntPtr rgbStructPtr = IntPtr.Zero;
        AvifRWData outputData = default;

        try
        {
            // YUV444 para alta calidad (4:4:4), YUV420 para media (4:2:0).
            uint yuvFormat = quality == AvifQuality.High ? AvifPixelFormat.YUV444 : AvifPixelFormat.YUV420;
            imagePtr = LibavifInterop.avifImageCreate((uint)page.Width, (uint)page.Height, 8, yuvFormat);
            if (imagePtr == IntPtr.Zero) return null;

            // Pdfium entrega BGRx (32 bpp sin alfa). Se declara BGRA con ignoreAlpha=1,
            // de modo que libavif lee BGR y descarta el cuarto byte (sin canal alfa).
            AvifRGBImage rgb = new AvifRGBImage
            {
                width = (uint)page.Width,
                height = (uint)page.Height,
                depth = 8,
                format = AvifRGBFormat.BGRA,
                chromaUpsampling = AvifChromaUpsampling.AUTOMATIC,
                chromaDownsampling = AvifChromaDownsampling.AUTOMATIC,
                avoidLibYUV = 0,
                ignoreAlpha = 1,
                alphaPremultiplied = 0,
                isFloat = 0,
                maxThreads = 1,
                pixels = IntPtr.Zero,
                rowBytes = (uint)(page.Width * 4)
            };

            int pixelBufferSize = page.Width * page.Height * 4;
            rgbPixelsPtr = Marshal.AllocHGlobal(pixelBufferSize);
            Marshal.Copy(page.Pixels, 0, rgbPixelsPtr, pixelBufferSize);
            rgb.pixels = rgbPixelsPtr;

            rgbStructPtr = Marshal.AllocHGlobal(Marshal.SizeOf<AvifRGBImage>());
            Marshal.StructureToPtr(rgb, rgbStructPtr, false);

            int convertResult = LibavifInterop.avifImageRGBToYUV(imagePtr, rgbStructPtr);
            if (convertResult != 0) return null; // Fallo en la conversión de color

            encoderPtr = LibavifInterop.avifEncoderCreate();
            if (encoderPtr == IntPtr.Zero) return null;

            // quality [0, 100]: 100 = lossless, 0 = peor. High -> 75, Medium -> 50.
            int avifQuality = quality == AvifQuality.High ? 75 : 50;

            // speed [0, 10]: 0 = mejor calidad/más lento, 10 = peor/más rápido.
            // High debe ser más lento que Medium (antes estaba invertido).
            int speed = quality == AvifQuality.High ? 6 : 8;

            Marshal.WriteInt32(encoderPtr, AvifEncoderOffsets.Quality, avifQuality);
            Marshal.WriteInt32(encoderPtr, AvifEncoderOffsets.QualityAlpha, avifQuality);
            Marshal.WriteInt32(encoderPtr, AvifEncoderOffsets.Speed, speed);
            Marshal.WriteInt32(encoderPtr, AvifEncoderOffsets.MaxThreads, 0); // 0 = default del codec

            int writeResult = LibavifInterop.avifEncoderWrite(encoderPtr, imagePtr, out outputData);
            if (writeResult != 0 || outputData.data == IntPtr.Zero) return null;

            byte[] encodedBytes = new byte[(int)outputData.size];
            Marshal.Copy(outputData.data, encodedBytes, 0, (int)outputData.size);
            return encodedBytes;
        }
        finally
        {
            if (outputData.data != IntPtr.Zero) LibavifInterop.avifRWDataFree(ref outputData);
            if (encoderPtr != IntPtr.Zero) LibavifInterop.avifEncoderDestroy(encoderPtr);
            if (imagePtr != IntPtr.Zero) LibavifInterop.avifImageDestroy(imagePtr);
            if (rgbStructPtr != IntPtr.Zero) Marshal.FreeHGlobal(rgbStructPtr);
            if (rgbPixelsPtr != IntPtr.Zero) Marshal.FreeHGlobal(rgbPixelsPtr);
        }
    }
}
