using System.Security.Cryptography;
using System.Text;

namespace PZ.FFmpegTool.Common;

internal static class Utility
{
    public static void ListReplace<T>(List<T> list, T origin, T dest)
    {
        var index = list.IndexOf(origin);
        if (index >= 0)
        {
            list[index] = dest;
        }
    }
    public static Guid CreateGuid()
    {
        return Guid.CreateVersion7();
    }
    public static string ToSha256(string text)
    {
        Span<byte> bytes = Encoding.UTF8.GetBytes(text);
        Span<byte> result = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(bytes, result);

        return Convert.ToHexString(result);
    }

    public static readonly string[] VideoExts = [
        "*.asf", 
        "*.avi", 
        "*.mp4", 
        "*.mov", 
        "*.wmv", 
        "*.flv", 
        "*.mkv", 
        "*.webm", 
        "*.m4v", 
        "*.3gp", 
        "*.mpeg", 
        "*.mpg", 
        "*.rmvb", 
        "*.ts", 
        "*.vob"
    ];
}
