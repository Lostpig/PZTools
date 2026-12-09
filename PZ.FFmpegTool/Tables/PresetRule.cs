using SQLite;

namespace PZ.FFmpegTool.Tables;

[Table("t_preset_rule")]
internal sealed class PresetRule
{
    [PrimaryKey]
    [Column("id"), AutoIncrement]
    public int Id { get; set; }

    [Column("preset_id")]
    public string PresetId { get; set; } = string.Empty;
    [Column("priority")]
    public int Priority { get; set; } = 0;
    [Column("name")]
    public string Name { get; set; } = string.Empty;
    [Column("condition")]
    public string Condition { get; set; } = string.Empty;
    [Column("attach_command")]
    public string AttachCommand { get; set; } = string.Empty;
    [Column("update_time")]
    public DateTime UpdateTime { get; set; }
}
