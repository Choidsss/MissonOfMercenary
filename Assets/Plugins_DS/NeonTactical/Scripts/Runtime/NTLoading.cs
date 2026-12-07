using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NeonTactical
{
    /// <summary>
    /// Loading screen driver. The demo fakes progress over a few seconds; for a real game call
    /// SetProgress from your AsyncOperation (SceneManager.LoadSceneAsync) and Complete when done.
    /// </summary>
    [AddComponentMenu("Neon Tactical/NT Loading")]
    public class NTLoading : MonoBehaviour
    {
        public Image bar;
        public Text percent;
        public Text status;
        public Text tip;
        [TextArea] public string[] tips = new string[0];
        public string[] statuses = { "STREAMING DISTRICT GEOMETRY", "WARMING SHADERS", "SYNCING CREW", "LINKING NETRUNNER UPLINK" };
        [Tooltip("Seconds the demo takes to 'load'. 0 = wait for SetProgress/Complete.")]
        public float fakeDuration = 3.2f;
        public float tipInterval = 2.4f;

        Action onDone;
        float shown, target;
        int tipIndex;

        public void Begin(Action done)
        {
            onDone = done;
            shown = target = 0f;
            tipIndex = tips != null && tips.Length > 0 ? UnityEngine.Random.Range(0, tips.Length) : 0;
            StopAllCoroutines();
            Apply();
            if (fakeDuration > 0f) StartCoroutine(Fake());
            StartCoroutine(Tips());
        }

        public void SetProgress(float p) { target = Mathf.Clamp01(p); }

        public void Complete()
        {
            var d = onDone;
            onDone = null;
            StopAllCoroutines();
            if (d != null) d();
        }

        IEnumerator Fake()
        {
            float t = 0f;
            while (t < fakeDuration)
            {
                t += Time.unscaledDeltaTime;
                // Uneven steps read as real loading: fast start, a stall, then a finish.
                float x = t / fakeDuration;
                target = Mathf.Clamp01(x < 0.4f ? x * 1.4f : x < 0.7f ? 0.56f + (x - 0.4f) * 0.4f : 0.68f + (x - 0.7f) * 1.07f);
                yield return null;
            }
            target = 1f;
            yield return new WaitForSecondsRealtime(0.35f);
            Complete();
        }

        IEnumerator Tips()
        {
            while (true)
            {
                if (tip != null && tips != null && tips.Length > 0) tip.text = tips[tipIndex % tips.Length];
                tipIndex++;
                yield return new WaitForSecondsRealtime(tipInterval);
            }
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.5f);
            Apply();
        }

        void Apply()
        {
            if (bar != null) bar.fillAmount = shown;
            if (percent != null) percent.text = Mathf.RoundToInt(shown * 100f) + "%";
            if (status != null && statuses != null && statuses.Length > 0)
                status.text = statuses[Mathf.Min(statuses.Length - 1, (int)(shown * statuses.Length))];
        }
    }
}
