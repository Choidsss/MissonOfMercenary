using UnityEngine;
using UnityEngine.Localization;


namespace MIssionOfMercenary
{
    [System.Serializable]
    public class DialogueLine
    {
        [SerializeField] string _speaker;

        [SerializeField, TextArea(2, 5)] string _message;

        //[Header("Set")]
        [SerializeField] AudioClip _voiceClip;
        [SerializeField, Min(0.1f)] float _displayDuration = 3f;
        [SerializeField, Min(0f)] float _delayAfter;

        [SerializeField] LocalizedString _localizedMessage = new LocalizedString();

        public LocalizedString LocalizedMessage { get { return _localizedMessage; } }
        public string Speaker { get { return _speaker; } }
        public string Message { get { return _message; } }
        public AudioClip VoiceClip { get { return _voiceClip; } }
        public float DisplayDuration { get { return _displayDuration; } }
        public float DelayAfter { get { return _delayAfter; } }
    }
}
