using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PdfToAvif.Models.DTOs;
using PdfToAvif.Models.Enums;
using PdfToAvif.Models.Services;
using Xunit;

namespace PdfToAvif.Tests;

public sealed class ConversionOrchestratorTests : IDisposable
{
    private string _outputFolder = string.Empty;

    public void Dispose()
    {
        if (!string.IsNullOrEmpty(_outputFolder) && Directory.Exists(_outputFolder))
            Directory.Delete(_outputFolder, true);
    }

    private string CreateOutputFolder()
    {
        // Prefix must NOT start with "PdfToAvif_": test case 12 compares folders
        // with that exact prefix in the temp directory.
        string folder = Path.Combine(Path.GetTempPath(), "PdfToAvifTests_out_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        _outputFolder = folder;
        return folder;
    }

    [Fact]
    public async Task Pages1_2_3_Success_ProducesZipNamedAfterPdfWithSequentialEntriesAndThreeProgressReports()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();

        var (result, progress) = await RunAsync(pdf, encoder, output, new[] { 1, 2, 3 });

        Assert.True(result.Success);
        string[] files = Directory.GetFiles(output);
        Assert.Single(files);
        Assert.Equal("sample.zip", Path.GetFileName(files[0]));
        Assert.Equal(new[] { "pag_001.avif", "pag_002.avif", "pag_003.avif" }, GetZipEntryNames(files[0]));
        Assert.Equal(new[] { 1, 2, 3 }, progress.Reports.Select(r => r.CurrentPage).ToArray());
        Assert.All(progress.Reports, r => Assert.Equal(3, r.TotalPages));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task SinglePage_Success_WritesLooseAvifFileWithoutZip()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1 });

        Assert.True(result.Success);
        string[] files = Directory.GetFiles(output);
        Assert.Single(files);
        Assert.Equal("pag_001.avif", Path.GetFileName(files[0]));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task NonConsecutivePages_AreRenderedAsAsked_ButZippedSequentially()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 2, 5 });

        Assert.True(result.Success);
        Assert.Equal(new[] { 2, 5 }, pdf.RenderedPages.ToArray());
        string zipPath = Path.Combine(output, "sample.zip");
        Assert.True(File.Exists(zipPath));
        Assert.Equal(new[] { "pag_001.avif", "pag_002.avif" }, GetZipEntryNames(zipPath));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task CustomPrefix_MultiPage_ZipEntriesUsePrefix()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1, 2 }, prefix: "doc");

        Assert.True(result.Success);
        Assert.Equal(new[] { "doc_001.avif", "doc_002.avif" }, GetZipEntryNames(Path.Combine(output, "sample.zip")));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task CustomPrefix_SinglePage_WritesLooseAvifFileWithPrefix()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1 }, prefix: "doc");

        Assert.True(result.Success);
        string[] files = Directory.GetFiles(output);
        Assert.Single(files);
        Assert.Equal("doc_001.avif", Path.GetFileName(files[0]));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task OpenDocumentFails_ReturnsFalseAndWritesNothing()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService { OpenSucceeds = false };
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1, 2, 3 });

        Assert.False(result.Success);
        Assert.Empty(Directory.GetFileSystemEntries(output));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task RenderReturnsNull_FailsWithPageNumberAndEmptyOutput()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        pdf.PagesReturningNull.Add(2);
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1, 2, 3 });

        Assert.False(result.Success);
        Assert.Contains("2", result.Message);
        Assert.Empty(Directory.GetFileSystemEntries(output));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task EncoderReturnsNull_FailsWithPageNumberAndEmptyOutput()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();
        encoder.CallsReturningNull.Add(2);

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1, 2, 3 });

        Assert.False(result.Success);
        Assert.Contains("2", result.Message);
        Assert.Empty(Directory.GetFileSystemEntries(output));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task EmptyPagesList_FailsWithEmptyOutput()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();

        var (result, _) = await RunAsync(pdf, encoder, output, Array.Empty<int>());

        Assert.False(result.Success);
        Assert.Empty(Directory.GetFileSystemEntries(output));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task TokenAlreadyCancelled_FailsWithCanceladaAndEmptyOutput()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        var encoder = new FakeAvifEncoderService();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1, 2, 3 }, token: cts.Token);

        Assert.False(result.Success);
        Assert.Contains("cancelada", result.Message);
        Assert.Empty(Directory.GetFileSystemEntries(output));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task CancellationDuringFirstPage_FailsWithCanceladaAndEmptyOutput()
    {
        string output = CreateOutputFolder();
        var pdf = new FakePdfiumService();
        using var cts = new CancellationTokenSource();
        var encoder = new FakeAvifEncoderService { CancellationTokenSourceToCancel = cts };

        var (result, _) = await RunAsync(pdf, encoder, output, new[] { 1, 2, 3 }, token: cts.Token);

        Assert.False(result.Success);
        Assert.Contains("cancelada", result.Message);
        Assert.Empty(Directory.GetFileSystemEntries(output));
        Assert.Equal(1, pdf.DisposeCount);
    }

    [Fact]
    public async Task PdfiumService_IsDisposedExactlyOnce_AcrossAllScenarios()
    {
        string output = CreateOutputFolder();

        async Task<FakePdfiumService> RunAndReturnPdf(
            FakePdfiumService pdf,
            FakeAvifEncoderService encoder,
            IReadOnlyList<int> pages,
            CancellationToken token = default)
        {
            await RunAsync(pdf, encoder, output, pages, token: token);
            return pdf;
        }

        var allPdfServices = new List<FakePdfiumService>
        {
            await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), new[] { 1, 2, 3 }),
            await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), new[] { 1 }),
            await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), new[] { 2, 5 }),
            await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), new[] { 1, 2 }),
            await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), new[] { 1 }),
            await RunAndReturnPdf(new FakePdfiumService { OpenSucceeds = false }, new FakeAvifEncoderService(), new[] { 1, 2, 3 }),
        };

        var pdfNullRender = new FakePdfiumService();
        pdfNullRender.PagesReturningNull.Add(2);
        allPdfServices.Add(await RunAndReturnPdf(pdfNullRender, new FakeAvifEncoderService(), new[] { 1, 2, 3 }));

        var encoderNullOnSecond = new FakeAvifEncoderService();
        encoderNullOnSecond.CallsReturningNull.Add(2);
        allPdfServices.Add(await RunAndReturnPdf(new FakePdfiumService(), encoderNullOnSecond, new[] { 1, 2, 3 }));

        allPdfServices.Add(await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), Array.Empty<int>()));

        using (var ctsCancelled = new CancellationTokenSource())
        {
            ctsCancelled.Cancel();
            allPdfServices.Add(await RunAndReturnPdf(new FakePdfiumService(), new FakeAvifEncoderService(), new[] { 1, 2, 3 }, ctsCancelled.Token));
        }

        using (var ctsMidRun = new CancellationTokenSource())
        {
            allPdfServices.Add(await RunAndReturnPdf(
                new FakePdfiumService(),
                new FakeAvifEncoderService { CancellationTokenSourceToCancel = ctsMidRun },
                new[] { 1, 2, 3 },
                ctsMidRun.Token));
        }

        Assert.All(allPdfServices, pdf => Assert.Equal(1, pdf.DisposeCount));
    }

    [Fact]
    public async Task NoPdfToAvifFolder_IsLeftInTempAfterRun()
    {
        string output = CreateOutputFolder();
        string tempRoot = Path.GetTempPath();

        string[] before = Directory.GetDirectories(tempRoot, "PdfToAvif_*");

        await RunAsync(new FakePdfiumService(), new FakeAvifEncoderService(), output, new[] { 1, 2, 3 });
        await RunAsync(new FakePdfiumService { OpenSucceeds = false }, new FakeAvifEncoderService(), output, new[] { 1, 2, 3 });

        string[] after = Directory.GetDirectories(tempRoot, "PdfToAvif_*");

        Assert.Equal(before, after);
    }

    private async Task<(ConversionResult Result, FakeProgress Progress)> RunAsync(
        FakePdfiumService pdfium,
        FakeAvifEncoderService encoder,
        string outputFolder,
        IReadOnlyList<int> pages,
        string pdfFilePath = @"C:\fake\sample.pdf",
        string prefix = "pag",
        CancellationToken token = default)
    {
        var progress = new FakeProgress();
        var settings = new ConversionSettings
        {
            PdfFilePath = pdfFilePath,
            PagesToConvert = new List<int>(pages),
            OutputPath = outputFolder,
            Prefix = prefix,
            Quality = AvifQuality.High,
            Resolution = Resolution.Standard,
        };

        var orchestrator = new ConversionOrchestrator(pdfium, encoder, new FileNamingService(), new ZipService());
        ConversionResult result = await orchestrator.ExecuteAsync(settings, progress, token);
        return (result, progress);
    }

    private static string[] GetZipEntryNames(string zipPath)
    {
        using (ZipArchive zip = ZipFile.OpenRead(zipPath))
        {
            return zip.Entries.Select(e => e.FullName).OrderBy(n => n, StringComparer.Ordinal).ToArray();
        }
    }
}
