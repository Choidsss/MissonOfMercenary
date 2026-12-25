using System;
using UnityEngine;

namespace MIssionOfMercenary
{
    public interface IMission
    {
        string Description { get; }
        string ProgressText { get; }

        int CurrentCount { get; }
        int TargetCount { get; }

        bool IsComplete { get; }

        event Action Changed;
    }
}
