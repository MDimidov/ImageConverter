namespace ImageConverter.Core.Models;

public sealed record SvgDocumentDimensions(
    double? IntrinsicWidth,
    double? IntrinsicHeight,
    double? ViewBoxWidth,
    double? ViewBoxHeight);
