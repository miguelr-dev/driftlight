using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Driftlight
{
    /// <summary>
    /// Command-line switches for builds:
    ///   -autoplay          the game plays itself (attract mode / automated playtest)
    ///   -capture &lt;folder&gt;  saves every frame as a JPG at a fixed 30 fps (for gameplay videos)
    /// Example: DRIFTLIGHT.app/Contents/MacOS/DRIFTLIGHT -autoplay -capture ~/frames
    /// </summary>
    public static class DemoMode
    {
        public static bool SaveTest => Test == "-verifySave" || Test == "-verifyResume";
        public static string Test { get; private set; }
        public static bool Recovery { get; private set; }
        public static bool Verify { get; private set; }
        public static bool Autoplay { get; private set; }
        public static bool Highlights { get; private set; }
        public static string CaptureFolder { get; private set; }
        /// <summary>-scene &lt;name&gt;: jump straight to a scene (e.g. Verdance) instead of the first one.</summary>
        public static string StartScene { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Highlights = false;
            Test = null;
            Recovery = Verify = Autoplay = false;
            CaptureFolder = null;
            StartScene = null;
            if (Application.isEditor) return;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-verifyCampaign" || args[i] == "-verifyAim" || args[i] == "-verifyEchoes" || args[i] == "-verifySave" || args[i] == "-verifyResume" ||
                    args[i] == "-verifyExplorer" || args[i] == "-verifyVeteran")
                {
                    Test = args[i];
                    Verify = Autoplay = true;
                }
                else if (args[i] == "-verifyRecovery") Recovery = Verify = Autoplay = true;
                else if (args[i] == "-autoplay") Autoplay = true;
                else if (args[i] == "-reel" && i + 1 < args.Length)
                {
                    Highlights = Verify = Autoplay = true;
                    CaptureFolder = args[++i];
                }
                else if (args[i] == "-capture" && i + 1 < args.Length) CaptureFolder = args[++i];
                else if (args[i] == "-scene" && i + 1 < args.Length) StartScene = args[++i];
            }
            // Keep automated movement representative of interactive play rather than
            // running tiny headless steps below CharacterController's movement threshold.
            if (Verify)
            {
                Time.captureDeltaTime = 1f / 60;
                UnityEngine.Random.InitState(1976);
            }
            else if (Autoplay) Application.targetFrameRate = 60;
            if (!Autoplay && !string.IsNullOrEmpty(StartScene))
                SceneManager.sceneLoaded += LoadRequestedScene;
            if (!Autoplay && CaptureFolder == null) return;

            var go = new GameObject("Demo Mode");
            Object.DontDestroyOnLoad(go);
            if (Autoplay) go.AddComponent<DemoDirector>();
            if (CaptureFolder != null) go.AddComponent<FrameCapture>().folder = CaptureFolder;
        }
        // Allow manual playtesting/resuming on a planet without enabling the autopilot.
        static void LoadRequestedScene(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= LoadRequestedScene;
            if (scene.name == StartScene) return;
            if (!Application.CanStreamedLevelBeLoaded(StartScene))
            {
                Debug.LogError($"[DRIFTLIGHT] Requested scene is not in the build: {StartScene}");
                return;
            }
            Debug.Log($"[DRIFTLIGHT] Starting manual play in {StartScene}");
            SceneManager.LoadScene(StartScene);
        }
    }
}
