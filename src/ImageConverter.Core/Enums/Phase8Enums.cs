namespace ImageConverter.Core.Enums;

public enum RotationMode { None, Clockwise90, Rotate180, Clockwise270 }
public enum FlipMode { None, Horizontal, Vertical }
public enum CropMode { None, CustomRectangle, AspectRatio, Centered, PreviewSelection }
public enum CropAspectRatio { Original, Free, Square, FourThree, ThreeTwo, SixteenNine, NineSixteen }
public enum WatermarkType { Text, Image }
public enum WatermarkPosition { TopLeft, TopCenter, TopRight, CenterLeft, Center, CenterRight, BottomLeft, BottomCenter, BottomRight, Custom }
public enum RenameCaseConversion { Unchanged, Lower, Upper }
public enum PresetConflictResolution { Skip, ImportAsCopy, ReplaceExistingUserPreset }
public enum HistoryStatusFilter { All, Successful, Failed, Cancelled, Skipped }
public enum ComparisonMode { SideBySide, SplitSlider }

public enum Phase8ErrorCode
{
    None, InvalidPreset, PresetConflict, PresetSchemaUnsupported, HistoryDatabaseUnavailable,
    HistoryExportFailure, ComparisonPreviewFailure, InvalidRenameTemplate, OutputNameConflict,
    InvalidCrop, CropOutsideBounds, InvalidWatermark, WatermarkFileMissing, WatermarkRenderFailure,
    PortableDataDirectoryUnavailable, InstallerBuildFailure
}
