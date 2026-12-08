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

        public static void RunSettings()
        {
            bool hadSensitivity = PlayerPrefs.HasKey(ShipPlayerInput.SensitivityKey);
            bool hadMode = PlayerPrefs.HasKey(ShipPlayerInput.KeyboardModeKey);
            float originalSensitivity = PlayerPrefs.GetFloat(ShipPlayerInput.SensitivityKey, 1f);
            int originalMode = PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0);
            float originalTimeScale = Time.timeScale;
            var originalCursor = Cursor.lockState;
            bool originalVisible = Cursor.visible;
            var go = new GameObject("Settings validation (temporary)");
            try
            {
                var settings = go.AddComponent<FlightSettings>();
                // Editor-mode components do not automatically run Awake.
                if (FlightSettings.Instance != settings) go.SendMessage("Awake");
                settings.Toggle();
                Check(settings.IsOpen && Time.timeScale == 0f, "Opening settings pauses gameplay");
                var slider = go.GetComponentInChildren<UnityEngine.UI.Slider>(true);
                Check(slider && slider.minValue == 0.25f && slider.maxValue == 4f, "Sensitivity range is 0.25x to 4x");
                slider.value = 2f;
                Check(PlayerPrefs.GetFloat(ShipPlayerInput.SensitivityKey) == 2f, "Slider updates saved sensitivity");
                slider.value = 99f;
                Check(PlayerPrefs.GetFloat(ShipPlayerInput.SensitivityKey) == 4f, "Slider clamps excessive sensitivity");
                settings.Toggle();
                Check(!settings.IsOpen && Time.timeScale == originalTimeScale, "Resuming restores gameplay speed");
                settings.Toggle();
                Check(slider.value == 4f, "Reopening settings preserves sensitivity");
                foreach (var button in go.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    if (button.name == "RESET") button.onClick.Invoke();
                Check(slider.value == 1f && PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey) == 0,
                    "Reset restores 1x sensitivity and mouse steering");
                Debug.Log("[DRIFTLIGHT] Settings slider, persistence, reset and pause checks passed.");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Time.timeScale = originalTimeScale;
                Cursor.lockState = originalCursor;
                Cursor.visible = originalVisible;
                if (hadSensitivity) PlayerPrefs.SetFloat(ShipPlayerInput.SensitivityKey, originalSensitivity);
                else PlayerPrefs.DeleteKey(ShipPlayerInput.SensitivityKey);
                if (hadMode) PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, originalMode);
                else PlayerPrefs.DeleteKey(ShipPlayerInput.KeyboardModeKey);
                PlayerPrefs.Save();
            }
        }

        public static void RunPlanetControls()
        {
            bool hadSensitivity = PlayerPrefs.HasKey(ShipPlayerInput.SensitivityKey);
            bool hadMode = PlayerPrefs.HasKey(ShipPlayerInput.KeyboardModeKey);
            float oldSensitivity = PlayerPrefs.GetFloat(ShipPlayerInput.SensitivityKey, 1f);
            int oldMode = PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0);
            var player = new GameObject("Planet input check (temporary)");
            try
            {
                var input = player.AddComponent<PlayerFootInput>();
                PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, 0);
                PlayerPrefs.SetFloat(ShipPlayerInput.SensitivityKey, 1f);
                var standard = input.CalculateLook(new Vector2(10f, 0f), Vector2.zero, true, 0.02f);
                PlayerPrefs.SetFloat(ShipPlayerInput.SensitivityKey, 2f);
                Check(input.CalculateLook(new Vector2(10f, 0f), Vector2.zero, true, 0.02f) == standard * 2f,
                    "Verdance uses the sensitivity saved during flight");
                Check(input.CalculateLook(Vector2.one, Vector2.zero, false, 0.02f) == Vector2.zero,
                    "An unlocked pointer does not rotate the planet camera");
                PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, 1);
                Check(input.CalculateLook(Vector2.one * 500f, Vector2.zero, true, 0.02f) == Vector2.zero,
                    "Keyboard mode ignores accidental trackpad touches on Verdance");
                var turn = input.CalculateLook(Vector2.zero, Vector2.right, false, 0.02f);
                Check(turn.x > 0f && turn.y == 0f, "Arrow keys turn the planet camera without mouse lock");
                Debug.Log("[DRIFTLIGHT] Verdance sensitivity, keyboard look and pointer-lock checks passed.");
            }
            finally
            {
                Object.DestroyImmediate(player);
                if (hadSensitivity) PlayerPrefs.SetFloat(ShipPlayerInput.SensitivityKey, oldSensitivity);
                else PlayerPrefs.DeleteKey(ShipPlayerInput.SensitivityKey);
                if (hadMode) PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, oldMode);
                else PlayerPrefs.DeleteKey(ShipPlayerInput.KeyboardModeKey);
                PlayerPrefs.Save();
            }
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Combat check failed: " + message);
        }
    }
}
