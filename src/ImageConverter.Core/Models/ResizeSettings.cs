namespace ImageConverter.Core.Models;

public sealed class ResizeSettings
{
    public bool Enabled { get; init; }

    public int? MaxLongEdge { get; init; }

    public static ResizeSettings None => new();
}
