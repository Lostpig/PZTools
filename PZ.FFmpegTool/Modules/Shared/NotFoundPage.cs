namespace PZ.FFmpegTool.Modules.Shared;

internal class NotFoundPage : ComponentBase
{
    protected override Control Build()
    {
        return PzText("Not Found!");
    }
}
