using UnityEngine;

namespace Driftlight
{
    // Mute the Unity master output before the first scene can play audio.
    // Each launch starts quiet, including tests and recordings.
    public static class GameAudio
    {
        public static bool Muted => AudioListener.volume == 0f;
        public static string Label => Muted ? "SOUND   OFF     [V]" : "SOUND   ON     [V]";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void StartMuted()
        {
            AudioListener.volume = 0f;
            Debug.Log($"[AUDIO] Master volume {AudioListener.volume}");
        }

        public static void Toggle()
        {
            if (!DemoMode.Autoplay) AudioListener.volume = Muted ? 1f : 0f;
        }
    }
}
