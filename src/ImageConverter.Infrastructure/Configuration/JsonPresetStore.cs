using System.Text.Json;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Core.Validation;
using Microsoft.Extensions.Logging;

namespace ImageConverter.Infrastructure.Configuration;

public sealed class JsonPresetStore(IApplicationPaths paths, ILogger<JsonPresetStore> logger) : IPresetStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private sealed class Envelope { public int SchemaVersion { get; init; } = 1; public string ApplicationVersion { get; init; } = typeof(JsonPresetStore).Assembly.GetName().Version?.ToString() ?? "0.0.0"; public IReadOnlyList<ConversionPreset> Presets { get; init; } = []; }

    public async Task<IReadOnlyList<ConversionPreset>> LoadAsync(CancellationToken token)
    {
        if (!File.Exists(paths.PresetsPath)) return [];
        await using var stream = File.OpenRead(paths.PresetsPath);
        try { return Validate((await JsonSerializer.DeserializeAsync<Envelope>(stream, Json, token))?.Presets ?? []); }
        catch (JsonException ex) { logger.LogWarning(ex, "Malformed preset storage rejected."); return []; }
    }
    public async Task SaveAsync(IReadOnlyList<ConversionPreset> presets, CancellationToken token)
    {
        var safe = Validate(presets.Where(p => !p.IsBuiltIn)); Directory.CreateDirectory(Path.GetDirectoryName(paths.PresetsPath)!);
        await AtomicWriteAsync(paths.PresetsPath, new Envelope { Presets = safe }, token);
    }
    public Task ExportAsync(string path, IReadOnlyList<ConversionPreset> presets, CancellationToken token) => AtomicWriteAsync(Path.GetFullPath(path), new Envelope { Presets = Validate(presets) }, token);
    public async Task<IReadOnlyList<ConversionPreset>> ImportAsync(string path, PresetConflictResolution resolution, IReadOnlyList<ConversionPreset> existing, CancellationToken token)
    {
        await using var stream = File.OpenRead(Path.GetFullPath(path)); Envelope? envelope;
        try { envelope = await JsonSerializer.DeserializeAsync<Envelope>(stream, Json, token); } catch (JsonException ex) { throw new InvalidDataException("Preset JSON is malformed.", ex); }
        if (envelope is null || envelope.SchemaVersion != PresetValidator.CurrentSchemaVersion) throw new InvalidDataException("Preset schema is unsupported.");
        var result = existing.ToList();
        foreach (var imported in Validate(envelope.Presets))
        {
            var conflict = result.FirstOrDefault(x => x.Id == imported.Id || string.Equals(x.Name.Trim(), imported.Name.Trim(), StringComparison.OrdinalIgnoreCase));
            if (conflict is null) { result.Add(WithUserSafety(imported)); continue; }
            if (resolution == PresetConflictResolution.Skip || conflict.IsBuiltIn) continue;
            if (resolution == PresetConflictResolution.ImportAsCopy) result.Add(Copy(imported));
            else { result.Remove(conflict); result.Add(WithUserSafety(imported)); }
        }
        return result;

        ConversionPreset WithUserSafety(ConversionPreset p) => new() { Id=p.Id, Name=p.Name.Trim(), DisplayName=p.DisplayName, Description=p.Description, SchemaVersion=p.SchemaVersion, IsBuiltIn=false, Quality=p.Quality, Resize=p.Resize, MetadataPolicy=p.MetadataPolicy, Settings=p.Settings };
        ConversionPreset Copy(ConversionPreset p) => new() { Id=Guid.NewGuid(), Name=UniqueName(p.Name, result), DisplayName=p.DisplayName, Description=p.Description, SchemaVersion=p.SchemaVersion, IsBuiltIn=false, Quality=p.Quality, Resize=p.Resize, MetadataPolicy=p.MetadataPolicy, Settings=p.Settings };
    }
    private static string UniqueName(string source, IReadOnlyCollection<ConversionPreset> existing) { for (var i=1;;i++){var name=$"{source.Trim()} ({i})"; if(!PresetValidator.HasDuplicateName(existing,name)) return name;} }
    private static IReadOnlyList<ConversionPreset> Validate(IEnumerable<ConversionPreset> presets) { var ids=new HashSet<Guid>(); var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase); var result=new List<ConversionPreset>(); foreach(var p in presets){var v=PresetValidator.Validate(p); if(!v.IsValid) throw new InvalidDataException(v.Message); if(!ids.Add(p.Id)||!names.Add(p.Name.Trim())) throw new InvalidDataException("Preset IDs and names must be unique."); result.Add(p);} return result; }
    private static async Task AtomicWriteAsync(string path, Envelope value, CancellationToken token) { Directory.CreateDirectory(Path.GetDirectoryName(path)!); var temp=path+".tmp-"+Guid.NewGuid().ToString("N"); try { await using(var stream=File.Create(temp)) await JsonSerializer.SerializeAsync(stream,value,Json,token); File.Move(temp,path,true); } finally { if(File.Exists(temp)) File.Delete(temp); } }
}
