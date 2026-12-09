using SQLite;

namespace PZ.FFmpegTool.Tables;

internal enum TaskStatus
{   Stop = 0,
    Pending = 1,
    Running = 2,
    Completed = 3,
    Failed = 4
}

[Table("t_task")]
internal sealed class FfMpegTask
{
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;
    [Column("source")]
    public string Source { get; set; } = string.Empty;
    [Column("target")]
    public string Target { get; set; } = string.Empty;
    [Column("command")]
    public string Command { get; set; } = string.Empty;
    [Column("create_time")]
    public DateTime CreateTime { get; set; }
    [Column("update_time")]
    public DateTime UpdateTime { get; set; }

    [Column("status")]
    public TaskStatus Status { get; set; } = TaskStatus.Stop;
    [Column("log")]
    public string Log { get; set; } = string.Empty;
    [Column("elapsed")]
    public TimeSpan Elapsed { get; set; } = TimeSpan.Zero;
    [Column("source_size")]
    public long SourceSize { get; set; } = 0L;
    [Column("dest_size")]
    public long DestSize { get; set; } = 0L;

    [Ignore]
    public string FileName => Path.GetFileName(Source);
    [Ignore]
    public string StatusName => Status switch
    {
        TaskStatus.Stop => LL.TaskQueue.Stop,
        TaskStatus.Pending => LL.TaskQueue.Pending,
        TaskStatus.Running => LL.TaskQueue.Running,
        TaskStatus.Completed => LL.TaskQueue.Completed,
        TaskStatus.Failed => LL.TaskQueue.Failed,
        _ => ""
    };
    [Ignore]
    public string ElapsedText => Elapsed.ToString(@"hh\:mm\:ss");
}
