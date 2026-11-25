using System;
using System.Collections.Generic;
using System.Text;

namespace PZ.Tools.Modules.Shared;

internal class NotFoundPage : ComponentBase
{
    protected override Control Build()
    {
        return PzText("Not Found!");
    }
}
