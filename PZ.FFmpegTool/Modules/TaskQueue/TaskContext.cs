using Avalonia.Logging;
using Microsoft.Extensions.DependencyInjection;
using PZ.FFmpegTool.Common;
using PZ.RxAvalonia.Shared;
using PZ.RxAvalonia.Shared.Service;
using System.Diagnostics;
using System.Reactive.Subjects;
using System.Text;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class TaskContext(Tables.FfMpegTask task)
{
    public LogService Logger = ApplicationContext.Current.GetInstance<ServiceProvider>().GetRequiredService<LogService>();
    public object Lock { get; } = new();
    public Tables.FfMpegTask Task { get; } = task;
    public long Size { get; private set; } = 0;
    public string SizeText => Size > 0 ? $"{Size / 1024.0 / 1024.0:f1} MB" : "0 MB";
    public bool IsCompleted => Task.Status == Tables.TaskStatus.Completed;
    public bool IsRunning => Task.Status == Tables.TaskStatus.Running;
    public bool IsStopped => Task.Status == Tables.TaskStatus.Completed || Task.Status == Tables.TaskStatus.Stop || Task.Status == Tables.TaskStatus.Failed;
    public int ProcessId { get; private set; } = 0;
    public DateTime StartTime { get; private set; } = DateTime.MinValue;

    private Subject<System.Reactive.Unit> Changer { get; } = new();
    public IObservable<System.Reactive.Unit> Changed => Changer;

    public FFInputMeta? InputMeta { get; private set; }
    public FFProgress? Progress { get; private set; }
    public double ProgressPercent
    {
        get
        {
            if (InputMeta is not null && Progress is not null)
            {
                return Progress.Time / InputMeta.Duration;
            }
            return 0;
        }
    }
    public float Speed => Progress?.Speed ?? 0;
    public void SetInputMeta(FFInputMeta inputMeta)
    {
        InputMeta = inputMeta;
    }
    public void SetProgress(FFProgress progress)
    {
        Progress = progress;
    }

    private bool CancelFlag { get; set; } = false;
    public void Ready()
    {
        if (Task.Status == Tables.TaskStatus.Stop)
        {
            lock (Lock)
            {
                Task.Status = Tables.TaskStatus.Pending;
            }
            Update();
        }
    }
    public async Task Start()
    {
        if (Task.Status == Tables.TaskStatus.Pending)
        {
            lock (Lock)
            {
                Task.Status = Tables.TaskStatus.Running;
                CancelFlag = false;
            }
            Update();
            await Excute();
        }
    }
    public void Stop()
    {
        if (Task.Status == Tables.TaskStatus.Running || Task.Status == Tables.TaskStatus.Pending)
        {
            lock (Lock)
            {
                Task.Status = Tables.TaskStatus.Stop;
                CancelFlag = true;
            }

        }

        if (ProcessId > 0)
        {
            try
            {
                var p = Process.GetProcessById(ProcessId);
                if (p is not null && !p.HasExited) p.Kill(true);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
            }
        }

        Update();
    }

    private void Update()
    {
        Changer.OnNext(System.Reactive.Unit.Default);
    }
    private void Failed(string errMsg)
    {
        if (!CancelFlag)
        {
            lock (Lock)
            {
                Task.Status = Tables.TaskStatus.Failed;
                ProcessId = 0;
            }
        }

        Task.Log = errMsg;
        Update();
    }
    private void Complete()
    {
        lock (Lock)
        {
            Task.Status = Tables.TaskStatus.Completed;
            Task.Elapsed = StartTime - DateTime.Now;
            ProcessId = 0;
        }
        Update();
    }
    public async Task Excute()
    {
        var process = new System.Diagnostics.Process();
        process.StartInfo.FileName = "ffmpeg";
        process.StartInfo.WorkingDirectory = "";
        process.StartInfo.Arguments = Task.Command;
        process.StartInfo.UseShellExecute = false;
        process.StartInfo.RedirectStandardOutput = true;
        process.StartInfo.RedirectStandardError = true;
        process.StartInfo.StandardOutputEncoding = Encoding.UTF8;
        process.StartInfo.StandardErrorEncoding = Encoding.UTF8;
        process.StartInfo.RedirectStandardInput = true;
        process.StartInfo.StandardInputEncoding = Encoding.UTF8;
        process.StartInfo.CreateNoWindow = true;

        process.OutputDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                var log = FfmpegLogParser.ParseLog(e.Data);
                if (log.Type == LogType.InputMeta)
                {
                    var im = FfmpegLogParser.ParseInputMeta(log);
                    SetInputMeta(im);
                }
                else if (log.Type == LogType.Progress)
                {
                    var progress = FfmpegLogParser.ParseProgress(log);
                    SetProgress(progress);
                }
                else if (log.Type == LogType.Error)
                {
                    Logger.Log("ffmpeg task error, source: " + Task.Source);
                    Logger.Log(log.Message);
                }
                Update();
            }
        };
        process.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                Logger.Log("ffmpeg task error, source: " + Task.Source);
                Logger.Log(e.Data);
                Update();
            }
        };

        try
        {
            process.Start();
            ProcessId = process.Id;
            StartTime = DateTime.Now;

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync().ConfigureAwait(false);
            if (process.ExitCode == 0)
            {
                Complete();
            }
            else
            {
                Failed($"Process exited with code {process.ExitCode}");
            }
        }
        catch (Exception ex)
        {
            Failed(ex.Message);
        }
        finally
        {
            process.Close();
        }
    }
}
