using PZ.FFmpegTool.Services;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace PZ.FFmpegTool.Common;

internal class DataContainer<T>
{
    [JsonPropertyName("dbversion")]
    public int Version { get; set; }
    [JsonPropertyName("signature")]
    public string Signature { get; set; }
    [JsonPropertyName("items")]
    public T[] Items { get; set; }

    [JsonConstructor]
    public DataContainer()
    {
        Version = -1;
        Signature = "";
        Items = [];
    }
    public DataContainer(string module, T[] items)
    {
        Version = DBService.DBVersion;
        Signature = DataTransform.ModuleSignature(module);
        Items = items;
    }
}

internal static class DataTransform
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Strict)
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters =
        {
            new GuidConverter(),
            new AvaColorConverter()
        }
    };
    public static string ModuleSignature(string module)
    {
        return Utility.ToSha256($"PZFF.{module.ToUpper()}");
    }

    public static void ExportJson<T>(string file, string module, T[] items)
    {
        var data = new DataContainer<T>(module, items);

        using var stream = File.OpenWrite(file);
        JsonSerializer.Serialize(stream, data, _jsonOptions);
    }
    public static T[] ImportJson<T>(string file, string module)
    {
        using var stream = File.OpenRead(file);
        var data = JsonSerializer.Deserialize<DataContainer<T>>(stream, _jsonOptions);

        if (data?.Version != DBService.DBVersion || data?.Signature != ModuleSignature(module))
        {
            throw new NotSupportedException("Not support json file to import");
        }

        return data.Items;
    }
}
