using Avalonia.Media;
using PZ.FFmpegTool.Common;
using SQLite;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PZ.FFmpegTool.Tables;

[Table("t_preset")]
internal sealed class Preset
{
    [Column("id"), PrimaryKey]
    public Guid Id { get; set; } = Guid.Empty;

    [Column("name"), MaxLength(30)]
    public string Name { get; set; } = "";

    [Column("remark"), MaxLength(300)]
    public string Remark { get; set; } = "";

    [Column("update_time")]
    public DateTime UpdateTime { get; set; }

    [Column("parameters"), MaxLength(5000)]
    public string Parameters { get; set; } = "";

    public PresetParameter[] LoadParameters()
    {
        if (!string.IsNullOrWhiteSpace(Parameters))
        {
            return JsonSerializer.Deserialize<PresetParameter[]>(Parameters) ?? [];
        }
        return [];
    }
    public string LoadCommand()
    {
        var s = LoadParameters().Select(i => i.Command);
        return string.Join(' ', s);
    }
}

internal class PresetParameter
{
    [JsonPropertyName("o")]
    public int Order { get; set; }
    [JsonPropertyName("l")]
    public string Label { get; set; }
    [JsonPropertyName("c")]
    public string Command { get; set; }
    [JsonPropertyName("r")]
    [JsonConverter(typeof(AvaColorConverter))]
    public Color Color { get; set; } = Colors.Transparent;

    public PresetParameter()
    {
        Order = 0;
        Label = "";
        Command = "";
    }
    public PresetParameter(int order, string label, string command)
    {
        Order = order;
        Label = label;
        Command = command;
    }
}
