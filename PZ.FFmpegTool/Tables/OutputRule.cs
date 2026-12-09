using SQLite;

namespace PZ.FFmpegTool.Tables;

internal enum OutputType
{
    SourcePath = 0,
    AbsolutePath = 1,
    RelativePath = 2
}

[Table("t_output_rule")]
internal sealed class OutputRule
{
    [PrimaryKey]
    [Column("id"), AutoIncrement]
    public int Id { get; set; }

    [Column("priority")]
    public int Priority { get; set; } = 0;
    [Column("name")]
    public string Name { get; set; } = string.Empty;
    [Column("condition")]
    public string Condition { get; set; } = string.Empty;
    [Column("update_time")]
    public DateTime UpdateTime { get; set; }

    [Column("file_name")]
    public string FileName { get; set; } = string.Empty;
    [Column("output_path")]
    public string OutputPath { get; set; } = string.Empty;
    [Column("output_type")]
    public OutputType OutputType { get; set; } = OutputType.SourcePath;
}
