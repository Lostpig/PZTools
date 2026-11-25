using System.Text;
using System.IO;

namespace PZToolBox.Modules;

public record ConvertRecord
{
    public string Original { get; init; }
    public string Converted { get; init; }
    public ConvertRecord(string original, string converted)
    {
        Original = original;
        Converted = converted;
    }
}

internal class LocaleEncoding
{
    public const int GB2312PageCode = 936;
    public const int ShiftJisPageCode = 932;

    public static string ConvertEncoding(string text, int from, int to)
    {
        var bytes = Encoding.GetEncoding(from).GetBytes(text);
        var res = Encoding.GetEncoding(to).GetString(bytes);
        return res;
    }

    public static List<ConvertRecord> ConvertDirectory(string path, int from, int to)
    {
        var records = new List<ConvertRecord>();
        ConvertDirectory(path, from, to, ref records);
        return records;
    }
    private static void ConvertDirectory(string path, int from, int to, ref List<ConvertRecord> records)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException($"Directory not found: {path}");
        }

        var files = Directory.GetFiles(path);
        var folders = Directory.GetDirectories(path);

        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            var converted = ConvertEncoding(name, from, to);

            if (converted != name)
            {
                var originalPath = file;
                var convertedPath = Path.Combine(Path.GetDirectoryName(file) ?? string.Empty, converted);

                File.Move(originalPath, convertedPath);
                records.Add(new ConvertRecord(originalPath, convertedPath));
            }
        }

        foreach (var folder in folders)
        {
            ConvertDirectory(folder, from, to, ref records);

            var name = Path.GetFileName(folder);
            var converted = ConvertEncoding(name, from, to);

            if (converted != name)
            {
                var originalPath = folder;
                var convertedPath = Path.Combine(Path.GetDirectoryName(folder) ?? string.Empty, converted);
                Directory.Move(originalPath, convertedPath);
                records.Add(new ConvertRecord(originalPath, convertedPath));
            }
        }
    }
}
