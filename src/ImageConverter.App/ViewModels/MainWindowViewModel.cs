using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageConverter.App.Services;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Presets;
using ImageConverter.Core.Validation;
using Microsoft.Extensions.Logging;

namespace ImageConverter.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IFileDialogService _fileDialogService;
    private readonly IFileImportService _fileImportService;
    private readonly IProcessingQueueManager _queueManager;
    private readonly IImageConversionService _imageConversionService;
    private readonly ILogger<MainWindowViewModel> _logger;
    private CancellationTokenSource? _scanCancellationTokenSource;

    public MainWindowViewModel(
        IFileDialogService fileDialogService,
        IFileImportService fileImportService,
        IProcessingQueueManager queueManager,
        IImageConversionService imageConversionService,
        ILogger<MainWindowViewModel> logger)
    {
        _fileDialogService = fileDialogService;
        _fileImportService = fileImportService;
        _queueManager = queueManager;
        _imageConversionService = imageConversionService;
        _logger = logger;

        Presets = new ObservableCollection<ConversionPreset>(DefaultPresets.All);
        OutputFormats = new ObservableCollection<ImageFormat>(
        [
            ImageFormat.Jpeg,
            ImageFormat.Png,
            ImageFormat.WebP,
            ImageFormat.Tiff,
            ImageFormat.Gif
        ]);
        OutputModes = new ObservableCollection<OutputMode>(
        [
            OutputMode.OneFormatForAll,
            OutputMode.FormatPerFile,
            OutputMode.PreserveOriginalFormat
        ]);
    }

    public ObservableCollection<FileItemViewModel> Files { get; } = [];

    public ObservableCollection<ConversionPreset> Presets { get; }

    public ObservableCollection<ImageFormat> OutputFormats { get; }

    public ObservableCollection<OutputMode> OutputModes { get; }

    [ObservableProperty]
    private OutputMode _selectedOutputMode;

    [ObservableProperty]
    private ImageFormat _selectedOutputFormat;

    [ObservableProperty]
    private ConversionPreset? _selectedPreset;

    [ObservableProperty]
    private bool _recursiveFolderScanning;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _overallStatus = "Ready";

    public int TotalCount => Files.Count;

    public int ReadyCount => Files.Count(file => file.Status == ConversionStatus.Ready);

    public int UnsupportedCount => Files.Count(file => !OutputFormatRules.IsSupportedSourceFormat(file.SourceFormat));

    public int SelectedCount => Files.Count(file => file.IsSelected);

    public double OverallProgress => TotalCount == 0 ? 0 : (double)ReadyCount / TotalCount * 100;

    public Task InitializeAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        SelectedOutputMode = settings.Conversion.DefaultOutputMode;
        SelectedOutputFormat = settings.Conversion.DefaultOutputFormat;
        RecursiveFolderScanning = settings.Conversion.RecursiveFolderScanning;
        SelectedPreset = DefaultPresets.GetByName(settings.Conversion.DefaultPreset);
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }

    [RelayCommand]
    private async Task AddFilesAsync()
    {
        var files = _fileDialogService.PickFiles();
        await ImportAsync(files, CancellationToken.None);
    }

    [RelayCommand]
    private async Task AddFolderAsync()
    {
        var folder = _fileDialogService.PickFolder();
        if (string.IsNullOrWhiteSpace(folder))
        {
            return;
        }

        CancelScanning();
        _scanCancellationTokenSource = new CancellationTokenSource();
        var token = _scanCancellationTokenSource.Token;

        var paths = new List<string>();
        try
        {
            IsBusy = true;
            OverallStatus = "Scanning folder...";

            await foreach (var path in _fileImportService.EnumerateFilesAsync(folder, RecursiveFolderScanning, token))
            {
                paths.Add(path);
            }

            await ImportAsync(paths, token);
        }
        catch (OperationCanceledException)
        {
            OverallStatus = "Folder scan cancelled.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemoveSelected))]
    private void RemoveSelected()
    {
        var selected = Files.Where(file => file.IsSelected).ToList();
        foreach (var item in selected)
        {
            Files.Remove(item);
            _queueManager.Remove(item.Job.Id);
        }

        RefreshSummary();
    }

    [RelayCommand(CanExecute = nameof(CanClearList))]
    private void ClearList()
    {
        Files.Clear();
        _queueManager.Clear();
        RefreshSummary();
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        OverallStatus = "Conversion is not implemented in Phase 1.";
        if (Files.FirstOrDefault() is { } file)
        {
            _ = await _imageConversionService.ConvertAsync(file.Job, CancellationToken.None);
        }
    }

    [RelayCommand]
    private void Pause() => OverallStatus = "Queue pause placeholder.";

    [RelayCommand]
    private void Cancel()
    {
        CancelScanning();
        OverallStatus = "Cancellation requested.";
    }

    [RelayCommand]
    private async Task HandleDropAsync(string[]? paths)
    {
        if (paths is null || paths.Length == 0)
        {
            return;
        }

        var filePaths = new List<string>();
        foreach (var path in paths)
        {
            if (Directory.Exists(path))
            {
                await foreach (var file in _fileImportService.EnumerateFilesAsync(path, RecursiveFolderScanning, CancellationToken.None))
                {
                    filePaths.Add(file);
                }
            }
            else if (File.Exists(path))
            {
                filePaths.Add(path);
            }
        }

        await ImportAsync(filePaths, CancellationToken.None);
    }

    private bool CanRemoveSelected() => Files.Any(file => file.IsSelected);

    private bool CanClearList() => Files.Count > 0;

    private async Task ImportAsync(IEnumerable<string> paths, CancellationToken cancellationToken)
    {
        var settings = new ConversionSettings
        {
            OutputMode = SelectedOutputMode,
            OutputFormat = SelectedOutputFormat,
            PresetName = SelectedPreset?.Name ?? "balanced"
        };

        try
        {
            IsBusy = true;
            OverallStatus = "Inspecting files...";

            var result = await _fileImportService.ImportFilesAsync(paths, settings, cancellationToken);
            var queueResult = _queueManager.AddOrUpdate(result.AddedJobs);

            foreach (var job in queueResult.AddedJobs)
            {
                Files.Add(new FileItemViewModel(job));
            }

            if (result.UnsupportedPaths.Count > 0)
            {
                OverallStatus = $"{queueResult.AddedJobs.Count} added, {result.UnsupportedPaths.Count} unsupported.";
            }
            else if (queueResult.DuplicatePaths.Count > 0)
            {
                OverallStatus = $"{queueResult.AddedJobs.Count} added, {queueResult.DuplicatePaths.Count} duplicates skipped.";
            }
            else
            {
                OverallStatus = $"{queueResult.AddedJobs.Count} file(s) added.";
            }
        }
        catch (OperationCanceledException)
        {
            OverallStatus = "Import cancelled.";
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to import files.");
            OverallStatus = "Import failed.";
        }
        finally
        {
            IsBusy = false;
            RefreshSummary();
        }
    }

    private void RefreshSummary()
    {
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(ReadyCount));
        OnPropertyChanged(nameof(UnsupportedCount));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(OverallProgress));
        RemoveSelectedCommand.NotifyCanExecuteChanged();
        ClearListCommand.NotifyCanExecuteChanged();
    }

    private void CancelScanning()
    {
        if (_scanCancellationTokenSource is null)
        {
            return;
        }

        _scanCancellationTokenSource.Cancel();
        _scanCancellationTokenSource.Dispose();
        _scanCancellationTokenSource = null;
    }
}
