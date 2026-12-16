using System;
using UnityEngine;

namespace Driftlight
{
    /// <summary>Checkpoint snapshots contain values only, never references into an unloaded scene.</summary>
    public static class GameState
    {
        public const int TotalFragments = 3;
        public const int UpgradeCost = 40;
        public enum Upgrade { Shields, Blasters, Boost }
        public enum Mode { Explorer, Standard, Veteran }
        public enum Frame { Courier, Kestrel, Atlas }
        public enum Paint { Glacier, Solar, Orchid }

        [Serializable]
        public class Run
        {
            public int version = 1;
            public string level = "Space";
            public Mode mode = Mode.Standard;
            public Frame frame;
            public Paint paint;
            public int[] ranks = new int[3];
            public int salvage, fragments, wave, pad, tuned, caches;
            public int shots, hits, kills, retries;
            public float seconds;
            public int Finds => (caches & 1) + ((caches >> 1) & 1) + ((caches >> 2) & 1) + ((caches >> 3) & 1);
            public int Accuracy => shots == 0 ? 0 : Mathf.RoundToInt(100f * hits / shots);
            public int Score => Mathf.Max(0, 3000 + kills * 200 + Finds * 500 + Accuracy * 20 - retries * 150);
            public string Rank => Score >= 8000 ? "S" : Score >= 6750 ? "A" : Score >= 5500 ? "B" : "C";
        }

        public static Run Current { get; private set; } = new Run();
        public static int Salvage => Current.salvage;
        public static int FragmentsFound => Current.fragments;
        public static int Rank(Upgrade type) => Current.ranks[(int)type];
        public static bool Started { get; private set; }
        public static event Action Changed;
        static string snapshot;
        static bool resuming;
        static string Key => DemoMode.SaveTest ? "Driftlight.Playtest.v1" : "Driftlight.Checkpoint.v1";
        static bool Persistent => DemoMode.SaveTest || (!DemoMode.Autoplay && string.IsNullOrEmpty(DemoMode.StartScene));

        public static Run ReadSave()
        {
            if (!Persistent || !PlayerPrefs.HasKey(Key)) return null;
            try
            {
                Run run = JsonUtility.FromJson<Run>(PlayerPrefs.GetString(Key));
                if (run == null || run.version != 1 || run.ranks?.Length != 3 ||
                    run.tuned < 0 || run.tuned > 3 || run.wave < 0 || run.wave > 3 ||
                    run.pad < 0 || run.pad > 30 || run.salvage < 0 ||
                    (uint)run.frame > 2 || (uint)run.mode > 2 || (uint)run.paint > 2) return null;
                int expected = run.level == "Space" || run.level == "Verdance" ? 0 :
                    run.level == "Cinder" ? 1 : run.level == "Source" ? 2 : -1;
                return expected >= 0 && run.fragments == expected ? run : null;
            }
            catch (ArgumentException) { return null; }
        }

        public static void Save()
        {
            if (!Started || FragmentsFound == TotalFragments) return;
            snapshot = JsonUtility.ToJson(Current);
            if (Persistent)
            {
                PlayerPrefs.SetString(Key, snapshot);
                PlayerPrefs.Save();
            }
        }

        public static void Complete()
        {
            if (!Persistent) return;
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        public static void Begin(Run run, bool resume = false)
        {
            Current = run;
            Started = true;
            resuming = resume;
            Save();
            Changed?.Invoke();
        }

        public static void EnterLevel(string level)
        {
            if (!Started)
            {
                if (level != "Space")
                    Begin(new Run { level = level, fragments = level == "Source" ? 2 : level == "Cinder" ? 1 : 0 });
                return;
            }
            if (resuming)
            {
                resuming = false;
                return;
            }
            if (Current.level == level && snapshot != null)
            {
                // On death, roll back rewards from the failed attempt but keep the time penalty.
                Run retry = JsonUtility.FromJson<Run>(snapshot);
                retry.seconds = Current.seconds;
                retry.retries = Current.retries + 1;
                Current = retry;
            }
            else Current.level = level;
            Save();
        }

        public static bool Purchase(Upgrade type)
        {
            if (Salvage < UpgradeCost) return false;
            Current.salvage -= UpgradeCost;
            Current.ranks[(int)type]++;
            Changed?.Invoke();
            return true;
        }

        public static void AddSalvage(int amount)
        {
            Current.salvage += amount;
            Changed?.Invoke();
        }

        public static void AddFragment()
        {
            Current.fragments = Mathf.Min(TotalFragments, Current.fragments + 1);
            Changed?.Invoke();
        }

        public static void ReturnToMenu() => ResetForPlayMode();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlayMode()
        {
            Changed = null;
            Started = resuming = false;
            Current = new Run();
            snapshot = null;
        }
    }
}
