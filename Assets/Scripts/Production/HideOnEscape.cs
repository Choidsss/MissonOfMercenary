using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    // 탈출이 시작되면 더 이상 보이지 않는 오브젝트를 꺼서 프레임을 아낀다.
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

        // 탈출 도중의 저장에서 이어 하면 대사가 다시 나오지 않으므로 여기서 끈다.
        private IEnumerator Start()
        {
            // 저장된 진행 상태가 모두 복원될 때까지 기다린다.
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