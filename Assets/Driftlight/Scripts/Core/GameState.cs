using System;
using UnityEngine;

namespace Driftlight
{
    public static class GameState
    {
        public const int Planets = 4, Waves = 3, TotalWaves = Planets * Waves;
        public static readonly string[] Names = { "VERDANCE", "GLACIUS", "CINDER", "TEMPEST" };
        public static readonly string[] Sites = { "Relay belt", "Ice rings", "Orbital foundry", "Storm gates" };
        public static int Fighters(int waveIndex) => 2 + waveIndex / Waves + waveIndex % Waves;
        public static int ClearedKills(int waves)
        {
            int count = 0;
            for (int i = 0; i < waves; i++) count += Fighters(i);
            return count;
        }

        [Serializable]
        public class Run
        {
            public int version = 1;
            public int cleared, shots, hits, kills, retries;
            public float seconds;
            public int Sector => Mathf.Min(cleared / Waves, Planets - 1);
            public int Wave => cleared % Waves;
            public int Accuracy => shots == 0 ? 0 : Mathf.RoundToInt(100f * hits / shots);
            public int Score => Mathf.Max(0, kills * 200 + Accuracy * 25 - retries * 100);
        }

        public static Run Current { get; private set; } = new Run();
        public static bool Started { get; private set; }
        static string snapshot;
        // Separate slots keep both the previous campaign and manual progress safe during tests.
        static string Key => DemoMode.SaveTest ? "Driftlight.SortieTest.v1" : "Driftlight.Sortie.v1";
        static bool Persistent => DemoMode.SaveTest || !DemoMode.Autoplay;

        public static Run ReadSave()
        {
            if (!Persistent || !PlayerPrefs.HasKey(Key)) return null;
            try
            {
                var run = JsonUtility.FromJson<Run>(PlayerPrefs.GetString(Key));
                return run != null && run.version == 1 && run.cleared >= 0 && run.cleared < TotalWaves
                    && run.kills == ClearedKills(run.cleared) && run.seconds >= 0 && run.shots >= run.hits
                    && run.hits >= 0 && run.retries >= 0 ? run : null;
            }
            catch (ArgumentException) { return null; }
        }

        public static void ClearSave()
        {
            if (!Persistent) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static void Begin(Run run)
        {
            Current = run;
            Started = true;
            Save();
        }

        static void Save()
        {
            snapshot = JsonUtility.ToJson(Current);
            if (!Persistent) return;
            if (Current.cleared == TotalWaves) PlayerPrefs.DeleteKey(Key);
            else PlayerPrefs.SetString(Key, snapshot);
            PlayerPrefs.Save();
        }

        public static void ClearWave()
        {
            if (Current.cleared >= TotalWaves || Current.kills != ClearedKills(Current.cleared + 1))
                throw new InvalidOperationException("Cannot advance before the entire squadron is down.");
            Current.cleared++;
            Save();
        }

        public static void Retry()
        {
            float time = Current.seconds;
            Current = JsonUtility.FromJson<Run>(snapshot);
            Current.seconds = time;
            Current.retries++;
            Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ReturnToMenu()
        {
            Started = false;
            Current = new Run();
            snapshot = null;
        }
    }
}
