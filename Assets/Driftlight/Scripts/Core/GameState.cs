using System;
using UnityEngine;

namespace Driftlight
{
    /// <summary>Progress for the current run that carries across scene loads (salvage, signal fragments).</summary>
    public static class GameState
    {
        public const int TotalFragments = 3;

        public static int Salvage { get; private set; }
        public static int FragmentsFound { get; private set; }

        public enum Upgrade { Shields, Blasters, Boost }
        public const int UpgradeCost = 40;
        static readonly int[] ranks = new int[3];
        public static int Rank(Upgrade type) => ranks[(int)type];
        public static bool Started { get; private set; }

        public static bool Purchase(Upgrade type)
        {
            if (Salvage < UpgradeCost) return false;
            Salvage -= UpgradeCost;
            ranks[(int)type]++;
            Changed?.Invoke();
            return true;
        }

        public static void NewRun()
        {
            Salvage = FragmentsFound = 0;
            Array.Clear(ranks, 0, ranks.Length);
            Started = true;
            Changed?.Invoke();
        }

        // Direct level launches use the same story position as a normal arrival.
        public static void EnterLevel(string scene)
        {
            if (scene == "Space" && Started) NewRun();
            if (!Started && scene != "Space")
            {
                Started = true;
                if (scene == "Cinder") FragmentsFound = 1;
                if (scene == "Source") FragmentsFound = 2;
            }
        }

        /// <summary>Raised whenever salvage or fragments change.</summary>
        public static event Action Changed;

        public static void AddSalvage(int amount)
        {
            Salvage += amount;
            Changed?.Invoke();
        }

        public static void AddFragment()
        {
            FragmentsFound = Mathf.Min(TotalFragments, FragmentsFound + 1);
            Changed?.Invoke();
        }

        // Reset when entering Play mode, even with domain reload turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetForPlayMode()
        {
            Changed = null;
            NewRun();
            Started = false;
        }
    }
}
