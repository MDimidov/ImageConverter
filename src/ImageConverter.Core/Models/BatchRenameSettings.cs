using ImageConverter.Core.Enums;

namespace ImageConverter.Core.Models;

public sealed class BatchRenameSettings
{
    public bool Enabled { get; init; }
    public string Template { get; init; } = "{name}_converted";
    public int StartIndex { get; init; } = 1;
    public int IndexIncrement { get; init; } = 1;
    public string Prefix { get; init; } = string.Empty;
    public string Suffix { get; init; } = string.Empty;
    public bool ReplaceSpaces { get; init; }
    public string SpaceReplacement { get; init; } = "_";
    public RenameCaseConversion CaseConversion { get; init; }
    public char InvalidCharacterReplacement { get; init; } = '_';
}

public sealed record RenameItem(Guid JobId, string SourcePath, ImageFormat OutputFormat, int Width, int Height, string PresetName);
public sealed record RenamePlanItem(Guid JobId, string SourcePath, string FileName, string FullPath, int Index);
public sealed class RenamePlanResult
{
    public bool Success => ErrorCode == Phase8ErrorCode.None;
    public Phase8ErrorCode ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
    public IReadOnlyList<RenamePlanItem> Items { get; init; } = [];
}
