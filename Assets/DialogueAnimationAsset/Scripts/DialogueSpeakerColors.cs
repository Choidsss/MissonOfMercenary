using System;
using System.Collections.Generic;
using UnityEngine;

namespace MIssionOfMercenary
{
    [CreateAssetMenu(fileName = "DialogueSpeakerColors", menuName = "Dialogue/Speaker Colors")]
    public class DialogueSpeakerColors : ScriptableObject
    {
        [Serializable]
        private class SpeakerColor
        {
            [SerializeField] string _speakerName;
            [SerializeField] Color _color = Color.white;

            public string SpeakerName { get { return _speakerName; } } 
            public Color Color { get { return _color; } }
            
        }

        [SerializeField] Color _defaultColor = Color.white;
        [SerializeField] List<SpeakerColor> _speakers = new List<SpeakerColor>();

        // *** 화자 이름을 비교하고, 등록되지 않은 경우 기본 색상을 반환한다.
        // 앞뒤 공백과 영문 대소문자는 무시한다.
        public Color GetColor(string speakerName)
        {
            if (string.IsNullOrWhiteSpace(speakerName) || _speakers == null)
            {
                return _defaultColor;
            }

            string name = speakerName.Trim();
            foreach (SpeakerColor speaker in _speakers)
            {
                if (speaker != null && !string.IsNullOrWhiteSpace(speaker.SpeakerName) &&
                    string.Equals(speaker.SpeakerName.Trim(), name, StringComparison.OrdinalIgnoreCase))
                {
                    return speaker.Color;
                }
            }

            return _defaultColor;
        }
    }
}
