using MissionOfMercenary;
using UnityEngine;

namespace MIssionOfMercenary
{
    public class DialogueTrigger : MonoBehaviour
    {
        [Header("Dialogue")]
        [SerializeField] DialoguePlayer _dialoguePlayer;
        [SerializeField] DialogueSequence _dialogueSequence ;

        [Header("Trigger Options")]
        [SerializeField] bool _triggerOnce = true;
        [UnityEngine.Serialization.FormerlySerializedAs("_activateOnCompletion")]
        [SerializeField] GameObject _activateOnStart;

        bool _hastriggered;

        public bool HasTriggered => _hastriggered;

        public void PlayDialogue()
        {
            if(_dialoguePlayer == null)
            {
                Debug.LogWarning("DialoguePlayer가 연결되지 않았습니다");
                return;
            }

            if (_dialogueSequence == null)
            {
                Debug.LogWarning("DialogueSequence가 연결되지 않았습니다");
                return;
            }

            _hastriggered = true;
            _dialoguePlayer.Play(_dialogueSequence);

            if (_activateOnStart != null && !_activateOnStart.activeSelf)
            {
                _activateOnStart.SetActive(true);
            }
        }

        public void ResetTrigger()
        {
            _hastriggered = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_triggerOnce && _hastriggered)
            {
                return;
            }

            PlayerMove player = other.GetComponentInParent<PlayerMove>();

            if (player == null)
            {
                return;
            }

            PlayDialogue();
        }
    }
}
