using System;
using System.Collections.Generic;
using System.Threading;
using PdfToAvif.Models.DTOs;
using PdfToAvif.Models.Enums;
using PdfToAvif.Models.Services;

namespace PdfToAvif.Tests;

internal sealed class FakePdfiumService : IPdfiumService
{
    private static readonly byte[] TinyPixels = new byte[] { 0x00, 0x00, 0xFF, 0x00, 0x00, 0x00, 0xFF, 0x00 };

    public bool OpenSucceeds { get; set; } = true;

    public HashSet<int> PagesReturningNull { get; } = new HashSet<int>();

    public List<int> RenderedPages { get; } = new List<int>();

    public int DisposeCount { get; private set; }

    public bool OpenDocument(string filePath) => OpenSucceeds;

    public RenderedPage RenderPage(int pageIndex, int dpi)
    {
        RenderedPages.Add(pageIndex);

        if (PagesReturningNull.Contains(pageIndex))
            return null;

        return new RenderedPage
        {
            Pixels = TinyPixels,
            Width = 2,
            Height = 1,
        };
    }

    public void Dispose() => DisposeCount++;
}

internal sealed class FakeAvifEncoderService : IAvifEncoderService
{
    private static readonly byte[] FixedBytes = new byte[] { 1, 2, 3, 4, 5, 6 };

    public HashSet<int> CallsReturningNull { get; } = new HashSet<int>();

    public CancellationTokenSource CancellationTokenSourceToCancel { get; set; }

    public int CallCount { get; private set; }

    public byte[] Encode(RenderedPage page, AvifQuality quality)
    {
        CallCount++;

        if (CallsReturningNull.Contains(CallCount))
            return null;

        CancellationTokenSourceToCancel?.Cancel();

        return FixedBytes;
    }
}

internal sealed class FakeProgress : IProgress<ConversionProgress>
{
    public List<ConversionProgress> Reports { get; } = new List<ConversionProgress>();

    public void Report(ConversionProgress value) => Reports.Add(value);
}
