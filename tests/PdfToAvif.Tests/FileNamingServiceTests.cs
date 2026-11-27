using PdfToAvif.Models.Services;
using Xunit;

namespace PdfToAvif.Tests;

public class FileNamingServiceTests
{
    private readonly FileNamingService _service = new();

    [Fact]
    public void Generate_ZeroPadsIndexToThreeDigits()
        => Assert.Equal("pag_007.avif", _service.Generate("pag", 7));

    [Fact]
    public void Generate_KeepsLargeIndexesUnpadded()
        => Assert.Equal("pag_1234.avif", _service.Generate("pag", 1234));

    [Fact]
    public void Generate_UsesProvidedPrefix()
        => Assert.Equal("doc_001.avif", _service.Generate("doc", 1));
}
