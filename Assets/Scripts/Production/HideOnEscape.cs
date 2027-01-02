using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    [RequireComponent(typeof(DialogueTrigger))]
    public class HideOnEscape : MonoBehaviour
    {
        [SerializeField] List<GameObject> _targets = new List<GameObject>();

        DialogueTrigger _startTrigger;

        private void Awake()
        {
            _startTrigger = GetComponent<DialogueTrigger>();
        }

        private void OnEnable()
        {
            _startTrigger.DialogueStarted += HideTargets;
        }

        private void OnDisable()
        {
            _startTrigger.DialogueStarted -= HideTargets;
        }

        private IEnumerator Start()
        {
            yield return null;

            if (_startTrigger.HasTriggered)
            {
                HideTargets();
            }
        }

        private void HideTargets()
        {
            foreach (GameObject target in _targets)
            {
                if (target != null)
                {
                    target.SetActive(false);
                }
            }
        }
    }
}