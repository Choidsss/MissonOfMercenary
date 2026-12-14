using UnityEngine;
using TMPro;
using System.Collections;

namespace MIssionOfMercenary
{
    public class DialogueUI : MonoBehaviour
    {
        [Header("Dialogue Player")]
        [SerializeField] DialoguePlayer _dialoguePlayer;

        [Header("Dialogue UI")]
        [SerializeField] GameObject _dialoguePanel;
        //[SerializeField] TextMeshProUGUI _speakerText;
        //[SerializeField] TextMeshProUGUI _messageText;
        [SerializeField] RectTransform _dialogueContent;
        [SerializeField] DialogueEntryUI _entryPrefab;

        [Header("Animation Options")]
        [SerializeField] float _fadeInDuration = 0.25f;
        [SerializeField] float _moveDistance = 100f;
        [SerializeField] float _fadeOutDuration = 0.5f;

        DialogueEntryUI _currentEntry;
        Coroutine _hideRoutine;

        private void Awake()
        {
            HideDialogue();
        }

        private void OnEnable()
        {
            if (_dialoguePlayer == null)
            {
                return;
            }

            _dialoguePlayer.LineStarted += HandleLineStared;
            _dialoguePlayer.DialogueStopped += HandleDialogueStopped;
            //_dialoguePlayer.LineEnded += HandleLineEnded;
            _dialoguePlayer.DialogueCompleted += HandleDialogueCompleted;
        }

        private void OnDisable()
        {
            if (_dialoguePlayer == null)
            {
                return;
            }

            _dialoguePlayer.LineStarted -= HandleLineStared;
            _dialoguePlayer.DialogueStopped -= HandleDialogueStopped;
            //_dialoguePlayer.LineEnded -= HandleLineEnded;
            _dialoguePlayer.DialogueCompleted -= HandleDialogueCompleted;
        }

        // *** Remove all old entries immediately when a dialogue is interrupted.
        void HandleDialogueStopped()
        {
            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }

            if (_dialogueContent != null)
            {
                DialogueEntryUI[] entries = _dialogueContent.GetComponentsInChildren<DialogueEntryUI>(true);
                foreach (DialogueEntryUI entry in entries)
                {
                    entry.gameObject.SetActive(false);
                    Destroy(entry.gameObject);
                }
            }

            _currentEntry = null;
            HideDialogue();
        }
        void HandleLineStared(DialogueLine line)
        {
            if (line == null || _entryPrefab == null || _dialogueContent == null || _dialoguePanel == null)
            {
                Debug.LogWarning("DialogueUI의 설정을 확인하세요.");
                return;
            }

            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }

            _dialoguePanel.SetActive(true);

            if (_currentEntry != null)
            {
                _currentEntry.MoveUpAndFadeOut(_moveDistance, _fadeOutDuration);
            }

            _currentEntry = Instantiate(_entryPrefab, _dialogueContent);
            _currentEntry.Initialize(line, _fadeInDuration);
        }


        void HandleDialogueCompleted()
        {
            //HideDialogue();

            if(_currentEntry != null)
            {
                _currentEntry.MoveUpAndFadeOut(_moveDistance, _fadeOutDuration);

                _currentEntry = null;
            }

            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
            }
        }

        void HideDialogue()
        {
            if (_dialoguePanel != null)
            {
                _dialoguePanel .SetActive(false);
            }
        }
        void HandleLineEnded(DialogueLine line)
        {
            HideDialogue();
        }

        IEnumerator HidePanelRoutine()
        {
            yield return new WaitForSeconds(Mathf.Max(0.01f, _fadeOutDuration));

            _dialoguePanel.SetActive(false);
            _hideRoutine = null;
        }
    }
}
