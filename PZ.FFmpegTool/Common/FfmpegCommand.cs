namespace PZ.FFmpegTool.Common;

internal static class FfmpegCommand
{
    public static string FormatCommand(string command, string input, string output)
    {
        return command.Replace("{input}", $"\"{input}\"")
            .Replace("{output}", $"\"{output}\"");
    }
}
