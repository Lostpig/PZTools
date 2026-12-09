using SQLite;

namespace PZ.FFmpegTool.Tables;

[Table("t_preset")]
internal sealed class Preset
{
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;
    [Column("label"), MaxLength(50)]
    public string Label { get; set; } = string.Empty;
    [Column("remark"), MaxLength(500)]
    public string Remark { get; set; } = string.Empty;
    [Column("command"), MaxLength(500)]
    public string Command { get; set; } = string.Empty;
    [Column("update_time")]
    public DateTime UpdateTime { get; set; }
}
