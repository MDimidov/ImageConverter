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

    public ImageFormat AssignedOutputFormat => Job.OutputFormat;

    public string AssignedPreset => Job.AssignedPreset;

    public ConversionStatus Status => Job.Status;

    public string? WarningOrError => Job.WarningOrError;
}
