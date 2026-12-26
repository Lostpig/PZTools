using Microsoft.Extensions.DependencyInjection;
using PZ.FFmpegTool.Common;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Service;
using System.Diagnostics;
using System.Reactive.Subjects;
using System.Text;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class TaskContext : IDisposable
{
    private readonly LogService Logger;
    public Tables.FfMpegTask Task { get; }
    public long Size => IsCompleted ? Task.OutputSize : Progress?.Size ?? 0;
    public string SizeText => Size > 0 ? $"{Size / 1024.0 / 1024.0:f1} MB" : "0 MB";
    public double ExpectSize => ProgressPercent > 0 ? Size / ProgressPercent : 0;
    public string ExpectSizeText => ExpectSize > 0 ? $"{ExpectSize / 1024.0 / 1024.0:f1} MB" : "0 MB";
    public bool IsCompleted => Task.Status == Tables.TaskStatus.Completed;
    public bool IsRunning => Task.Status == Tables.TaskStatus.Running;
    public bool IsStopped => Task.Status == Tables.TaskStatus.Completed || Task.Status == Tables.TaskStatus.Stop || Task.Status == Tables.TaskStatus.Failed;
    public DateTime StartTime { get; private set; } = DateTime.MinValue;

    private Subject<System.Reactive.Unit> Changer { get; } = new();
    public IObservable<System.Reactive.Unit> Changed => Changer;

    public FFInputMeta? InputMeta { get; private set; }
    public FFProgress? Progress { get; private set; }
    public double ProgressPercent
    {
        get
        {
            if (IsCompleted) return 1;
            if (InputMeta is not null && Progress is not null)
            {
                return Progress.Time / InputMeta.Duration;
            }
            return 0;
        }
    }
    public float Speed => Progress?.Speed ?? 0;
    public TimeSpan Elapsed
    {
        get
        {
            if (IsRunning) return DateTime.Now - StartTime;
            if (IsCompleted) return Task.Elapsed;
            return TimeSpan.Zero;
        }
    }

    public TaskContext(Tables.FfMpegTask task)
    {
        Task = task;
        var sp = ApplicationContext.Current.GetInstance<IServiceProvider>();
        Logger = sp.GetRequiredService<LogService>();
    }

    private Process? FfMpegProcess;
    private object Lock { get; } = new();
    private bool CancelFlag { get; set; } = false;
    public void Ready()
    {
        if (Task.Status == Tables.TaskStatus.Stop)
        {
            lock (Lock)
            {
                Task.Status = Tables.TaskStatus.Pending;
            }
        }
    }
    public async Task Start(string ffPath)
    {
        if (Task.Status == Tables.TaskStatus.Pending)
        {
            lock (Lock)
            {
                Task.Status = Tables.TaskStatus.Running;
                CancelFlag = false;
                StartTime = DateTime.Now;
            }
            await Excute(ffPath);
        }
    }
    public void Stop()
    {
        if (Task.Status == Tables.TaskStatus.Pending)
        {
            Task.Status = Tables.TaskStatus.Stop;
            return;
        }

        if (Task.Status == Tables.TaskStatus.Running)
        {
            if (FfMpegProcess is not null && !FfMpegProcess.HasExited)
            {
                FfMpegProcess.Kill(true);
                lock (Lock)
                {
                    CancelFlag = true;
                }
            }
        }
    }
    public void FireUpdate()
    {
        Changer.OnNext(default);
    }

    private void Failed(string errMsg)
    {
        lock (Lock)
        {
            Task.Status = CancelFlag ? Tables.TaskStatus.Stop : Tables.TaskStatus.Failed;
        }

        string errLog = string.Join(Environment.NewLine, ErrorLogCache ?? []);
        Task.Log = errMsg + Environment.NewLine + errLog;
        Logger.Log("ffmpeg task error, source: " + Task.Input);
        Logger.Log(errLog);
    }
    private void Complete()
    {
        FileInfo input = new(Task.Input);
        FileInfo output = new(Task.Output);

        lock (Lock)
        {
            Task.InputSize = input.Length;
            Task.OutputSize = output.Length;
            Task.Status = Tables.TaskStatus.Completed;
            Task.Elapsed = DateTime.Now - StartTime;
            Task.Duration = InputMeta?.Duration ?? TimeSpan.Zero;
        }
    }
    private async Task Excute(string ffPath)
    {
        DisposeProcess();
        FfMpegProcess = new Process();
        FfMpegProcess.StartInfo.FileName = ffPath;
        // FfMpegProcess.StartInfo.WorkingDirectory = "";
        FfMpegProcess.StartInfo.Arguments = GetExcuteCommand();
        FfMpegProcess.StartInfo.UseShellExecute = false;
        FfMpegProcess.StartInfo.RedirectStandardOutput = true;
        FfMpegProcess.StartInfo.RedirectStandardError = true;
        FfMpegProcess.StartInfo.StandardOutputEncoding = Encoding.UTF8;
        FfMpegProcess.StartInfo.StandardErrorEncoding = Encoding.UTF8;
        FfMpegProcess.StartInfo.RedirectStandardInput = true;
        FfMpegProcess.StartInfo.StandardInputEncoding = Encoding.UTF8;
        FfMpegProcess.StartInfo.CreateNoWindow = true;
#if DEBUG
        FfMpegProcess.StartInfo.CreateNoWindow = false;
#endif

        FfMpegProcess.OutputDataReceived += OutputDataReceived;
        FfMpegProcess.ErrorDataReceived += OutputDataReceived;

        try
        {
            FfMpegProcess.Start();

            FfMpegProcess.BeginOutputReadLine();
            FfMpegProcess.BeginErrorReadLine();

            await FfMpegProcess.WaitForExitAsync().ConfigureAwait(false);
            if (FfMpegProcess.ExitCode == 0)
            {
                Complete();
            }
            else
            {
                Failed($"Process exited with code {FfMpegProcess.ExitCode}");
            }
        }
        catch (Exception ex)
        {
            Failed(ex.Message);
        }
        finally
        {
            DisposeProcess();
            FireUpdate();
        }
    }
    private string GetExcuteCommand()
    {
        return FfmpegCommand.FormatCommand(Task.Command, Task.Input, Task.Output);
    }

    private List<string>? ErrorLogCache = null;
    private void OutputDataReceived(object sender, DataReceivedEventArgs e)
    {
        if (!string.IsNullOrEmpty(e.Data))
        {
            var log = FfmpegLogParser.ParseLog(e.Data);
            if (log.Type == LogType.InputMeta)
            {
                InputMeta = FfmpegLogParser.ParseInputMeta(log);
            }
            else if (log.Type == LogType.Progress)
            {
                Progress = FfmpegLogParser.ParseProgress(log);
            }
            else if (log.Type == LogType.Error)
            {
                // Logger.Log("ffmpeg task error, source: " + Task.Input);
                // Logger.Log(log.Message);
                ErrorLogCache ??= [];
                ErrorLogCache.Add(log.Message);
            }
        }
    }

    private void DisposeProcess()
    {
        if (FfMpegProcess is not null)
        {
            try
            {
                if (!FfMpegProcess.HasExited) FfMpegProcess.Kill(true);

                FfMpegProcess.Dispose();
                FfMpegProcess = null;
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
        }
    }
    public void Dispose()
    {
        DisposeProcess();
    }
}
