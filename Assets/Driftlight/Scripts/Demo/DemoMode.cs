using System;
using UnityEngine;

namespace Driftlight
{
    public static class DemoMode
    {
        public static bool Autoplay { get; private set; }
        public static bool Verify { get; private set; }
        public static bool SaveTest => Test == "-verifySave" || Test == "-verifyResume";
        public static string Test { get; private set; }
        public static string CaptureFolder { get; private set; }
        public static bool Highlights { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            Test = CaptureFolder = null;
            Highlights = Autoplay = Verify = false;
            if (Application.isEditor) return;
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-verifyCampaign" || args[i] == "-verifyRecovery" || args[i] == "-verifySave"
                    || args[i] == "-verifyResume" || args[i] == "-verifyAim") Test = args[i];
                else if (args[i] == "-autoplay") Autoplay = true;
                else if (args[i] == "-capture" && i+1 < args.Length) CaptureFolder = args[++i];
                else if (args[i] == "-reel" && i+1 < args.Length) { Highlights = true; Test = "-verifyCampaign"; CaptureFolder = args[++i]; }
            }
            if (Test != null)
            {
                Autoplay = Verify = true;
                Time.captureDeltaTime = 1f/60;
                UnityEngine.Random.InitState(1976);
            }
            if (!Autoplay && CaptureFolder == null) return;
            var go = new GameObject("Flight test");
            UnityEngine.Object.DontDestroyOnLoad(go);
            if (Autoplay) go.AddComponent<DemoDirector>();
            if (CaptureFolder!=null) go.AddComponent<FrameCapture>().folder = CaptureFolder;
        }
    }
}
