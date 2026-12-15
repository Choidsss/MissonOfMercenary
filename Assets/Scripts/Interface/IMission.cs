using System;
using UnityEngine;

namespace MIssionOfMercenary
{
    public interface IMission
    {
        string Description { get; }
        string ProgressText { get; }
        bool IsComplete { get; }

        event Action Changed;
    }
}
