namespace PZ.Tools.Modules.Shared;

internal class NotFoundPage : ComponentBase
{
    protected override Control Build()
    {
        return PzText("Not Found!");
    }
}
