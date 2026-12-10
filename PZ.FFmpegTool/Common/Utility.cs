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
    public static string CreateUUID()
    {
        return Guid.NewGuid().ToString("N");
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
