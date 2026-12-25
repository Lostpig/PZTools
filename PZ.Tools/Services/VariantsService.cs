using System.Text;

namespace PZ.Tools.Services;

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

        _cache.Clear();
        foreach (var kvp in dict)
        {
            _cache[kvp.Key] = kvp.Value;
        }
    }
    private void SaveToFile()
    {
        var root = System.AppDomain.CurrentDomain.BaseDirectory;
        var file = Path.Combine(root, "pztools.variants.json");
        var json = System.Text.Json.JsonSerializer.Serialize(_cache, new System.Text.Json.JsonSerializerOptions() { WriteIndented = true });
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

    public void SetVariant<T>(string key, T value)
    {
        if (value == null) return;

        Type t = typeof(T);
        if (t.IsEnum)   
        {
            SetVariant(key, Convert.ToInt32(value).ToString());
        }
        else
        {
            SetVariant(key, value.ToString() ?? "");
        }
    }
    public bool GetVariant<T>(string key, out T value)
    {
        Type t = typeof(T);
        if (t.IsEnum)
        {
            string strVal = GetVariant(key);
            if (int.TryParse(strVal, out int intVal))
            {
                value = (T)Enum.ToObject(t, intVal);
                return true;
            }
        }
        else
        {
            string strVal = GetVariant(key);
            try
            {
                value = (T)Convert.ChangeType(strVal, t);
                return true;
            }
            catch
            {
                // ignore
            }
        }
        value = default!;
        return false;
    }
}
