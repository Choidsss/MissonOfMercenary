using System.Collections;
using System.IO;
using UnityEngine;

namespace NeonTactical
{
    /// <summary>
    /// Records the Game view as a numbered JPG sequence at a fixed frame rate, for trailers and GIFs.
    /// Start and stop it from Tools > Neon Tactical > Capture (Play mode). Frames go to
    /// &lt;project&gt;/Captures/rec_&lt;time&gt;/. Game time is locked to the capture rate, so the
    /// recording plays back smoothly even if the editor can't keep up in real time.
    /// </summary>
    [AddComponentMenu("")]
    public class NTFrameRecorder : MonoBehaviour
    {
        public int frameRate = 30;
        public int width = 1280;
        public int height = 720;
        [Range(50, 100)] public int quality = 92;

        public string Folder { get; private set; }
        public int Frames { get; private set; }

        RenderTexture rt;
        Texture2D readback;
        int oldCaptureRate;

        void OnEnable()
        {
            Folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures", "rec_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.CreateDirectory(Folder);
            // Linear read/write: the captured texture already holds display-ready (sRGB) bytes, so no second conversion.
            rt = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            readback = new Texture2D(width, height, TextureFormat.RGB24, false);
            oldCaptureRate = Time.captureFramerate;
            Time.captureFramerate = frameRate;
            Frames = 0;
            StartCoroutine(Loop());
        }

        void OnDisable()
        {
            Time.captureFramerate = oldCaptureRate;
            if (rt != null) { rt.Release(); Destroy(rt); }
            if (readback != null) Destroy(readback);
            Debug.Log("Neon Tactical: recorded " + Frames + " frames to " + Folder);
        }

        IEnumerator Loop()
        {
            var eof = new WaitForEndOfFrame();
            while (enabled)
            {
                yield return eof;
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                Graphics.Blit(shot, rt);
                Destroy(shot);
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                readback.Apply(false);
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(Folder, "frame_" + Frames.ToString("D5") + ".jpg"), readback.EncodeToJPG(quality));
                Frames++;
            }
        }
    }
}
