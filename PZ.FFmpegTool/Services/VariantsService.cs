using System.Text;

namespace PZ.FFmpegTool.Services;

internal static class VariantFields
{
    public static string Language = "language";
    public static string Theme = "theme";
}

internal class VariantsService
{
    private readonly Dictionary<string, string> _cache = [];

    public VariantsService()
    {
        LoadFromFile();
    }

    private void LoadFromFile()
    {
        var root = System.AppDomain.CurrentDomain.BaseDirectory;
        var file = Path.Combine(root, "pztools.variants.json");

        if (!File.Exists(file)) return;

        var json = File.ReadAllText(file, Encoding.UTF8);
        var dict = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);

        if (dict == null) return;

        _cache[VariantFields.Language] = dict.GetValueOrDefault(VariantFields.Language, "");
        _cache[VariantFields.Theme] = dict.GetValueOrDefault(VariantFields.Theme, "");
    }
    private void SaveToFile()
    {
        var root = System.AppDomain.CurrentDomain.BaseDirectory;
        var file = Path.Combine(root, "pztools.variants.json");
        var dict = new Dictionary<string, string>()
        {
            { VariantFields.Language, _cache.GetValueOrDefault(VariantFields.Language, "") },
            { VariantFields.Theme, _cache.GetValueOrDefault(VariantFields.Theme, "") }
        };
        var json = System.Text.Json.JsonSerializer.Serialize(dict, new System.Text.Json.JsonSerializerOptions() { WriteIndented = true });
        File.WriteAllText(file, json, Encoding.UTF8);
    }

    public void Close()
    {
        SaveToFile();
    }

    public string GetVariant(string key)
    {
        if (_cache.TryGetValue(key, out string? value)) return value;
        return "";
    }
    public void SetVariant(string key, string value)
    {
        if (_cache.TryGetValue(key, out string? orgVal) && orgVal == value) return;
        _cache[key] = value;
    }
    public IEnumerable<KeyValuePair<string, string>> GetAll()
    {
        return _cache;
    }
}
