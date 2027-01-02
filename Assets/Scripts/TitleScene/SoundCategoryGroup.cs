using UnityEngine;

namespace MIssionOfMercenary
{
    public class SoundCategoryGroup : MonoBehaviour
    {
        [SerializeField] SoundCategory _category = SoundCategory.Effect;

        AudioSource[] _sources;
        float[] _originalVolumes;

        private void Awake()
        {
            _sources = GetComponentsInChildren<AudioSource>(true);
            _originalVolumes = new float[_sources.Length];
            for (int i = 0; i < _sources.Length; i++)
            {
                _originalVolumes[i] = _sources[i].volume;
            }

            SoundSettings.Changed += ApplyVolume;
            ApplyVolume();
        }

        private void OnDestroy()
        {
            SoundSettings.Changed -= ApplyVolume;
        }

        private void ApplyVolume()
        {
            for (int i = 0; i < _sources.Length; i++)
            {
                if (_sources[i] != null)
                {
                    _sources[i].volume = _originalVolumes[i] * SoundSettings.GetVolume(_category);
                }
            }
        }
    }
}