namespace PZ.FFmpegTool.Modules.Shared;

internal class NotFoundPage : PZPage
{
    protected override Control Build()
    {
        return PzText("Not Found!");
    }
}
