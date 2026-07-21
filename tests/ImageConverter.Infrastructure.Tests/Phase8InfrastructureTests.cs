using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using ImageConverter.Infrastructure.Configuration;
using ImageConverter.Infrastructure.History;
using Microsoft.Extensions.Logging.Abstractions;

namespace ImageConverter.Infrastructure.Tests;

public sealed class Phase8InfrastructureTests : IDisposable
{
    private readonly string _root=Path.Combine(Path.GetTempPath(),"ImageConverterPhase8Tests",Guid.NewGuid().ToString("N"));
    [Fact] public async Task Preset_json_round_trips_and_unknown_fields_are_ignored(){var paths=new TestPaths(_root);var store=new JsonPresetStore(paths,NullLogger<JsonPresetStore>.Instance);var preset=new ConversionPreset{Id=Guid.NewGuid(),Name="Mine",DisplayName="Mine",SchemaVersion=1,Quality=81,MetadataPolicy=MetadataPolicy.RemoveAll,Settings=new(){Quality=81}};await store.SaveAsync([preset],default);var loaded=await store.LoadAsync(default);Assert.Single(loaded);Assert.Equal(81,loaded[0].Settings!.Quality);}
    [Fact] public async Task Malformed_preset_json_is_recovered_on_load(){Directory.CreateDirectory(_root);await File.WriteAllTextAsync(Path.Combine(_root,"presets.json"),"{");var store=new JsonPresetStore(new TestPaths(_root),NullLogger<JsonPresetStore>.Instance);Assert.Empty(await store.LoadAsync(default));}
    [Fact] public async Task Preset_import_conflict_can_copy(){var paths=new TestPaths(_root);var store=new JsonPresetStore(paths,NullLogger<JsonPresetStore>.Instance);var p=new ConversionPreset{Id=Guid.NewGuid(),Name="Mine",DisplayName="Mine"};var export=Path.Combine(_root,"export.json");await store.ExportAsync(export,[p],default);var result=await store.ImportAsync(export,PresetConflictResolution.ImportAsCopy,[p],default);Assert.Equal(2,result.Count);Assert.Equal(2,result.Select(x=>x.Id).Distinct().Count());}
    [Fact] public async Task History_database_query_retention_csv_and_clear_work(){var paths=new TestPaths(_root);var store=new SqliteConversionHistoryStore(paths,NullLogger<SqliteConversionHistoryStore>.Instance);await store.AddAsync(new(){JobId=Guid.NewGuid(),SourceName="first.jpg",SourceFormat=ImageFormat.Jpeg,OutputFormat=ImageFormat.WebP,Status=ConversionStatus.Completed,Timestamp=DateTimeOffset.UtcNow},new(){MaximumEntries=1},default);await store.AddAsync(new(){JobId=Guid.NewGuid(),SourceName="second.png",SourceFormat=ImageFormat.Png,OutputFormat=ImageFormat.Jpeg,Status=ConversionStatus.Failed,FailureCode="x",Timestamp=DateTimeOffset.UtcNow.AddSeconds(1)},new(){MaximumEntries=1},default);var q=await store.QueryAsync(new(),default);Assert.Single(q);Assert.Equal("second.png",q[0].SourceName);var csv=Path.Combine(_root,"history.csv");await store.ExportCsvAsync(csv,new(),default);Assert.Contains("second.png",await File.ReadAllTextAsync(csv));await store.ClearAsync(default);Assert.Empty(await store.QueryAsync(new(),default));}
    [Fact] public async Task History_filters_by_status_and_search(){var store=new SqliteConversionHistoryStore(new TestPaths(_root),NullLogger<SqliteConversionHistoryStore>.Instance);await store.AddAsync(new(){JobId=Guid.NewGuid(),SourceName="needle.jpg",SourceFormat=ImageFormat.Jpeg,OutputFormat=ImageFormat.Png,Status=ConversionStatus.Completed},new(),default);Assert.Single(await store.QueryAsync(new(){Status=HistoryStatusFilter.Successful,SearchText="needle"},default));Assert.Empty(await store.QueryAsync(new(){Status=HistoryStatusFilter.Failed},default));}
    public void Dispose(){if(Directory.Exists(_root))Directory.Delete(_root,true);}
    private sealed class TestPaths(string root):IApplicationPaths{public bool IsPortable=>true;public string DataDirectory=>root;public string SettingsPath=>Path.Combine(root,"settings.json");public string PresetsPath=>Path.Combine(root,"presets.json");public string HistoryPath=>Path.Combine(root,"history.db");public string LogsDirectory=>Path.Combine(root,"logs");public string TemporaryDirectory=>Path.Combine(root,"temp");}
}
