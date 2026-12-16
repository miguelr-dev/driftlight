using System;
using System.Collections;
using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// Runs the fight at the signal relay: an intro, then waves of drones that warp in around the
    /// player. Raises <see cref="Cleared"/> once every wave is destroyed.
    /// </summary>
    public class EncounterDirector : MonoBehaviour
    {
        public EnemyDrone dronePrefab;
        public GameObject warpInEffect;
        [Tooltip("Number of drones in each wave.")]
        public int[] waves = { 3, 4 };
        public float startDelay = 6f;
        public float timeBetweenWaves = 4f;
        public float spawnDistance = 230f;

        public string areaTitle = "THE DRIFT";
        public string areaSubtitle = "Outer system. The signal starts here.";
        public string introObjective = "Fly to the signal relay";
        public string clearedTitle = "AREA CLEAR";
        public string clearedSubtitle = "The relay is quiet. The signal is still calling.";
        public string clearedObjective = "Relay secured";

        public event Action Cleared;
        public bool IsCleared { get; private set; }
        public int CurrentWave { get; private set; }

        IEnumerator Start()
        {
            while (!GameState.Started || Campaign.Blocked) yield return null;
            var player = ShipController.Player;
            if (player)
            {
                ShipOutfit.Install(player);
                MedKitPickup.Spawn(player.transform.TransformPoint(new Vector3(-25f, 0f, 85f)));
                MedKitPickup.Spawn(player.transform.TransformPoint(new Vector3(30f, 8f, 145f)));
            }
            int first = GameState.Current.wave;
            if (first > 0) ScreenFader.FadeFrom(Color.black, .8f);
            Hud.Instance?.ShowTitle(first == 0 ? areaTitle : "RELAY CHECKPOINT", areaSubtitle, 4.5f);
            Hud.Instance?.SetObjective(introObjective);
            yield return new WaitForSeconds(startDelay);

            for (int w = first; w < waves.Length; w++)
            {
                CurrentWave = w + 1;
                Hud.Instance?.ShowTitle("HOSTILES INBOUND", $"Wave {w + 1} of {waves.Length}", 2.5f);
                Sfx.Play2D(Sfx.Alarm, 0.5f);

                int personalityOffset = UnityEngine.Random.Range(0, 3);
                for (int i = 0; i < waves[w]; i++)
                {
                    SpawnDrone((FighterPilot.Style)((i + personalityOffset) % 3), w == 1 && i == 0);
                    yield return new WaitForSeconds(0.35f);
                }

                while (EnemyDrone.Active.Count > 0)
                {
                    int left = EnemyDrone.Active.Count;
                    Hud.Instance?.SetObjective(left == 1 ? "Destroy the last fighter" : $"Destroy the fighters ({left} left)");
                    yield return null;
                }

                if (!player || !player.ControlsEnabled) yield break;
                GameState.Current.wave = w + 1;
                GameState.Save();
                if (w < waves.Length - 1)
                {
                    Hud.Instance?.SetObjective("Wave cleared. More are coming...");
                    yield return new WaitForSeconds(timeBetweenWaves);
                }
            }

            if (first <= waves.Length)
            {
                Hud.Instance.ShowTitle("RELAY CAPTAIN", "Break the gold escort to unlock the warp drive.", 4f);
                yield return new WaitForSeconds(2);
                var captain = SpawnDrone(FighterPilot.Style.Skirmisher, true);
                captain.transform.localScale = Vector3.one * 2.25f;
                captain.Health.maxHull = 168f;
                captain.Health.Restore();
                captain.salvageReward = 35;
                captain.speed = 46;
                captain.blaster.fireRate = 4.5f;
                var skin = captain.visual.GetComponentInChildren<Renderer>().sharedMaterial;
                SignalFx.Halo(captain.visual, skin, 6.2f, Hud.Amber * 2);
                while (captain)
                {
                    if (!player || !player.ControlsEnabled) yield break;
                    Hud.Instance.SetObjective($"Relay captain    /    {Mathf.CeilToInt(captain.Health.Hull01 * 100)}% hull");
                    yield return null;
                }
                if (!player.ControlsEnabled) yield break;
                GameState.Current.wave = waves.Length + 1;
                GameState.Save();
                Debug.Log("[RUN] Relay captain defeated");
            }
            IsCleared = true;
            Hud.Instance?.ShowTitle(clearedTitle, clearedSubtitle, 4.5f);
            Hud.Instance?.SetObjective(clearedObjective);
            Cleared?.Invoke();
        }

        EnemyDrone SpawnDrone(FighterPilot.Style personality, bool heavy)
        {
            var player = ShipController.Player;
            if (!player || !dronePrefab) return null;

            Vector3 direction = (player.transform.forward * 0.8f + UnityEngine.Random.insideUnitSphere * 0.7f).normalized;
            Vector3 position = player.transform.position + direction * spawnDistance;
            var fighter = Instantiate(dronePrefab, position, Quaternion.LookRotation(-direction));
            fighter.Pilot.SetStyle(personality);
            Color color;
            if (heavy)
            {
                fighter.name = "Bulwark";
                fighter.transform.localScale = Vector3.one * 1.5f;
                fighter.speed = 42f;
                fighter.Health.maxHull = 84f;
                fighter.blaster.fireRate = 3.2f;
                color = Hud.Amber;
            }
            else if (personality == FighterPilot.Style.Flanker)
            {
                fighter.name = "Needle";
                fighter.speed = 83f;
                fighter.Health.maxHull = 28f;
                fighter.acceleration = 68f;
                color = Hud.Violet;
            }
            else
            {
                fighter.name = "Hunter";
                color = Hud.Warning;
            }
            fighter.Health.Restore();
            foreach (var part in fighter.visual.GetComponentsInChildren<MeshRenderer>())
                if (part.name.Contains("Stripe") || part.name.Contains("Cockpit")) SignalFx.Tint(part, color * 2);
            if (warpInEffect) Instantiate(warpInEffect, position, Quaternion.identity);
            Sfx.Play(Sfx.WarpIn, position, 0.6f);
            return fighter;
        }
    }
}
