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
}
