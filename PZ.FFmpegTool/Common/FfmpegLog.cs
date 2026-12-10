using System.Globalization;
using System.Text.RegularExpressions;

namespace PZ.FFmpegTool.Common;

enum LogType
{
    InputMeta,
    Progress,
    Error,
    Unknown
}

internal record FfmpegLog(LogType Type, string Message, DateTime Time);
internal record FFInputMeta(TimeSpan Duration, float Bitrate);
internal record FFProgress(int Frame, long Size, float Speed, TimeSpan Time, TimeSpan Elapsed);

internal static partial class FfmpegLogParser
{
    /// <summary>
    /// ffmpeg 的进度行，把 stderr 重定向后每一行形如：
    /// frame= 3046 fps= 68 q=24.0 Lsize=   37933KiB time=00:02:02.87 bitrate=2529.0kbits/s dup=0 drop=470 speed=2.73x elapsed=0:00:44.96
    /// </summary>
    [GeneratedRegex(@"frame=\s*(?<value>\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FramePattern();

    /// <summary>进度行中的已写出体积，新版 ffmpeg 是 <c>Lsize= 37933KiB</c>，旧版是 <c>size=   1024kB</c>。</summary>
    [GeneratedRegex(@"L?size=\s*(?<value>N/A|[\d.]+)\s*(?<unit>[KMGT]?i?B?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SizePattern();

    /// <summary>进度行中的已编码时长，例如 <c>time=00:02:02.87</c>，有时是 <c>N/A</c> 或负数。</summary>
    [GeneratedRegex(@"\btime=(?<value>N/A|-?[\d:.]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TimePattern();

    /// <summary>进度行中的编码速度，例如 <c>speed=2.73x</c>；刚开始编码时是 <c>speed=N/A</c>，注意此时没有 x。</summary>
    [GeneratedRegex(@"speed=\s*(?<value>N/A|-?[\d.]+)x?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SpeedPattern();

    /// <summary>进度行中的实际耗时，例如 <c>elapsed=0:00:44.96</c>，只有新版 ffmpeg 会输出。</summary>
    [GeneratedRegex(@"elapsed=(?<value>N/A|-?[\d:.]+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ElapsedPattern();

    /// <summary>输入元数据行，例如 <c>Duration: 00:02:02.87, start: 0.000000, bitrate: 2529 kb/s</c>。</summary>
    [GeneratedRegex(@"Duration:\s*(?<duration>N/A|-?[\d:.]+)(?:\s*,\s*start:\s*(?<start>N/A|-?[\d.]+))?(?:\s*,\s*bitrate:\s*(?<bitrate>N/A|[\d.]+)\s*(?:kb?it?/s)?)?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InputMetaPattern();

    /// <summary>
    /// ffmpeg 的失败信息不一定以 "Error" 开头（例如 <c>Conversion failed!</c>、<c>moov atom not found</c>），
    /// 因此按关键字识别；命中任意一个即视为错误。
    /// </summary>
    private static readonly string[] ErrorKeywords =
    [
        "error",
        "failed",
        "failure",
        "invalid",
        "no such ",
        "not found",
        "not divisible by",
        "cannot ",
        "can't ",
        "could not",
        "unable to",
        "unsupported",
        "unrecognized ",
        "unknown ",
        "option not found",
        "permission denied",
        "out of memory",
        "conversion failed",
        "at least one output file must be specified",
        "broken pipe",
        "connection refused",
        "does not exist",
        "matches no streams"
    ];

    /// <summary>
    /// 解析ffmpeg日志的类型
    /// </summary>
    /// <param name="log">ffmpeg 输出的一行日志（stderr/stdout 的每一行）</param>
    /// <returns>带类型的日志，时间取解析时的本地时间</returns>
    public static FfmpegLog ParseLog(string log)
    {
        ArgumentNullException.ThrowIfNull(log);

        var message = log.Trim();
        return new FfmpegLog(Classify(message), message, DateTime.Now);
    }

    /// <summary>
    /// 如果是输入视频元数据信息，则解析该日志，否则抛异常
    /// </summary>
    /// <param name="ffLog"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">日志不是输入元数据信息，或无法解析出其中的字段</exception>
    public static FFInputMeta ParseInputMeta(FfmpegLog ffLog)
    {
        ArgumentNullException.ThrowIfNull(ffLog);

        if (ffLog.Type != LogType.InputMeta)
        {
            throw new InvalidOperationException($"日志类型为 {ffLog.Type}，不是输入元数据信息：{ffLog.Message}");
        }

        var match = InputMetaPattern().Match(ffLog.Message);
        if (!match.Success)
        {
            throw new InvalidOperationException($"无法解析输入元数据信息：{ffLog.Message}");
        }

        // Duration/bitrate 为 N/A 时（例如实时流、无头文件等场景）按 0 处理，而不是抛异常
        var duration = TryParseTimeSpan(match.Groups["duration"].Value, out var value) ? value : TimeSpan.Zero;
        var bitrate = TryParseFloat(match.Groups["bitrate"].Value);

        return new FFInputMeta(duration, bitrate);
    }

    /// <summary>
    /// 如果是进度信息，则解析该日志，否则抛异常
    /// </summary>
    /// <param name="ffLog"></param>
    /// <returns></returns>
    /// <exception cref="InvalidOperationException">日志不是进度信息</exception>
    public static FFProgress ParseProgress(FfmpegLog ffLog)
    {
        ArgumentNullException.ThrowIfNull(ffLog);

        if (ffLog.Type != LogType.Progress)
        {
            throw new InvalidOperationException($"日志类型为 {ffLog.Type}，不是进度信息：{ffLog.Message}");
        }

        var message = ffLog.Message;

        var frame = TryParseInt(FramePattern().Match(message));
        var size = ParseSize(SizePattern().Match(message));
        var speed = TryParseFloat(SpeedPattern().Match(message));

        // 音频输出等场景可能没有 time=，N/A 一律按 0 处理
        var time = TryMatchTimeSpan(TimePattern(), message, out var timeValue) ? timeValue : TimeSpan.Zero;

        // elapsed 是新版 ffmpeg 才有的实际耗时；旧版没有该字段时设为0
        var elapsed = TryMatchTimeSpan(ElapsedPattern(), message, out var elapsedValue) ? elapsedValue : TimeSpan.Zero;

        return new FFProgress(frame, size, speed, time, elapsed);
    }

    /// <summary>
    /// 按日志内容判断类型：进度行 → 输入元数据行 → 错误行 → 其它。
    /// </summary>
    private static LogType Classify(string message)
    {
        if (message.Length == 0)
        {
            return LogType.Unknown;
        }

        // 进度行由多个 "key=value" 片段组成，音频输出会缺少 frame=，因此出现两个及以上进度字段即认定是进度
        var markers = 0;
        if (FramePattern().IsMatch(message)) markers++;
        if (SizePattern().IsMatch(message)) markers++;
        if (TimePattern().IsMatch(message)) markers++;
        if (SpeedPattern().IsMatch(message)) markers++;

        if (markers >= 2)
        {
            return LogType.Progress;
        }

        if (InputMetaPattern().IsMatch(message))
        {
            return LogType.InputMeta;
        }

        if (IsError(message))
        {
            return LogType.Error;
        }

        return LogType.Unknown;
    }

    /// <summary>
    /// 流/容器信息里可能出现 "not found"、"unsupported"、"unknown" 之类的词，但它们只是探测结果，不代表失败。
    /// </summary>
    private static bool IsError(string message)
    {
        if (message.StartsWith("Stream #", StringComparison.Ordinal)
            || message.StartsWith("Input #", StringComparison.Ordinal)
            || message.StartsWith("Output #", StringComparison.Ordinal)
            || message.StartsWith("Metadata:", StringComparison.Ordinal))
        {
            return false;
        }

        foreach (var keyword in ErrorKeywords)
        {
            if (message.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static int TryParseInt(Match match)
    {
        return match.Success && int.TryParse(match.Groups["value"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : 0;
    }

    private static float TryParseFloat(Match match)
    {
        return TryParseFloat(match.Success ? match.Groups["value"].Value : null);
    }

    private static float TryParseFloat(string? text)
    {
        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0f;
    }

    /// <summary>
    /// 把 ffmpeg 的体积字段换算成字节。ffmpeg 的 K 按 1024 计（新版输出 KiB，旧版输出 kB）。
    /// </summary>
    private static long ParseSize(Match match)
    {
        if (!match.Success)
        {
            return 0L;
        }

        if (!double.TryParse(match.Groups["value"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return 0L; // size=N/A
        }

        var unit = match.Groups["unit"].Value.ToUpperInvariant();
        var scale = 1d;
        if (unit.StartsWith('K')) scale = 1024d;
        else if (unit.StartsWith('M')) scale = 1024d * 1024d;
        else if (unit.StartsWith('G')) scale = 1024d * 1024d * 1024d;
        else if (unit.StartsWith('T')) scale = 1024d * 1024d * 1024d * 1024d;

        return (long)Math.Round(value * scale);
    }

    private static bool TryMatchTimeSpan(Regex pattern, string message, out TimeSpan value)
    {
        value = default;
        var match = pattern.Match(message);
        return match.Success && TryParseTimeSpan(match.Groups["value"].Value, out value);
    }

    /// <summary>
    /// 解析 "H:MM:SS.xx"、"MM:SS.xx" 形式的时间，支持负数与 N/A。
    /// </summary>
    private static bool TryParseTimeSpan(string? text, out TimeSpan value)
    {
        value = default;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var span = text.Trim();
        if (span.Equals("N/A", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var negative = span.StartsWith('-');
        if (negative)
        {
            span = span[1..];
        }

        var parts = span.Split(':');
        if (parts.Length > 3)
        {
            return false;
        }

        double seconds = 0d, minutes = 0d, hours = 0d;

        if (!double.TryParse(parts[^1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out seconds))
        {
            return false;
        }

        if (parts.Length > 1 && !double.TryParse(parts[^2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out minutes))
        {
            return false;
        }

        if (parts.Length > 2 && !double.TryParse(parts[0], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out hours))
        {
            return false;
        }

        var result = TimeSpan.FromSeconds(hours * 3600d + minutes * 60d + seconds);
        value = negative ? result.Negate() : result;
        return true;
    }
}
