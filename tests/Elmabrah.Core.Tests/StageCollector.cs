using System;
using System.Collections.Generic;

namespace Elmabrah.Core.Tests;

internal sealed class StageCollector : IProgress<ProcessingStage>
{
    public List<ProcessingStage> Stages { get; } = new List<ProcessingStage>();

    public void Report(ProcessingStage value)
    {
        Stages.Add(value);
    }
}
