using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    [CreateAssetMenu(fileName = "DialogueSequence", menuName = "Dialogue/Sequence")]
    public class DialogueSequence : ScriptableObject
    {
        [SerializeField] List<DialogueLine> _lines = new List<DialogueLine>();

        public IReadOnlyList<DialogueLine> Lines { get { return _lines; } }
    }
}
