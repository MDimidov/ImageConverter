using CommunityToolkit.Mvvm.ComponentModel;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Models;

namespace ImageConverter.App.ViewModels;

public partial class FileItemViewModel : ObservableObject
{
    public FileItemViewModel(ConversionJob job)
    {
        Job = job;
    }

    public ConversionJob Job { get; }

    [ObservableProperty]
    private bool _isSelected;

    public string FileName => Job.FileName;

    public string FullPath => Job.SourcePath;

    public ImageFormat SourceFormat => Job.SourceFormat;

    public long SourceSizeBytes => Job.SourceSizeBytes;

    public int? Width => Job.SourceWidth;

    public int? Height => Job.SourceHeight;

    public string RawMode => Job.IsRaw ? Job.Settings.RawDevelopment.Mode.ToString() : string.Empty;

    public string? Camera => Job.RawInfo is null ? null : string.Join(' ', new[] { Job.RawInfo.CameraMake, Job.RawInfo.CameraModel }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public string? PreviewDimensions => Job.RawInfo?.PreviewWidth is > 0 && Job.RawInfo.PreviewHeight is > 0 ? $"{Job.RawInfo.PreviewWidth} x {Job.RawInfo.PreviewHeight}" : null;

    public string Animated => Job.IsAnimated ? "Yes" : "No";

    public int FrameCount => Job.FrameCount;

    public long DurationMilliseconds => Job.FrameDelaysMilliseconds.Sum(delay => (long)delay);

    public AnimationPolicy AnimationPolicy => Job.AnimationPolicy;

    public ImageFormat AssignedOutputFormat
    {
        get => Job.OutputFormat;
        set
        {
            if (Job.OutputFormat == value)
            {
                return;
            }

            Job.OutputFormat = value;
            OnPropertyChanged();
        }
    }

    public string AssignedPreset => Job.AssignedPreset;

    public ConversionStatus Status => Job.Status;

    public string? WarningOrError => Job.WarningOrError;

    public string? OutputPath => Job.DestinationPath ?? Job.FrameExportDirectory;

    public string? FrameExportDirectory => Job.FrameExportDirectory;

    public long? OutputSizeBytes => Job.OutputSizeBytes;

    public double? ReductionPercentage => Job.ReductionPercentage;

    public string? ReplacementResult => Job.Settings.ReplacementPolicy.ReplaceOriginal
        ? Job.WarningOrError
        : null;

    public void RefreshResultProperties()
    {
        OnPropertyChanged(nameof(AssignedOutputFormat));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(WarningOrError));
        OnPropertyChanged(nameof(OutputPath));
        OnPropertyChanged(nameof(FrameExportDirectory));
        OnPropertyChanged(nameof(OutputSizeBytes));
        OnPropertyChanged(nameof(ReductionPercentage));
        OnPropertyChanged(nameof(ReplacementResult));
    }
}
