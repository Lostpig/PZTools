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
    public Guid Id { get; set; } = Guid.Empty;
    [Column("input"), MaxLength(300)]
    public string Input { get; set; } = string.Empty;
    [Column("output"), MaxLength(300)]
    public string Output { get; set; } = string.Empty;
    [Column("command"), MaxLength(1000)]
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
    [Column("duration")]
    public TimeSpan Duration { get; set; } = TimeSpan.Zero;
    [Column("input_size")]
    public long InputSize { get; set; } = 0L;
    [Column("output_size")]
    public long OutputSize { get; set; } = 0L;


    [Ignore]
    public string FileName => Path.GetFileName(Input);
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
    [Ignore]
    public string DurationText => Duration.ToString(@"hh\:mm\:ss");
}
