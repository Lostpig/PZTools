using SQLite;

namespace PZ.FFmpegTool.Tables;

[Table("t_config_rule")]
internal sealed class ConfigRule
{
    [PrimaryKey]
    [Column("id"), AutoIncrement]
    public int Id { get; set; }

    [Column("config_id")]
    public Guid ConfigId { get; set; } = Guid.Empty;
    [Column("priority")]
    public int Priority { get; set; } = 0;
    [Column("name")]
    public string Name { get; set; } = string.Empty;
    [Column("condition")]
    public string Condition { get; set; } = string.Empty;
    [Column("update_time")]
    public DateTime UpdateTime { get; set; }
}
