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
        [SerializeField] bool _destroyAfterDialogue;
        [UnityEngine.Serialization.FormerlySerializedAs("_activateOnCompletion")]
        [SerializeField] GameObject _activateOnStart;

        bool _hasTriggered;
        bool _destroyPending;

        public bool HasTriggered => _hasTriggered;
        public DialoguePlayer Player => _dialoguePlayer;

        // 대사가 실제로 시작된 경우에만 연출을 함께 시작하도록 알린다.
        public event System.Action DialogueStarted;

        public void PlayDialogue()
        {
            if (_destroyPending || (_triggerOnce && _hasTriggered))
            {
                return;
            }

            if (_dialoguePlayer == null)
            {
                Debug.LogWarning("DialoguePlayer가 연결되지 않았습니다");
                return;
            }

            if (_dialogueSequence == null)
            {
                Debug.LogWarning("DialogueSequence가 연결되지 않았습니다");
                return;
            }

            _hasTriggered = true;
            if (_destroyAfterDialogue)
            {
                _dialoguePlayer.Play(_dialogueSequence, ScheduleDestruction);
            }
            else
            {
                _dialoguePlayer.Play(_dialogueSequence);
            }

            if (_activateOnStart != null && !_activateOnStart.activeSelf)
            {
                _activateOnStart.SetActive(true);
            }

            DialogueStarted?.Invoke();
        }

        // 저장 지점에서 이어 할 때 대사와 연출을 다시 재생한다.
        public void ReplayDialogue()
        {
            _hasTriggered = false;
            PlayDialogue();
        }

        void ScheduleDestruction()
        {
            if (this == null || _destroyPending)
            {
                return;
            }

            _destroyPending = true;
            Destroy(gameObject, 2f);
        }

        public void RestoreVisited()
        {
            _hasTriggered = true;
            if (_activateOnStart != null) _activateOnStart.SetActive(true);
        }

        public void ResetTrigger()
        {
            _hasTriggered = false;
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerMove player = other.GetComponentInParent<PlayerMove>();

            if (player == null)
            {
                return;
            }

            bool firstVisit = !_hasTriggered;
            PlayDialogue();
            if (firstVisit && _hasTriggered && player.TryGetComponent(out PlayerDeathSequence respawn))
            {
                respawn.RecordCheckpoint(this);
            }
        }
    }
}
