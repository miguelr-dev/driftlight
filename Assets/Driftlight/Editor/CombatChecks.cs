using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Driftlight.EditorTools
{
    /// <summary>Run through DRIFTLIGHT > Validate Combat or -executeMethod Driftlight.EditorTools.CombatChecks.Run.</summary>
    public static class CombatChecks
    {
        [MenuItem("DRIFTLIGHT/Validate Combat", priority = 110)]
        public static void Run()
        {
            var go = new GameObject("Combat validation (temporary)");
            try
            {
                var health = go.AddComponent<Health>();
                health.maxHull = 100f;
                health.maxShield = 20f;
                health.Restore();
                Check(health.Heal(35f) == 0f, "Full health does not consume healing");
                health.TakeDamage(45f, Vector3.zero);
                Check(health.Hull == 75f && health.Shield == 0f, "Shields absorb damage first");
                Check(health.Heal(35f) == 25f && health.Hull == 100f, "Healing clamps to maximum hull");
                Check(health.Shield == 0f, "Med kits do not refill shields");
                health.TakeDamage(70f, Vector3.zero);
                Check(health.Heal(35f) == 35f && health.Hull == 65f, "A kit restores 35 damaged hull");
                foreach (float amount in new[] { -1f, 0f, float.NaN, float.PositiveInfinity })
                    Check(health.Heal(amount) == 0f && health.Hull == 65f, "Invalid healing cannot alter health");
                health.TakeDamage(200f, Vector3.zero);
                Check(health.IsDead && health.Heal(35f) == 0f, "A med kit cannot resurrect a destroyed ship");
                health.Restore();
                Check(!health.IsDead && health.Hull == 100f && health.Shield == 20f, "Respawn restores health");

                Check(MedKitPickup.DistanceToSegment(Vector3.zero, Vector3.left * 20f, Vector3.right * 20f) == 0f,
                    "A boosted pass through a pickup is detected");
                Check(Mathf.Approximately(MedKitPickup.DistanceToSegment(Vector3.up * 10f, Vector3.left * 20f, Vector3.right * 20f), 10f),
                    "A near miss does not collect the pickup");
                Check(MedKitPickup.DistanceToSegment(Vector3.zero, Vector3.up * 8f, Vector3.up * 8f) == 8f,
                    "A stationary player has a valid collection distance");
                Debug.Log("[DRIFTLIGHT] Combat health and swept pickup checks passed.");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Combat check failed: " + message);
        }
    }
}
