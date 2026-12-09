using SQLite;

namespace PZ.FFmpegTool.Tables;

[Table("t_variant")]
internal sealed class VariantTable
{
    [PrimaryKey]
    [Column("key")]
    public string Key { get; set; } = string.Empty;

    [Column("value")]
    public string Value { get; set; } = string.Empty;
}
