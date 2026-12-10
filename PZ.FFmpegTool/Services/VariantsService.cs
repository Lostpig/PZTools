using PZ.FFmpegTool.Tables;
using System.Text;

namespace PZ.FFmpegTool.Services;

internal static class VariantFields
{
    public static string Language = "language";
    public static string Theme = "theme";
    public static string FfmpegPath = "ffmpeg_path";
}

internal class VariantsService(DBService db)
{
    private readonly Dictionary<string, string> _cache = [];

    public VariantTable[] GetAll()
    {
        return db.Conn.Table<VariantTable>().ToArray();
    }
    public string GetVariant(string key)
    {
        if (_cache.TryGetValue(key, out string? value)) return value;

        var tb = db.Conn.Find<VariantTable>(key);
        value = tb?.Value ?? "";
        _cache.Add(key, value);

        return value;
    }
    public void SetVariant(string key, string value)
    {
        if (_cache.TryGetValue(key, out string? orgVal) && orgVal == value) return;

        var v = new VariantTable() { Key = key, Value = value };
        db.Conn.InsertOrReplace(v);

        _cache[key] = value;
    }
}
