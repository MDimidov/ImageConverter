namespace ImageConverter.App.Services;

public static class FileDialogFilterBuilder
{
    public static readonly IReadOnlyList<string> SupportedExtensions =
    [
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".tif", ".tiff", ".svg", ".heic", ".heif", ".nef", ".cr2"
    ];

    public static string Build() => string.Join('|',
    [
        "Supported image files", ToPattern(SupportedExtensions),
        "Standard raster images", ToPattern([".jpg", ".jpeg", ".png", ".gif", ".webp", ".tif", ".tiff"]),
        "HEIC/HEIF images", ToPattern([".heic", ".heif"]),
        "SVG images", ToPattern([".svg"]),
        "Camera RAW images", ToPattern([".nef", ".cr2"]),
        "All files", "*.*"
    ]);

    private static string ToPattern(IEnumerable<string> extensions) =>
        string.Join(';', extensions.Select(extension => $"*{extension}"));
}
