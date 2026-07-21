using System.IO;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ImageConverter.App.Services;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Conversion;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Presets;
using ImageConverter.Core.Selection;
using ImageConverter.Core.Validation;
using Microsoft.Extensions.Logging;

namespace ImageConverter.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IFileDialogService _fileDialogService;
    private readonly IFileImportService _fileImportService;
    private readonly IProcessingQueueManager _queueManager;
    private readonly IImageConversionService _imageConversionService;
    private readonly IImageCodecCapabilityService _codecCapabilityService;
    private readonly IRawCapabilityService _rawCapabilityService;
    private readonly IPresetStore _presetStore;
    private readonly IConversionHistoryStore _historyStore;
    private readonly IComparisonPreviewService _comparisonPreviewService;
    private readonly ILogger<MainWindowViewModel> _logger;
    private CancellationTokenSource? _scanCancellationTokenSource;
    private CancellationTokenSource? _conversionCancellationTokenSource;
    private HistoryOptions _historyOptions = new();

    public MainWindowViewModel(
        IFileDialogService fileDialogService,
        IFileImportService fileImportService,
        IProcessingQueueManager queueManager,
        IImageConversionService imageConversionService,
        IImageCodecCapabilityService codecCapabilityService,
        IRawCapabilityService rawCapabilityService,
        IPresetStore presetStore,
        IConversionHistoryStore historyStore,
        IComparisonPreviewService comparisonPreviewService,
        ILogger<MainWindowViewModel> logger)
    {
        _fileDialogService = fileDialogService;
        _fileImportService = fileImportService;
        _queueManager = queueManager;
        _imageConversionService = imageConversionService;
        _codecCapabilityService = codecCapabilityService;
        _rawCapabilityService = rawCapabilityService;
        _presetStore = presetStore;
        _historyStore = historyStore;
        _comparisonPreviewService = comparisonPreviewService;
        _logger = logger;

        Files.CollectionChanged += OnFilesCollectionChanged;

        Presets = new ObservableCollection<ConversionPreset>(DefaultPresets.All);
        OutputFormats = new ObservableCollection<ImageFormat>(
        [
            ImageFormat.Jpeg,
            ImageFormat.Png,
            ImageFormat.WebP,
            ImageFormat.Tiff,
            ImageFormat.Gif
        ]);
        var capabilities = _codecCapabilityService.GetCapabilities();
        if (capabilities.CanEncodeHeic)
        {
            OutputFormats.Add(ImageFormat.Heic);
        }

        CodecDiagnostics = CreateCodecDiagnostics(capabilities);
        RawDiagnostics = CreateRawDiagnostics(_rawCapabilityService.GetCapabilities());
        OutputModes = new ObservableCollection<OutputMode>(
        [
            OutputMode.OneFormatForAll,
            OutputMode.FormatPerFile,
            OutputMode.PreserveOriginalFormat
        ]);
        AnimationPolicies = new ObservableCollection<AnimationPolicy>(Enum.GetValues<AnimationPolicy>());
        FrameExportFormats = new ObservableCollection<ImageFormat>([ImageFormat.Png, ImageFormat.Jpeg, ImageFormat.WebP, ImageFormat.Tiff]);
        OptimizationModes = new(Enum.GetValues<OptimizationMode>());
        TargetSizePolicies = new(Enum.GetValues<TargetSizePolicy>());
        FileSizeUnits = new(Enum.GetValues<FileSizeUnit>());
    }

    public ObservableCollection<FileItemViewModel> Files { get; } = [];

    public ObservableCollection<ConversionPreset> Presets { get; }

    public ObservableCollection<ImageFormat> OutputFormats { get; }

    public ObservableCollection<OutputMode> OutputModes { get; }

    public ObservableCollection<AnimationPolicy> AnimationPolicies { get; }

    public ObservableCollection<ImageFormat> FrameExportFormats { get; }
    public ObservableCollection<OptimizationMode> OptimizationModes { get; }
    public ObservableCollection<TargetSizePolicy> TargetSizePolicies { get; }
    public ObservableCollection<FileSizeUnit> FileSizeUnits { get; }

    [ObservableProperty] private OptimizationMode _selectedOptimizationMode = OptimizationMode.FixedQuality;
    [ObservableProperty] private decimal _targetSizeValue = 500;
    [ObservableProperty] private FileSizeUnit _selectedFileSizeUnit = FileSizeUnit.KB;
    [ObservableProperty] private TargetSizePolicy _selectedTargetSizePolicy = TargetSizePolicy.BestEffort;
    [ObservableProperty] private int _minimumOptimizationQuality = 35;
    [ObservableProperty] private int _maximumOptimizationQuality = 95;
    [ObservableProperty] private int _maximumOptimizationAttempts = 10;
    [ObservableProperty] private bool _allowOptimizationDimensionReduction;
    [ObservableProperty] private int _minimumOptimizationLongEdge = 640;
    public bool IsTargetSizeMode => SelectedOptimizationMode == OptimizationMode.TargetFileSize;
    public bool TargetSizeSupported => TargetSizeValidator.Supports(SelectedOutputFormat, _codecCapabilityService.CanEncode(SelectedOutputFormat));
    public string TargetSizeSupportText => TargetSizeSupported ? "Target size is supported for this static output format." : "Target size is unavailable for this output format/encoder.";

    public ObservableCollection<RawProcessingMode> RawProcessingModes { get; } = new(Enum.GetValues<RawProcessingMode>());
    public ObservableCollection<RawWhiteBalanceMode> RawWhiteBalanceModes { get; } = new(Enum.GetValues<RawWhiteBalanceMode>());
    public ObservableCollection<RawDemosaicQuality> RawDemosaicQualities { get; } = new(Enum.GetValues<RawDemosaicQuality>());

    [ObservableProperty] private RawProcessingMode _selectedRawProcessingMode = RawProcessingMode.EmbeddedPreview;
    [ObservableProperty] private bool _allowRawPreviewFallback;
    [ObservableProperty] private RawWhiteBalanceMode _selectedRawWhiteBalanceMode = RawWhiteBalanceMode.Camera;
    [ObservableProperty] private double _rawExposureCompensationEv;
    [ObservableProperty] private bool _rawAutoBright = true;
    [ObservableProperty] private bool _rawHighlightRecovery = true;
    [ObservableProperty] private bool _rawNoiseReduction;
    [ObservableProperty] private RawDemosaicQuality _selectedRawDemosaicQuality = RawDemosaicQuality.Balanced;
    [ObservableProperty] private string _rawDiagnostics = string.Empty;
    [ObservableProperty] private RotationMode _selectedRotation;
    [ObservableProperty] private FlipMode _selectedFlip;
    [ObservableProperty] private bool _cropEnabled;
    [ObservableProperty] private double _cropX;
    [ObservableProperty] private double _cropY;
    [ObservableProperty] private double _cropWidth = 1;
    [ObservableProperty] private double _cropHeight = 1;
    [ObservableProperty] private bool _watermarkEnabled;
    [ObservableProperty] private WatermarkType _selectedWatermarkType;
    [ObservableProperty] private string _watermarkText = string.Empty;
    [ObservableProperty] private string? _watermarkImagePath;
    [ObservableProperty] private double _watermarkOpacity = .5;
    [ObservableProperty] private bool _batchRenameEnabled;
    [ObservableProperty] private string _batchRenameTemplate = "{name}_converted";
    public ObservableCollection<RotationMode> RotationModes { get; } = new(Enum.GetValues<RotationMode>());
    public ObservableCollection<FlipMode> FlipModes { get; } = new(Enum.GetValues<FlipMode>());
    public ObservableCollection<WatermarkType> WatermarkTypes { get; } = new(Enum.GetValues<WatermarkType>());
    public bool HasRawFiles => Files.Any(file => OutputFormatRules.IsRaw(file.SourceFormat));

    public bool HasSvgFiles => Files.Any(file => file.SourceFormat == ImageFormat.Svg);

    public bool HasAnimatedFiles => Files.Any(file => file.Job.IsAnimated || file.SourceFormat is ImageFormat.Gif or ImageFormat.WebP);

    [ObservableProperty] private AnimationPolicy _selectedAnimationPolicy = AnimationPolicy.KeepAnimation;

    [ObservableProperty] private ImageFormat _selectedFrameExportFormat = ImageFormat.WebP;

    [ObservableProperty] private bool _allowAnimationLoss;

    [ObservableProperty]
    private OutputMode _selectedOutputMode;

    [ObservableProperty]
    private ImageFormat _selectedOutputFormat;

    [ObservableProperty]
    private ConversionPreset? _selectedPreset;

    [ObservableProperty]
    private bool _recursiveFolderScanning;

    [ObservableProperty]
    private bool _replaceOriginals;

    [ObservableProperty]
    private bool _replaceOnlyIfSmaller = true;

    [ObservableProperty]
    private double _minimumReductionPercentage;

    [ObservableProperty]
    private bool _createBackup = true;

    [ObservableProperty]
    private string _backupFolderName = "Backup";

    [ObservableProperty]
    private bool _preserveTimestamps = true;

    [ObservableProperty]
    private bool _allowTransparencyLoss;

    [ObservableProperty]
    private int? _svgRasterWidth;

    [ObservableProperty]
    private int? _svgRasterHeight;

    [ObservableProperty]
    private double _svgScale = 1.0;

    [ObservableProperty]
    private double _svgDpi = 96.0;

    [ObservableProperty]
    private bool _svgPreserveTransparency = true;

    [ObservableProperty]
    private string _svgBackgroundColor = "#FFFFFF";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isConverting;

    [ObservableProperty]
    private string _overallStatus = "Ready";

    [ObservableProperty]
    private string _codecDiagnostics = string.Empty;

    public BatchStatistics Statistics => BatchStatistics.FromJobs(Files.Select(file => file.Job));

    public int TotalCount => Statistics.Total;

    public int ReadyCount => Statistics.Ready;

    public int UnsupportedCount => Statistics.Unsupported;

    public int SelectedCount => Files.Count(file => file.IsSelected);

    public bool? IsAllSelected
    {
        get
        {
            if (Files.Count == 0 || Files.All(file => !file.IsSelected))
            {
                return false;
            }

            return Files.All(file => file.IsSelected) ? true : null;
        }
        set
        {
            if (value is null)
            {
                return;
            }

            SelectionOperations.SetAll(Files, static (file, selected) => file.IsSelected = selected, value.Value);
        }
    }

    public int CompletedCount => Statistics.Completed;

    public int CompletedWithWarningsCount => Statistics.CompletedWithWarnings;

    public int FailedCount => Statistics.Failed;

    public int CancelledCount => Statistics.Cancelled;

    public int SkippedCount => Statistics.Skipped;

    public double OverallProgress => Statistics.ProgressPercentage;

    public string SuccessfulOutputSizeText => $"Successful output size: {FormatBytes(Statistics.TotalBytesAfter)}";

    public string OverallProgressColor => Statistics.VisualState switch
    {
        BatchVisualState.Failed => "#D92D20",
        BatchVisualState.PartiallyFailed => "#F5B700",
        _ => "#16A34A"
    };

    public async Task InitializeAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        SelectedOutputMode = settings.Conversion.DefaultOutputMode;
        SelectedOutputFormat = OutputFormatRules.ResolveUnsupportedOutputFormat(
            settings.Conversion.DefaultOutputFormat,
            _codecCapabilityService.CanEncode(ImageFormat.Heic));
        RecursiveFolderScanning = settings.Conversion.RecursiveFolderScanning;
        SelectedPreset = DefaultPresets.GetByName(settings.Conversion.DefaultPreset);
        ReplaceOriginals = settings.Safety.ReplaceOriginals;
        ReplaceOnlyIfSmaller = settings.Safety.ReplaceOnlyIfSmaller;
        MinimumReductionPercentage = settings.Safety.MinimumReductionPercentage;
        CreateBackup = settings.Safety.CreateBackup;
        BackupFolderName = settings.Safety.BackupFolderName;
        PreserveTimestamps = settings.Safety.PreserveTimestamps;
        AllowTransparencyLoss = settings.Safety.AllowTransparencyLoss;
        AllowAnimationLoss = settings.Safety.AllowAnimationLoss;
        SelectedAnimationPolicy = settings.Animation.DefaultPolicy;
        SelectedFrameExportFormat = settings.Animation.DefaultFrameExportFormat;
        SvgRasterWidth = settings.Svg.DefaultWidth;
        SvgRasterHeight = settings.Svg.DefaultHeight;
        SvgScale = double.IsFinite(settings.Svg.DefaultScale) && settings.Svg.DefaultScale > 0 ? settings.Svg.DefaultScale : 1.0;
        SvgDpi = double.IsFinite(settings.Svg.DefaultDpi) && settings.Svg.DefaultDpi > 0 ? settings.Svg.DefaultDpi : 96.0;
        SvgPreserveTransparency = settings.Svg.PreserveTransparency;
        SvgBackgroundColor = string.IsNullOrWhiteSpace(settings.Svg.BackgroundColor) ? "#FFFFFF" : settings.Svg.BackgroundColor;
        SelectedRawProcessingMode = settings.Raw.DefaultMode;
        AllowRawPreviewFallback = settings.Raw.AllowPreviewFallback;
        SelectedRawWhiteBalanceMode = settings.Raw.WhiteBalanceMode;
        RawExposureCompensationEv = settings.Raw.ExposureCompensationEv;
        RawAutoBright = settings.Raw.AutoBright;
        RawHighlightRecovery = settings.Raw.HighlightRecovery;
        RawNoiseReduction = settings.Raw.NoiseReduction;
        SelectedRawDemosaicQuality = settings.Raw.DemosaicQuality;
        SelectedOptimizationMode = settings.Optimization.Mode;
        TargetSizeValue = settings.Optimization.TargetValue;
        SelectedFileSizeUnit = settings.Optimization.Unit;
        SelectedTargetSizePolicy = settings.Optimization.Policy;
        MinimumOptimizationQuality = settings.Optimization.MinimumQuality;
        MaximumOptimizationQuality = settings.Optimization.MaximumQuality;
        MaximumOptimizationAttempts = settings.Optimization.MaximumAttempts;
        AllowOptimizationDimensionReduction = settings.Optimization.AllowDimensionReduction;
        MinimumOptimizationLongEdge = settings.Optimization.MinimumLongEdgePixels;
        _historyOptions = settings.History.Sanitize();
        var userPresets = await _presetStore.LoadAsync(cancellationToken);
        foreach (var preset in userPresets.Where(x => !PresetValidator.HasDuplicateName(Presets, x.Name))) Presets.Add(preset);
        try { await _historyStore.InitializeAsync(cancellationToken); } catch (Exception exception) { _logger.LogWarning(exception, "History database is unavailable; conversions will continue."); }
        cancellationToken.ThrowIfCancellationRequested();
    }

    [RelayCommand] private async Task DuplicatePresetAsync()
    {
        var source=SelectedPreset??DefaultPresets.GetByName("balanced");var name=source.DisplayName+" Copy";for(var i=2;PresetValidator.HasDuplicateName(Presets,name);i++)name=source.DisplayName+$" Copy {i}";
        var settings=CreateCurrentConversionSettings();var preset=new ConversionPreset{Id=Guid.NewGuid(),Name=name,DisplayName=name,Description=source.Description,IsBuiltIn=false,SchemaVersion=1,Quality=settings.Quality,Resize=settings.Resize,MetadataPolicy=settings.MetadataPolicy,Settings=settings};Presets.Add(preset);SelectedPreset=preset;await SaveUserPresetsAsync();
    }
    [RelayCommand] private async Task DeletePresetAsync(){if(SelectedPreset is null||SelectedPreset.IsBuiltIn)return;var old=SelectedPreset;Presets.Remove(old);SelectedPreset=DefaultPresets.GetByName("balanced");await SaveUserPresetsAsync();}
    [RelayCommand] private async Task ExportPresetAsync(){if(SelectedPreset is null)return;var path=_fileDialogService.SaveJsonFile("ImageConverter-preset.json");if(path is null)return;await _presetStore.ExportAsync(path,[SelectedPreset],CancellationToken.None);OverallStatus="Preset exported.";}
    [RelayCommand] private async Task ImportPresetAsync(){var path=_fileDialogService.PickJsonFile();if(path is null)return;try{var merged=await _presetStore.ImportAsync(path,PresetConflictResolution.ImportAsCopy,Presets,CancellationToken.None);Presets.Clear();foreach(var p in merged)Presets.Add(p);await SaveUserPresetsAsync();OverallStatus="Preset imported as a safe copy.";}catch(Exception ex){_logger.LogWarning(ex,"Preset import rejected.");OverallStatus="Preset import rejected: invalid or unsupported file.";}}
    [RelayCommand] private async Task ClearHistoryAsync(){await _historyStore.ClearAsync(CancellationToken.None);OverallStatus="Conversion history cleared.";}
    [RelayCommand] private async Task ExportHistoryAsync(){var path=_fileDialogService.SaveCsvFile("ImageConverter-history.csv");if(path is null)return;await _historyStore.ExportCsvAsync(path,new(),CancellationToken.None);OverallStatus="Conversion history exported.";}
    [RelayCommand] private async Task CompareAsync(FileItemViewModel? file){if(file is null||!ComparisonState.CanCompare(file.Job))return;try{using var preview=await _comparisonPreviewService.CreateAsync(new(){SourcePath=file.FullPath,OutputPath=file.OutputPath!,RawEmbeddedPreview=file.Job.IsRaw,StaticAnimationFrame=file.Job.IsAnimated},CancellationToken.None);OverallStatus=$"Comparison ready: source {preview.SourceDimensions.Width}x{preview.SourceDimensions.Height}, output {preview.OutputDimensions.Width}x{preview.OutputDimensions.Height}.";}catch(Exception ex){_logger.LogWarning(ex,"Comparison preview failure.");OverallStatus="Comparison preview could not be loaded.";}}
    private Task SaveUserPresetsAsync()=>_presetStore.SaveAsync(Presets.Where(x=>!x.IsBuiltIn).ToList(),CancellationToken.None);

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
        SelectionOperations.RemoveSelected(Files, static file => file.IsSelected, item => _queueManager.Remove(item.Job.Id));

        RefreshSummary();
    }

    [RelayCommand(CanExecute = nameof(CanClearList))]
    private void ClearList()
    {
        Files.Clear();
        _queueManager.Clear();
        RefreshSummary();
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private async Task StartAsync()
    {
        if (!CanStart())
        {
            return;
        }

        _conversionCancellationTokenSource?.Dispose();
        _conversionCancellationTokenSource = new CancellationTokenSource();
        var token = _conversionCancellationTokenSource.Token;

        try
        {
            IsConverting = true;
            IsBusy = true;
            OverallStatus = "Converting files...";
            RefreshCommands();

            ApplyCurrentSettingsToFiles();
            ResetExecutionDataForRunnableFiles();
            if (ReplaceOriginals && !ConfirmReplacementStart())
            {
                OverallStatus = "Replacement confirmation cancelled.";
                return;
            }

            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4),
                CancellationToken = token
            };

            var runnableFiles = Files
                .Where(file => OutputFormatRules.IsSupportedSourceFormat(file.SourceFormat))
                .ToList();

            await Parallel.ForEachAsync(runnableFiles, options, async (file, itemToken) =>
            {
                await ConvertFileAsync(file, itemToken);
            });

            RefreshSummary();
            OverallStatus = CreateDoneSummary();
        }
        catch (OperationCanceledException)
        {
            RunOnUiThread(() =>
            {
                foreach (var file in Files.Where(item =>
                             OutputFormatRules.IsSupportedSourceFormat(item.SourceFormat) &&
                             !BatchStatistics.IsTerminal(item.Job.Status)))
                {
                    file.Job.Status = ConversionStatus.Cancelled;
                    file.Job.WarningOrError = "Cancelled.";
                    file.RefreshResultProperties();
                }

                RefreshSummary();
                OverallStatus = CreateDoneSummary();
            });
        }
        finally
        {
            IsConverting = false;
            IsBusy = false;
            RefreshSummary();
            RefreshCommands();
        }
    }

    [RelayCommand]
    private void Pause() => OverallStatus = "Pause is not available in this phase.";

    [RelayCommand]
    private void Cancel()
    {
        CancelScanning();
        _conversionCancellationTokenSource?.Cancel();
        OverallStatus = "Cancellation requested.";
    }

    [RelayCommand]
    private void OpenOutputFolder(FileItemViewModel? file)
    {
        if (file is null)
        {
            return;
        }

        var folder = file.FrameExportDirectory ??
                     (file.OutputPath is null ? null : Path.GetDirectoryName(file.OutputPath));
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return;
        }

        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true
        });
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

    private bool CanStart() =>
        !IsConverting &&
        Files.Any(file => OutputFormatRules.IsSupportedSourceFormat(file.SourceFormat)) &&
        OutputFormatRules.IsSupportedOutputFormat(SelectedOutputFormat, _codecCapabilityService.CanEncode(ImageFormat.Heic));

    private async Task ImportAsync(IEnumerable<string> paths, CancellationToken cancellationToken)
    {
        var settings = new ConversionSettings
        {
            OutputMode = SelectedOutputMode,
            OutputFormat = OutputFormatRules.ResolveUnsupportedOutputFormat(SelectedOutputFormat, _codecCapabilityService.CanEncode(ImageFormat.Heic)),
            PresetName = SelectedPreset?.Name ?? "balanced",
            SvgRasterization = CreateSvgRasterizationSettings(),
            ReplacementPolicy = CreateReplacementPolicy()
            ,AnimationPolicy = SelectedAnimationPolicy
            ,FrameExportFormat = SelectedFrameExportFormat
            ,RawDevelopment = CreateRawDevelopmentSettings()
            ,OptimizationMode = SelectedOptimizationMode
            ,TargetFileSize = CreateTargetFileSizeSettings()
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
        OnPropertyChanged(nameof(Statistics));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(ReadyCount));
        OnPropertyChanged(nameof(UnsupportedCount));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(IsAllSelected));
        OnPropertyChanged(nameof(CompletedCount));
        OnPropertyChanged(nameof(CompletedWithWarningsCount));
        OnPropertyChanged(nameof(FailedCount));
        OnPropertyChanged(nameof(CancelledCount));
        OnPropertyChanged(nameof(SkippedCount));
        OnPropertyChanged(nameof(OverallProgress));
        OnPropertyChanged(nameof(OverallProgressColor));
        OnPropertyChanged(nameof(SuccessfulOutputSizeText));
        OnPropertyChanged(nameof(HasRawFiles));
        OnPropertyChanged(nameof(HasSvgFiles));
        OnPropertyChanged(nameof(HasAnimatedFiles));
        RefreshCommands();
    }

    private void OnFilesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.OldItems is not null)
        {
            foreach (FileItemViewModel item in args.OldItems)
            {
                item.PropertyChanged -= OnFilePropertyChanged;
            }
        }

        if (args.NewItems is not null)
        {
            foreach (FileItemViewModel item in args.NewItems)
            {
                item.PropertyChanged += OnFilePropertyChanged;
            }
        }

        RefreshSummary();
    }

    private void OnFilePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(FileItemViewModel.IsSelected))
        {
            OnPropertyChanged(nameof(SelectedCount));
            OnPropertyChanged(nameof(IsAllSelected));
            RefreshCommands();
        }
    }

    partial void OnSelectedOutputFormatChanged(ImageFormat value)
    {
        if (SelectedOutputMode == OutputMode.OneFormatForAll)
        {
            foreach (var file in Files)
            {
                file.AssignedOutputFormat = value;
            }
        }

        RefreshCommands();
        OnPropertyChanged(nameof(TargetSizeSupported));
        OnPropertyChanged(nameof(TargetSizeSupportText));
    }

    partial void OnSelectedOptimizationModeChanged(OptimizationMode value) => OnPropertyChanged(nameof(IsTargetSizeMode));

    partial void OnSelectedOutputModeChanged(OutputMode value)
    {
        ApplyCurrentSettingsToFiles();
        RefreshCommands();
    }

    private async Task ConvertFileAsync(FileItemViewModel file, CancellationToken cancellationToken)
    {
        var started = System.Diagnostics.Stopwatch.StartNew();
        var progress = new ImmediateProgress<ConversionProgress>(update =>
        {
            RunOnUiThread(() =>
            {
                if (!ConversionStatusRules.ShouldApplyProgress(file.Job.Status, update.Status))
                {
                    return;
                }

                file.Job.Status = update.Status;
                file.RefreshResultProperties();
                RefreshSummary();
            });
        });

        try
        {
            RunOnUiThread(() =>
            {
                file.Job.Status = ConversionStatus.Queued;
                file.Job.WarningOrError = null;
                file.RefreshResultProperties();
            });

            var result = await _imageConversionService.ConvertAsync(file.Job, progress, cancellationToken);

            RunOnUiThread(() =>
            {
                if (result.ErrorCode == "cancelled")
                {
                    file.Job.Status = ConversionStatus.Cancelled;
                }
                else if (result.Success)
                {
                    file.Job.Status = result.Warnings.Count == 0 ? ConversionStatus.Completed : ConversionStatus.CompletedWithWarning;
                    file.Job.DestinationPath = result.OutputPath;
                    file.Job.OutputSizeBytes = result.OutputSizeBytes;
                    file.Job.ReductionPercentage = result.ReductionPercentage;
                    file.Job.OutputWidth = result.OutputWidth;
                    file.Job.OutputHeight = result.OutputHeight;
                    file.Job.BackupPath = result.BackupPath;
                    file.Job.ReplacementPerformed = result.ReplacementPerformed;
                    file.Job.ReplacementDecision = result.ReplacementDecision;
                    file.Job.AnimationPreserved = result.AnimationPreserved;
                    file.Job.AnimationDiscarded = result.AnimationDiscarded;
                    file.Job.ExportedFramePaths = result.ExportedFramePaths;
                    file.Job.FrameExportDirectory = result.FrameExportDirectory;
                    file.Job.Optimization = result.Optimization;
                    file.Job.WarningOrError = result.Warnings.Count == 0 ? null : string.Join("; ", result.Warnings);
                }
                else
                {
                    file.Job.Status = ConversionStatus.Failed;
                    file.Job.WarningOrError = result.ErrorMessage ?? result.ErrorCode ?? "Conversion failed.";
                }
            });
            await RecordHistoryAsync(file, result, started.ElapsedMilliseconds, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            RunOnUiThread(() =>
            {
                file.Job.Status = ConversionStatus.Cancelled;
                file.Job.WarningOrError = "Cancelled.";
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to convert {SourcePath}.", file.FullPath);
            RunOnUiThread(() =>
            {
                file.Job.Status = ConversionStatus.Failed;
                file.Job.WarningOrError = "Conversion failed.";
            });
        }
        finally
        {
            RunOnUiThread(() =>
            {
                file.RefreshResultProperties();
                RefreshSummary();
            });
        }
    }

    private void ApplyCurrentSettingsToFiles()
    {
        var preset = SelectedPreset ?? DefaultPresets.GetByName("balanced");
        foreach (var file in Files)
        {
            file.Job.Settings = CreateCurrentConversionSettings();

            file.Job.OutputFormat = OutputFormatRules.ResolveOutputFormat(
                SelectedOutputMode,
                SelectedOutputFormat,
                file.SourceFormat,
                _codecCapabilityService.CanEncode(ImageFormat.Heic));
            file.Job.AssignedPreset = preset.DisplayName;
            file.Job.AnimationPolicy = SelectedAnimationPolicy;
            file.RefreshResultProperties();
        }
        if(BatchRenameEnabled)
        {
            var settings=new BatchRenameSettings{Enabled=true,Template=BatchRenameTemplate};
            foreach(var group in Files.GroupBy(f=>Path.Combine(Path.GetDirectoryName(f.FullPath)!,"Converted"),StringComparer.OrdinalIgnoreCase))
            {
                var inputs=group.Select(f=>new RenameItem(f.Job.Id,f.FullPath,f.Job.OutputFormat,f.Width??1,f.Height??1,preset.DisplayName));
                var plan=new BatchRenamePlanner().Plan(inputs,settings,group.Key,DateTimeOffset.Now);
                if(!plan.Success){OverallStatus=plan.ErrorMessage??"Invalid rename template.";continue;}
                foreach(var item in plan.Items){var file=Files.First(f=>f.Job.Id==item.JobId);file.Job.DestinationPath=item.FullPath;}
            }
        }
    }

    private ConversionSettings CreateCurrentConversionSettings()
    {
        var preset=SelectedPreset??DefaultPresets.GetByName("balanced");
        return new ConversionSettings{OutputMode=SelectedOutputMode,OutputFormat=SelectedOutputFormat,PresetName=preset.Name,Quality=preset.Quality,MetadataPolicy=preset.MetadataPolicy,Resize=preset.Resize,SvgRasterization=CreateSvgRasterizationSettings(),ReplacementPolicy=CreateReplacementPolicy(),AnimationPolicy=SelectedAnimationPolicy,FrameExportFormat=SelectedFrameExportFormat,RawDevelopment=CreateRawDevelopmentSettings(),OptimizationMode=SelectedOptimizationMode,TargetFileSize=CreateTargetFileSizeSettings(),Transform=new TransformSettings{Rotation=SelectedRotation,Flip=SelectedFlip,CropMode=CropEnabled?CropMode.CustomRectangle:CropMode.None,Crop=new CropRectangle{X=CropX,Y=CropY,Width=CropWidth,Height=CropHeight}},Watermark=new WatermarkSettings{Enabled=WatermarkEnabled,Type=SelectedWatermarkType,Text=WatermarkText,ImagePath=WatermarkImagePath,Opacity=WatermarkOpacity},BatchRename=new BatchRenameSettings{Enabled=BatchRenameEnabled,Template=BatchRenameTemplate}};
    }

    private async Task RecordHistoryAsync(FileItemViewModel file, ConversionResult result, long durationMs, CancellationToken token)
    {
        try{await _historyStore.AddAsync(new ConversionHistoryEntry{JobId=file.Job.Id,SourceName=file.FileName,SourcePath=file.FullPath,SourceFormat=file.SourceFormat,OutputPath=result.OutputPath,OutputFormat=file.Job.OutputFormat,SourceSizeBytes=file.SourceSizeBytes,OutputSizeBytes=result.OutputSizeBytes,ReductionPercentage=result.ReductionPercentage,PresetName=file.Job.AssignedPreset,OptimizationMode=file.Job.Settings.OptimizationMode,FinalQuality=result.Optimization?.FinalQuality??file.Job.Settings.Quality,FinalWidth=result.OutputWidth,FinalHeight=result.OutputHeight,Status=result.Success?(result.Warnings.Count>0?ConversionStatus.CompletedWithWarning:ConversionStatus.Completed):result.ErrorCode=="cancelled"?ConversionStatus.Cancelled:ConversionStatus.Failed,Warnings=result.Warnings.Count==0?null:string.Join("; ",result.Warnings),FailureCode=result.ErrorCode,DurationMilliseconds=durationMs,ReplacementOccurred=result.ReplacementPerformed,BackupOccurred=result.BackupPath is not null},_historyOptions,token);}catch(Exception ex){_logger.LogWarning(ex,"History record failed; conversion result is retained.");}
    }

    private void ResetExecutionDataForRunnableFiles()
    {
        foreach (var file in Files)
        {
            if (!OutputFormatRules.IsSupportedSourceFormat(file.SourceFormat))
            {
                file.Job.Status = ConversionStatus.Unsupported;
                file.RefreshResultProperties();
                continue;
            }

            file.Job.Status = ConversionStatus.Ready;
            file.Job.DestinationPath = null;
            file.Job.OutputSizeBytes = null;
            file.Job.ReductionPercentage = null;
            file.Job.OutputWidth = null;
            file.Job.OutputHeight = null;
            file.Job.WarningOrError = null;
            file.Job.BackupPath = null;
            file.Job.ReplacementPerformed = false;
            file.Job.ReplacementDecision = ReplacementDecision.NotRequested;
            file.Job.Optimization = null;
            file.RefreshResultProperties();
        }

        RefreshSummary();
    }

    private string CreateDoneSummary()
    {
        var statistics = Statistics;
        var warningText = statistics.CompletedWithWarnings == 0
            ? string.Empty
            : $" ({statistics.CompletedWithWarnings} with warnings)";

        return $"Done. Completed {statistics.Completed}{warningText}, skipped {statistics.Skipped}, unsupported {statistics.Unsupported}, failed {statistics.Failed}, cancelled {statistics.Cancelled}. Successful output size: {FormatBytes(statistics.TotalBytesAfter)}.";
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        var value=(double)Math.Max(0,bytes);var unit=0;while(value>=1024&&unit<units.Length-1){value/=1024;unit++;}
        return $"{value:0.##} {units[unit]}";
    }

    private ReplacementPolicy CreateReplacementPolicy() => new()
    {
        ReplaceOriginal = ReplaceOriginals,
        ReplaceOnlyIfSmaller = ReplaceOnlyIfSmaller,
        MinimumReductionPercentage = MinimumReductionPercentage,
        CreateBackup = CreateBackup,
        BackupMode = BackupMode.SiblingFolder,
        BackupFolderName = string.IsNullOrWhiteSpace(BackupFolderName) ? "Backup" : BackupFolderName,
        PreserveTimestamps = PreserveTimestamps,
        AllowTransparencyLoss = AllowTransparencyLoss,
        AllowAnimationLoss = AllowAnimationLoss
    };

    [RelayCommand]
    private void ResetSvgRasterization()
    {
        SvgRasterWidth = null;
        SvgRasterHeight = null;
        SvgScale = 1.0;
        SvgDpi = 96.0;
        SvgPreserveTransparency = true;
        SvgBackgroundColor = "#FFFFFF";
    }

    private SvgRasterizationSettings CreateSvgRasterizationSettings() => new()
    {
        Width = SvgRasterWidth is > 0 ? SvgRasterWidth : null,
        Height = SvgRasterHeight is > 0 ? SvgRasterHeight : null,
        Scale = double.IsFinite(SvgScale) && SvgScale > 0 ? SvgScale : 1.0,
        Dpi = double.IsFinite(SvgDpi) && SvgDpi > 0 ? SvgDpi : 96.0,
        PreserveTransparency = SvgPreserveTransparency,
        BackgroundColor = string.IsNullOrWhiteSpace(SvgBackgroundColor) ? "#FFFFFF" : SvgBackgroundColor
    };

    private RawDevelopmentSettings CreateRawDevelopmentSettings() => new RawDevelopmentSettings
    {
        Mode = SelectedRawProcessingMode,
        AllowPreviewFallback = AllowRawPreviewFallback,
        WhiteBalanceMode = SelectedRawWhiteBalanceMode,
        ExposureCompensationEv = RawExposureCompensationEv,
        AutoBright = RawAutoBright,
        HighlightRecovery = RawHighlightRecovery,
        NoiseReduction = RawNoiseReduction,
        DemosaicQuality = SelectedRawDemosaicQuality,
        OutputColorSpace = "sRGB"
    }.Sanitize();

    private TargetFileSizeSettings CreateTargetFileSizeSettings()
    {
        ImageConverter.Core.Conversion.FileSizeUnits.TryToBytes(TargetSizeValue, SelectedFileSizeUnit, out var bytes);
        return new TargetFileSizeSettings { Enabled=SelectedOptimizationMode==OptimizationMode.TargetFileSize, TargetBytes=bytes, Policy=SelectedTargetSizePolicy, MinimumQuality=MinimumOptimizationQuality, MaximumQuality=MaximumOptimizationQuality, MaximumAttempts=MaximumOptimizationAttempts, AllowDimensionReduction=AllowOptimizationDimensionReduction, MinimumLongEdgePixels=MinimumOptimizationLongEdge }.Sanitize();
    }

    private bool ConfirmReplacementStart()
    {
        var message =
            "You are about to allow Image Converter to replace original files after successful conversion and verification.\n\n" +
            $"Files: {Files.Count(file => OutputFormatRules.IsSupportedSourceFormat(file.SourceFormat))}\n" +
            $"Backups: {(CreateBackup ? "Enabled" : "Disabled")}\n" +
            $"Replace only if smaller: {(ReplaceOnlyIfSmaller ? "Enabled" : "Disabled")}\n" +
            $"Minimum reduction: {MinimumReductionPercentage:0.##}%\n" +
            $"Allow transparency loss: {(AllowTransparencyLoss ? "Enabled" : "Disabled")}\n\n" +
            "This applies to every recognized source format, including SVG, NEF, and CR2.\n" +
            "Original files will remain unchanged when any safety check fails.";

        if (!CreateBackup)
        {
            message += "\n\nWarning: backups are disabled.";
        }

        return MessageBox.Show(message, "Confirm original replacement", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK;
    }

    private void RefreshCommands()
    {
        if (!IsOnUiThread())
        {
            RunOnUiThread(RefreshCommands);
            return;
        }

        RemoveSelectedCommand.NotifyCanExecuteChanged();
        ClearListCommand.NotifyCanExecuteChanged();
        StartCommand.NotifyCanExecuteChanged();
    }

    private static bool IsOnUiThread()
    {
        var dispatcher = Application.Current?.Dispatcher;
        return dispatcher is null || dispatcher.CheckAccess();
    }

    private static void RunOnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Invoke(action);
    }

    private static string CreateCodecDiagnostics(ImageCodecCapabilities capabilities) =>
        $"libvips: {capabilities.LibVipsVersion} | HEIC decode: {Availability(capabilities.CanDecodeHeic)} | HEIC encode: {Availability(capabilities.CanEncodeHeic)} | SVG rasterization: {Availability(capabilities.CanRasterizeSvg)}";

    private static string CreateRawDiagnostics(RawCapabilities capabilities)
    {
        var nef = capabilities.For(ImageFormat.Nef);
        var cr2 = capabilities.For(ImageFormat.Cr2);
        return $"RAW: {capabilities.BackendName} {capabilities.BackendVersion} | NEF inspect/preview/develop: {nef.Inspection}/{nef.PreviewExtraction}/{nef.FullDevelopment} | CR2 inspect/preview/develop: {cr2.Inspection}/{cr2.PreviewExtraction}/{cr2.FullDevelopment} | {capabilities.BackendPath ?? capabilities.FailureReason}";
    }

    private static string Availability(bool available) => available ? "Available" : "Unavailable";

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

    private sealed class ImmediateProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }
}
