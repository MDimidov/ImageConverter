using System.Text.Json;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Conversion;
using ImageConverter.Core.Validation;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Extensions.Logging;

namespace ImageConverter.Infrastructure.Configuration;

public sealed class JsonSettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly ILogger<JsonSettingsService> _logger;
    private readonly string _settingsPath;

    public JsonSettingsService(ILogger<JsonSettingsService> logger)
        : this(logger, (string?)null)
    {
    }

    public JsonSettingsService(ILogger<JsonSettingsService> logger, IApplicationPaths paths)
        : this(logger, paths.SettingsPath)
    {
    }

    public JsonSettingsService(ILogger<JsonSettingsService> logger, string? settingsPath)
    {
        _logger = logger;
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _settingsPath = settingsPath ?? Path.Combine(appData, "ImageConverter", "settings.json");
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_settingsPath))
        {
            return AppSettings.Default;
        }

        try
        {
            await using var stream = File.OpenRead(_settingsPath);
            var settings = await JsonSerializer.DeserializeAsync<AppSettings>(stream, SerializerOptions, cancellationToken);
            return Sanitize(settings);
        }
        catch (JsonException exception)
        {
            _logger.LogWarning(exception, "Invalid settings JSON detected. Falling back to defaults.");
            return AppSettings.Default;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Unable to read settings. Falling back to defaults.");
            return AppSettings.Default;
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
        await using var stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, SerializerOptions, cancellationToken);
    }

    private static AppSettings Sanitize(AppSettings? settings)
    {
        if (settings is null)
        {
            return AppSettings.Default;
        }

        if (settings.Safety.MinimumReductionPercentage is < 0 or > 100 ||
            string.IsNullOrWhiteSpace(settings.Safety.BackupFolderName) ||
            !Enum.IsDefined(settings.Safety.BackupMode))
        {
            return new AppSettings
            {
                General = settings.General,
                Conversion = settings.Conversion,
                Files = settings.Files,
                Safety = new SafetySettings()
            };
        }

        var conversion = settings.Conversion;
        if (settings.Conversion.DefaultOutputFormat is ImageFormat.Heic or ImageFormat.Heif or ImageFormat.Svg or ImageFormat.Gif or ImageFormat.Unknown)
        {
            conversion = new ConversionDefaults
            {
                DefaultPreset = settings.Conversion.DefaultPreset,
                DefaultOutputMode = settings.Conversion.DefaultOutputMode,
                DefaultOutputFormat = ImageFormat.Jpeg,
                RecursiveFolderScanning = settings.Conversion.RecursiveFolderScanning
            };
        }

        var svg = settings.Svg;
        if (svg.MaximumInputBytes <= 0 ||
            svg.MaximumWidth <= 0 ||
            svg.MaximumHeight <= 0 ||
            !double.IsFinite(svg.MaximumMegapixels) ||
            svg.MaximumMegapixels <= 0 ||
            !double.IsFinite(svg.DefaultScale) ||
            svg.DefaultScale <= 0 ||
            !double.IsFinite(svg.DefaultDpi) ||
            svg.DefaultDpi <= 0 ||
            svg.AllowExternalResources ||
            svg.AllowScripts ||
            svg.AllowExternalEntities)
        {
            svg = new SvgSettings();
        }

        return new AppSettings
        {
            General = settings.General,
            Conversion = conversion,
            Files = settings.Files,
            Safety = settings.Safety,
            Svg = svg
            ,Animation = new AnimationSettings
            {
                DefaultPolicy = Enum.IsDefined(settings.Animation.DefaultPolicy) ? settings.Animation.DefaultPolicy : AnimationPolicy.Reject,
                DefaultFrameExportFormat = settings.Animation.DefaultFrameExportFormat is ImageFormat.Png or ImageFormat.Jpeg or ImageFormat.WebP or ImageFormat.Tiff or ImageFormat.Heic ? settings.Animation.DefaultFrameExportFormat : ImageFormat.Png,
                MaximumFrameCount = settings.Animation.MaximumFrameCount is > 0 and <= 100000 ? settings.Animation.MaximumFrameCount : 1000,
                MaximumTotalFramePixels = settings.Animation.MaximumTotalFramePixels is > 0 and <= 50000000000 ? settings.Animation.MaximumTotalFramePixels : 500000000
            },
            Raw = new RawSettings
            {
                DefaultMode = Enum.IsDefined(settings.Raw.DefaultMode) ? settings.Raw.DefaultMode : RawProcessingMode.EmbeddedPreview,
                AllowPreviewFallback = settings.Raw.AllowPreviewFallback,
                WhiteBalanceMode = Enum.IsDefined(settings.Raw.WhiteBalanceMode) ? settings.Raw.WhiteBalanceMode : RawWhiteBalanceMode.Camera,
                ExposureCompensationEv = double.IsFinite(settings.Raw.ExposureCompensationEv) ? Math.Clamp(settings.Raw.ExposureCompensationEv, -3, 3) : 0,
                AutoBright = settings.Raw.AutoBright, HighlightRecovery = settings.Raw.HighlightRecovery, NoiseReduction = settings.Raw.NoiseReduction,
                DemosaicQuality = Enum.IsDefined(settings.Raw.DemosaicQuality) ? settings.Raw.DemosaicQuality : RawDemosaicQuality.Balanced,
                OutputColorSpace = "sRGB",
                MaximumInputBytes = settings.Raw.ToLimits().MaximumInputBytes, MaximumWidth = settings.Raw.ToLimits().MaximumWidth,
                MaximumHeight = settings.Raw.ToLimits().MaximumHeight, MaximumMegapixels = settings.Raw.ToLimits().MaximumMegapixels,
                MaximumConcurrentFullDevelopmentJobs = settings.Raw.ToLimits().MaximumConcurrentFullDevelopmentJobs,
                ExternalProcessTimeoutSeconds = settings.Raw.ToLimits().ExternalProcessTimeoutSeconds
            },
            Optimization = SanitizeOptimization(settings.Optimization)
            ,History = settings.History.Sanitize()
        };
    }

    private static OptimizationSettings SanitizeOptimization(OptimizationSettings? value)
    {
        var d = new OptimizationSettings();
        if (value is null || !FileSizeUnits.TryToBytes(value.TargetValue, value.Unit, out var bytes) || bytes is < TargetSizeValidator.MinimumTargetBytes or > TargetSizeValidator.MaximumTargetBytes) return d;
        var safe = new TargetFileSizeSettings { TargetBytes=bytes, MinimumQuality=value.MinimumQuality, MaximumQuality=value.MaximumQuality, MaximumAttempts=value.MaximumAttempts, AllowDimensionReduction=value.AllowDimensionReduction, MinimumLongEdgePixels=value.MinimumLongEdgePixels, DimensionReductionStep=value.DimensionReductionStep, MaximumDimensionStages=value.MaximumDimensionStages, MaximumTotalAttempts=value.MaximumTotalAttempts, TimeoutSeconds=value.TimeoutSeconds }.Sanitize();
        return new OptimizationSettings { Mode=Enum.IsDefined(value.Mode)?value.Mode:d.Mode, TargetValue=value.TargetValue, Unit=Enum.IsDefined(value.Unit)?value.Unit:d.Unit, Policy=Enum.IsDefined(value.Policy)?value.Policy:d.Policy, MinimumQuality=safe.MinimumQuality, MaximumQuality=safe.MaximumQuality, MaximumAttempts=safe.MaximumAttempts, AllowDimensionReduction=safe.AllowDimensionReduction, MinimumLongEdgePixels=safe.MinimumLongEdgePixels, DimensionReductionStep=safe.DimensionReductionStep, MaximumDimensionStages=safe.MaximumDimensionStages, MaximumTotalAttempts=safe.MaximumTotalAttempts, MaximumConcurrentJobs=value.MaximumConcurrentJobs is >=1 and <=2?value.MaximumConcurrentJobs:d.MaximumConcurrentJobs, TimeoutSeconds=safe.TimeoutSeconds };
    }
}
