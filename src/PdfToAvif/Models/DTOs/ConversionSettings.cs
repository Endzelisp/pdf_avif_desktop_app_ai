using PdfToAvif.Models.Enums;

namespace PdfToAvif.Models.DTOs;

public class ConversionSettings
{
    public string PdfFilePath { get; set; } = string.Empty;
    public List<int> PagesToConvert { get; set; } = new();
    public AvifQuality Quality { get; set; } = AvifQuality.High;
    public Resolution Resolution { get; set; } = Resolution.Standard;
    public string Prefix { get; set; } = "pag";
    public string OutputPath { get; set; } = string.Empty;
}
