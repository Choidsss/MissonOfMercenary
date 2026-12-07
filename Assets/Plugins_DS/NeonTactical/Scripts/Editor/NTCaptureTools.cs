using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonTactical.EditorTools
{
    /// <summary>Screenshot and frame-sequence capture of the Game view, for store pages and trailers.</summary>
    public static class NTCaptureTools
    {
        static string CaptureDir
        {
            get
            {
                var d = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Captures");
                Directory.CreateDirectory(d);
                return d;
            }
        }

        [MenuItem("Tools/Neon Tactical/Capture/Screenshot (Game view)")]
        public static void Screenshot()
        {
            var path = Path.Combine(CaptureDir, "shot_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff") + ".png");
            ScreenCapture.CaptureScreenshot(path, 1);
            Debug.Log("Neon Tactical: screenshot queued -> " + path + (EditorApplication.isPlaying ? "" : " (Game view must be visible)"));
        }

        [MenuItem("Tools/Neon Tactical/Capture/Start Recording Frames", false, 20)]
        public static void StartRecording()
        {
            var go = new GameObject("NT_FrameRecorder");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<NTFrameRecorder>();
        }

        [MenuItem("Tools/Neon Tactical/Capture/Start Recording Frames", true)]
        static bool CanStart() { return EditorApplication.isPlaying && Object.FindFirstObjectByType<NTFrameRecorder>() == null; }

        [MenuItem("Tools/Neon Tactical/Capture/Stop Recording Frames", false, 21)]
        public static void StopRecording()
        {
            var r = Object.FindFirstObjectByType<NTFrameRecorder>();
            if (r != null) Object.Destroy(r.gameObject);
        }

        [MenuItem("Tools/Neon Tactical/Capture/Stop Recording Frames", true)]
        static bool CanStop() { return EditorApplication.isPlaying && Object.FindFirstObjectByType<NTFrameRecorder>() != null; }
    }
}
