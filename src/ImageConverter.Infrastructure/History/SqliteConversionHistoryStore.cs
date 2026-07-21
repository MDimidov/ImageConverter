using System.Globalization;
using System.Text;
using ImageConverter.Core.Enums;
using ImageConverter.Core.Interfaces;
using ImageConverter.Core.Models;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace ImageConverter.Infrastructure.History;

public sealed class SqliteConversionHistoryStore(IApplicationPaths paths, ILogger<SqliteConversionHistoryStore> logger) : IConversionHistoryStore
{
    private string ConnectionString => new SqliteConnectionStringBuilder { DataSource = paths.HistoryPath, Mode = SqliteOpenMode.ReadWriteCreate, Pooling = false }.ToString();
    public async Task InitializeAsync(CancellationToken token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(paths.HistoryPath)!); await using var db = new SqliteConnection(ConnectionString); await db.OpenAsync(token);
        await Command(db, "CREATE TABLE IF NOT EXISTS history (id TEXT PRIMARY KEY, job_id TEXT NOT NULL, timestamp TEXT NOT NULL, source_name TEXT NOT NULL, source_path TEXT NULL, source_format INTEGER NOT NULL, output_path TEXT NULL, output_format INTEGER NOT NULL, source_bytes INTEGER NOT NULL, output_bytes INTEGER NULL, reduction REAL NULL, preset TEXT NULL, optimization INTEGER NOT NULL, quality INTEGER NULL, width INTEGER NULL, height INTEGER NULL, status INTEGER NOT NULL, warnings TEXT NULL, failure_code TEXT NULL, duration_ms INTEGER NOT NULL, replaced INTEGER NOT NULL, backed_up INTEGER NOT NULL); CREATE INDEX IF NOT EXISTS ix_history_timestamp ON history(timestamp DESC);", token);
    }
    public async Task AddAsync(ConversionHistoryEntry e, HistoryOptions options, CancellationToken token)
    {
        if (!options.Enabled) return;
        try
        {
            await InitializeAsync(token); await using var db=new SqliteConnection(ConnectionString); await db.OpenAsync(token);
            await using var cmd=db.CreateCommand(); cmd.CommandText="INSERT OR REPLACE INTO history VALUES ($id,$job,$ts,$sn,$sp,$sf,$op,$of,$sb,$ob,$r,$p,$m,$q,$w,$h,$st,$wa,$fc,$d,$re,$ba)";
            Add(cmd,"$id",e.Id.ToString()); Add(cmd,"$job",e.JobId.ToString()); Add(cmd,"$ts",e.Timestamp.UtcDateTime.ToString("O")); Add(cmd,"$sn",e.SourceName); Add(cmd,"$sp",options.StoreFullPaths?e.SourcePath:null); Add(cmd,"$sf",(int)e.SourceFormat); Add(cmd,"$op",options.StoreFullPaths?e.OutputPath:Path.GetFileName(e.OutputPath)); Add(cmd,"$of",(int)e.OutputFormat); Add(cmd,"$sb",e.SourceSizeBytes); Add(cmd,"$ob",e.OutputSizeBytes); Add(cmd,"$r",e.ReductionPercentage); Add(cmd,"$p",e.PresetName); Add(cmd,"$m",(int)e.OptimizationMode); Add(cmd,"$q",e.FinalQuality); Add(cmd,"$w",e.FinalWidth); Add(cmd,"$h",e.FinalHeight); Add(cmd,"$st",(int)e.Status); Add(cmd,"$wa",e.Warnings); Add(cmd,"$fc",e.FailureCode); Add(cmd,"$d",e.DurationMilliseconds); Add(cmd,"$re",e.ReplacementOccurred?1:0); Add(cmd,"$ba",e.BackupOccurred?1:0); await cmd.ExecuteNonQueryAsync(token);
            var safe=options.Sanitize(); await Command(db,"DELETE FROM history WHERE timestamp < datetime('now', '-"+safe.RetentionDays+" days'); DELETE FROM history WHERE id NOT IN (SELECT id FROM history ORDER BY timestamp DESC LIMIT "+safe.MaximumEntries+");",token);
        }
        catch(Exception ex) when(ex is SqliteException or IOException or UnauthorizedAccessException){logger.LogWarning(ex,"History persistence failed; conversion remains successful.");}
    }
    public async Task<IReadOnlyList<ConversionHistoryEntry>> QueryAsync(HistoryQuery q,CancellationToken token)
    {
        await InitializeAsync(token); await using var db=new SqliteConnection(ConnectionString); await db.OpenAsync(token); await using var cmd=db.CreateCommand();
        var where=new List<string>(); if(q.SourceFormat is not null){where.Add("source_format=$sf");Add(cmd,"$sf",(int)q.SourceFormat);} if(q.OutputFormat is not null){where.Add("output_format=$of");Add(cmd,"$of",(int)q.OutputFormat);} if(q.From is not null){where.Add("timestamp >= $from");Add(cmd,"$from",q.From.Value.UtcDateTime.ToString("O"));} if(q.To is not null){where.Add("timestamp <= $to");Add(cmd,"$to",q.To.Value.UtcDateTime.ToString("O"));} if(!string.IsNullOrWhiteSpace(q.SearchText)){where.Add("(source_name LIKE $s OR output_path LIKE $s OR preset LIKE $s)");Add(cmd,"$s","%"+q.SearchText.Trim()+"%");}
        if(q.Status!=HistoryStatusFilter.All){var values=q.Status switch{HistoryStatusFilter.Successful=>new[]{(int)ConversionStatus.Completed,(int)ConversionStatus.CompletedWithWarning},HistoryStatusFilter.Failed=>new[]{(int)ConversionStatus.Failed},HistoryStatusFilter.Cancelled=>new[]{(int)ConversionStatus.Cancelled},_=>new[]{(int)ConversionStatus.Skipped}};where.Add("status IN ("+string.Join(',',values)+")");}
        cmd.CommandText="SELECT * FROM history"+(where.Count>0?" WHERE "+string.Join(" AND ",where):"")+" ORDER BY timestamp DESC LIMIT "+Math.Clamp(q.Limit,1,10000);
        var list=new List<ConversionHistoryEntry>(); await using var r=await cmd.ExecuteReaderAsync(token); while(await r.ReadAsync(token)) list.Add(Read(r)); return list;
    }
    public async Task RemoveAsync(IReadOnlyCollection<Guid> ids,CancellationToken token){if(ids.Count==0)return;await InitializeAsync(token);await using var db=new SqliteConnection(ConnectionString);await db.OpenAsync(token);foreach(var id in ids){await using var cmd=db.CreateCommand();cmd.CommandText="DELETE FROM history WHERE id=$id";Add(cmd,"$id",id.ToString());await cmd.ExecuteNonQueryAsync(token);}}
    public async Task ClearAsync(CancellationToken token){await InitializeAsync(token);await using var db=new SqliteConnection(ConnectionString);await db.OpenAsync(token);await Command(db,"DELETE FROM history;",token);}
    public async Task ExportCsvAsync(string path,HistoryQuery query,CancellationToken token){var entries=await QueryAsync(query,token);var sb=new StringBuilder("Timestamp,Source,SourceFormat,Output,OutputFormat,SourceBytes,OutputBytes,Reduction,Status,FailureCode\r\n");foreach(var e in entries)sb.AppendLine(string.Join(',',Csv(e.Timestamp.ToString("O")),Csv(e.SourceName),e.SourceFormat,Csv(e.OutputPath),e.OutputFormat,e.SourceSizeBytes,e.OutputSizeBytes,e.ReductionPercentage?.ToString(CultureInfo.InvariantCulture),e.Status,Csv(e.FailureCode)));await File.WriteAllTextAsync(path,sb.ToString(),new UTF8Encoding(true),token);}
    private static ConversionHistoryEntry Read(SqliteDataReader r)=>new(){Id=Guid.Parse(r.GetString(0)),JobId=Guid.Parse(r.GetString(1)),Timestamp=DateTimeOffset.Parse(r.GetString(2),CultureInfo.InvariantCulture),SourceName=r.GetString(3),SourcePath=r.IsDBNull(4)?null:r.GetString(4),SourceFormat=(ImageFormat)r.GetInt32(5),OutputPath=r.IsDBNull(6)?null:r.GetString(6),OutputFormat=(ImageFormat)r.GetInt32(7),SourceSizeBytes=r.GetInt64(8),OutputSizeBytes=r.IsDBNull(9)?null:r.GetInt64(9),ReductionPercentage=r.IsDBNull(10)?null:r.GetDouble(10),PresetName=r.IsDBNull(11)?null:r.GetString(11),OptimizationMode=(OptimizationMode)r.GetInt32(12),FinalQuality=r.IsDBNull(13)?null:r.GetInt32(13),FinalWidth=r.IsDBNull(14)?null:r.GetInt32(14),FinalHeight=r.IsDBNull(15)?null:r.GetInt32(15),Status=(ConversionStatus)r.GetInt32(16),Warnings=r.IsDBNull(17)?null:r.GetString(17),FailureCode=r.IsDBNull(18)?null:r.GetString(18),DurationMilliseconds=r.GetInt64(19),ReplacementOccurred=r.GetInt32(20)!=0,BackupOccurred=r.GetInt32(21)!=0};
    private static async Task Command(SqliteConnection db,string sql,CancellationToken token){await using var cmd=db.CreateCommand();cmd.CommandText=sql;await cmd.ExecuteNonQueryAsync(token);} private static void Add(SqliteCommand c,string n,object? v)=>c.Parameters.AddWithValue(n,v??DBNull.Value); private static string Csv(object? value){var s=value?.ToString()??string.Empty;return "\""+s.Replace("\"","\"\"")+"\"";}
}
