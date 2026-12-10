using PZ.RxAvalonia.DataValidations;
using LD = PZ.Localization.TaskQueue;

namespace PZ.FFmpegTool.Modules.TaskQueue;

internal sealed class FileExistsValidtion : ValidationBase, IDataValidation<string?>
{
    public string ErrorMessage => LD.MSG_FileNotExists;

    public bool IsValid(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return File.Exists(value);
        }

        return false;
    }
}
