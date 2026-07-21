using System.Runtime.CompilerServices;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Presets;
using ImageConverter.Core.Validation;

namespace ImageConverter.Infrastructure.FileSystem;

public sealed class FileImportService : IFileImportService
{
    private readonly IImageInspector _imageInspector;

    public FileImportService(IImageInspector imageInspector)
    {
        _imageInspector = imageInspector;
    }

    public async Task<FileImportResult> ImportFilesAsync(
        IEnumerable<string> paths,
        ConversionSettings settings,
        CancellationToken cancellationToken)
    {
        var normalized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var duplicates = new List<string>();
        var unsupported = new List<string>();
        var jobs = new List<ConversionJob>();
        var preset = DefaultPresets.GetByName(settings.PresetName);

        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var fullPath = Path.GetFullPath(path);
            if (!normalized.Add(fullPath))
            {
                duplicates.Add(fullPath);
                continue;
            }

            var info = await _imageInspector.InspectAsync(fullPath, cancellationToken);
            if (!info.IsSupported)
            {
                unsupported.Add(fullPath);
            }

            jobs.Add(new ConversionJob
            {
                SourcePath = fullPath,
                SourceFormat = info.Format,
                OutputFormat = OutputFormatRules.ResolveOutputFormat(settings.OutputMode, settings.OutputFormat, info.Format),
                AssignedPreset = preset.DisplayName,
                Settings = new ConversionSettings
                {
                    OutputMode = settings.OutputMode,
                    OutputFormat = settings.OutputFormat,
                    PresetName = preset.Name,
                    Quality = preset.Quality,
                    MetadataPolicy = preset.MetadataPolicy,
                    Resize = preset.Resize,
                    SvgRasterization = settings.SvgRasterization,
                    ReplacementPolicy = settings.ReplacementPolicy,
                    AnimationPolicy = settings.AnimationPolicy,
                    FrameExportFormat = settings.FrameExportFormat,
                    AnimationLimits = settings.AnimationLimits,
                    RawDevelopment = settings.RawDevelopment,
                    RawLimits = settings.RawLimits,
                },
                Status = info.IsSupported ? ConversionStatus.Ready : ConversionStatus.Unsupported,
                SourceSizeBytes = info.FileSizeBytes,
                SourceWidth = info.Width,
                SourceHeight = info.Height,
                HasTransparency = info.HasTransparency,
                IsAnimated = info.Animation.IsAnimated,
                IsRaw = info.RawInfo?.IsRaw == true,
                RawInfo = info.RawInfo,
                FrameCount = info.Animation.FrameCount,
                FrameDelaysMilliseconds = info.Animation.FrameDelaysMilliseconds,
                LoopCount = info.Animation.LoopCount,
                AnimationPolicy = settings.AnimationPolicy,
                WarningOrError = info.WarningOrError
            });
        }

        return new FileImportResult
        {
            AddedJobs = jobs,
            DuplicatePaths = duplicates,
            UnsupportedPaths = unsupported
        };
    }

    public async IAsyncEnumerable<string> EnumerateFilesAsync(
        string folderPath,
        bool recursive,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
        foreach (var file in Directory.EnumerateFiles(folderPath, "*.*", option))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return file;
            await Task.Yield();
        }
    }
}
