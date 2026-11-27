using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using PdfToAvif.Helpers;
using PdfToAvif.Models.DTOs;
using PdfToAvif.Models.Enums;
using PdfToAvif.Models.Services;

namespace PdfToAvif.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly IPdfValidator _pdfValidator;
    private readonly IAvifEncoderService _avifEncoder;
    private readonly IZipService _zipService;
    private readonly IFileNamingService _fileNaming;
    private CancellationTokenSource? _cts;

    private string _pdfFilePath = string.Empty;
    private int _pageCount = 0;
    private bool _isAllPagesSelected = true;
    private string _pageRange = string.Empty;
    private AvifQuality _selectedQuality = AvifQuality.High;
    private Resolution _selectedResolution = Resolution.Standard;
    private string _prefix = "pag";
    private string _outputPath = string.Empty;
    private int _progressCurrent = 0;
    private int _progressTotal = 0;
    private bool _isConverting = false;
    private bool _shutdownAfterConversion = false;
    private string _statusMessage = "Listo.";

    public string PdfFilePath { get => _pdfFilePath; set => SetProperty(ref _pdfFilePath, value); }
    public int PageCount { get => _pageCount; set => SetProperty(ref _pageCount, value); }
    public bool IsAllPagesSelected { get => _isAllPagesSelected; set => SetProperty(ref _isAllPagesSelected, value); }
    public string PageRange { get => _pageRange; set => SetProperty(ref _pageRange, value); }
    public AvifQuality SelectedQuality { get => _selectedQuality; set => SetProperty(ref _selectedQuality, value); }
    public Resolution SelectedResolution { get => _selectedResolution; set => SetProperty(ref _selectedResolution, value); }
    public string Prefix { get => _prefix; set => SetProperty(ref _prefix, SanitizePrefix(value)); }
    public string OutputPath { get => _outputPath; set => SetProperty(ref _outputPath, value); }
    public int ProgressCurrent { get => _progressCurrent; set => SetProperty(ref _progressCurrent, value); }
    public int ProgressTotal { get => _progressTotal; set => SetProperty(ref _progressTotal, value); }
    public bool IsConverting { get => _isConverting; set => SetProperty(ref _isConverting, value); }
    public bool ShutdownAfterConversion { get => _shutdownAfterConversion; set => SetProperty(ref _shutdownAfterConversion, value); }
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    public ObservableCollection<AvifQuality> QualityOptions { get; } = new() { AvifQuality.Medium, AvifQuality.High };
    public ObservableCollection<Resolution> ResolutionOptions { get; } = new() { Resolution.Standard, Resolution.High };

    public RelayCommand LoadPdfCommand { get; }
    public RelayCommand BrowseOutputCommand { get; }
    public RelayCommand StartConversionCommand { get; }
    public RelayCommand CancelCommand { get; }

    public MainViewModel()
    {
        _pdfValidator = new PdfValidator();
        _avifEncoder = new AvifEncoderService();
        _zipService = new ZipService();
        _fileNaming = new FileNamingService();
        LoadPdfCommand = new RelayCommand(LoadPdf);
        BrowseOutputCommand = new RelayCommand(BrowseOutput);
        StartConversionCommand = new RelayCommand(StartConversion, CanStartConversion);
        CancelCommand = new RelayCommand(CancelConversion, _ => IsConverting);
    }

    private bool CanStartConversion(object? obj) =>
        !string.IsNullOrEmpty(PdfFilePath) && !string.IsNullOrEmpty(OutputPath) && !IsConverting;

    public void HandleDragDrop(string filePath)
    {
        if (!string.Equals(Path.GetExtension(filePath), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("El archivo debe ser un PDF.", "Formato inválido", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        LoadPdfInternal(filePath);
    }

    private void LoadPdf(object? obj)
    {
        var dialog = new OpenFileDialog { Filter = "Archivos PDF|*.pdf", ValidateNames = true };
        if (dialog.ShowDialog() == true) LoadPdfInternal(dialog.FileName);
    }

    private void LoadPdfInternal(string filePath)
    {
        try
        {
            var info = _pdfValidator.GetPdfInfo(filePath);
            if (!info.IsValid) { MessageBox.Show("El PDF está corrupto o no se puede leer.", "Error", MessageBoxButton.OK, MessageBoxImage.Error); return; }
            if (info.IsProtected) { MessageBox.Show("El PDF está protegido.", "Protegido", MessageBoxButton.OK, MessageBoxImage.Error); return; }
            PdfFilePath = filePath;
            PageCount = info.PageCount;
            StatusMessage = $@"PDF cargado. {info.PageCount} páginas encontradas.";
        }
        catch (Exception ex)
        {
            // Incluye el DllNotFoundException re-lanzado por PdfValidator como InvalidOperationException.
            MessageBox.Show(ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BrowseOutput(object? obj)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Seleccionar carpeta de salida",
            InitialDirectory = string.IsNullOrEmpty(OutputPath)
                ? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                : OutputPath
        };

        if (dialog.ShowDialog() == true)
        {
            OutputPath = dialog.FolderName;
        }
    }

    private async void StartConversion(object? obj)
    {
        if (IsConverting) return;

        if (string.IsNullOrEmpty(OutputPath))
        {
            MessageBox.Show("Seleccione una ubicación.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        List<int> pagesToConvert;
        try
        {
            pagesToConvert = IsAllPagesSelected
                ? Enumerable.Range(1, PageCount).ToList()
                : PageRangeParser.Parse(PageRange, PageCount);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error de rango", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (pagesToConvert.Count == 0)
        {
            MessageBox.Show("No hay páginas para convertir.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        IsConverting = true;
        ProgressTotal = pagesToConvert.Count;
        ProgressCurrent = 0;
        StatusMessage = "Convirtiendo...";

        var settings = new ConversionSettings
        {
            PdfFilePath = PdfFilePath,
            PagesToConvert = pagesToConvert,
            Quality = SelectedQuality,
            Resolution = SelectedResolution,
            Prefix = Prefix,
            OutputPath = OutputPath
        };

        try
        {
            _cts = new CancellationTokenSource();
            var orchestrator = new ConversionOrchestrator(new PdfiumService(), _avifEncoder, _fileNaming, _zipService);
            var progress = new Progress<ConversionProgress>(p =>
            {
                ProgressCurrent = p.CurrentPage;
                StatusMessage = $@"Procesando página {p.CurrentPage} de {p.TotalPages}";
            });

            var result = await Task.Run(() => orchestrator.ExecuteAsync(settings, progress, _cts.Token));

            IsConverting = false;
            StatusMessage = result.Message;

            if (result.Success)
            {
                MessageBox.Show(result.Message, "Éxito", MessageBoxButton.OK, MessageBoxImage.Information);
                if (ShutdownAfterConversion)
                {
                    try { Process.Start("shutdown", "/s /t 0"); }
                    catch (Exception ex) { MessageBox.Show($"No se pudo programar el apagado: {ex.Message}", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning); }
                }
                Reset(null);
            }
            else
            {
                MessageBox.Show(result.Message, "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            IsConverting = false;
            StatusMessage = "Error.";
            MessageBox.Show($"Error inesperado: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void CancelConversion(object? obj)
    {
        _cts?.Cancel();
        StatusMessage = "Cancelando...";
    }

    private void Reset(object? obj)
    {
        PdfFilePath = string.Empty;
        PageCount = 0;
        PageRange = string.Empty;
        IsAllPagesSelected = true;
        ShutdownAfterConversion = false;
        ProgressCurrent = 0;
        ProgressTotal = 0;
        StatusMessage = "Listo.";
    }

    private static string SanitizePrefix(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "pag";

        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Where(c => !invalid.Contains(c)).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "pag" : cleaned;
    }
}
