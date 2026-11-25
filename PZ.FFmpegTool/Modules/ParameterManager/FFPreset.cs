using System.Drawing;
using System.Text.Json.Serialization;

namespace PZ.FFmpegTool.Modules.ParameterManager;

internal sealed class FFMpegPreset
{
    [JsonPropertyName("n")]
    public string Name { get; set; } = "";

    [JsonPropertyName("p")]
    public List<FFMpegParameter> Parameters { get; set; } = [];
}

internal sealed class FFMpegParameter
{
    [JsonPropertyName("l")]
    public string Label { get; set; } = "";

    [JsonPropertyName("r")]
    public string Remark { get; set; } = "";

    [JsonPropertyName("m")]
    public string Command { get; set; } = "";

    [JsonPropertyName("c")]
    public Color Color { get; set; } = Color.White;
}
