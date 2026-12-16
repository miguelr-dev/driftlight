using System.Collections;
using UnityEngine;

namespace Driftlight
{
    public class WardenEncounter : MonoBehaviour
    {
        public EnemyDrone warden;
        public Rotator crown;
        public GameObject secondRing;
        public Transform sun;
        [TextArea] public string message;
        bool enraged;
        Health pilot;
        ShipController ship;
        Vector3 initialSunSize;

        IEnumerator Start()
        {
            ScreenFader.FadeFrom(Color.white, 1.5f);
            ship = ShipController.Player;
            pilot = ship.GetComponent<Health>();
            pilot.maxShield += 40 * GameState.Rank(GameState.Upgrade.Shields);
            pilot.Restore();
            ship.GetComponent<Blaster>().fireRate *= 1f + 0.35f * GameState.Rank(GameState.Upgrade.Blasters);
            float boost = 1f + 0.30f * GameState.Rank(GameState.Upgrade.Boost);
            ship.boostSpeed *= boost;
            ship.boostRecharge *= boost;
            initialSunSize = sun.localScale;
            MedKitPickup.Spawn(new Vector3(-42, 4, 88));
            MedKitPickup.Spawn(new Vector3(42, -4, 130));
            Hud.Instance.ShowTitle("THE SOURCE", "One last guardian between you and the song.", 4f);
            warden.Pilot.SetStyle(FighterPilot.Style.Skirmisher);
            while (warden && !warden.Health.IsDead)
            {
                float life = warden.Health.Hull01;
                if (!enraged && life <= 0.5f)
                {
                    enraged = true;
                    secondRing.SetActive(true);
                    crown.degreesPerSecond *= -2.3f;
                    warden.speed = 47f;
                    warden.blaster.fireRate = 7f;
                    warden.Pilot.SetStyle(FighterPilot.Style.Pursuer);
                    Sfx.Play2D(Sfx.Alarm);
                    Hud.Instance.ShowTitle("OVERDRIVE", "The Warden is closing in. Strafe with A and D.", 3f);
                    Debug.Log("[CAMPAIGN] Warden entered overdrive");
                }
                Hud.Instance.SetObjective($"Destroy the Warden    /    {Mathf.CeilToInt(life * 100)}% hull");
                yield return null;
            }
            // A simultaneous player death takes priority and reloads this checkpoint.
            if (pilot.IsDead) yield break;
            ship.Body.detectCollisions = false;
            ship.ControlsEnabled = false;
            foreach (var bolt in FindObjectsByType<Projectile>()) Destroy(bolt.gameObject);
            ship.alignDirection = (sun.position - ship.transform.position).normalized;
            Hud.Instance.SetObjective("The signal is quiet.");
            Hud.Instance.ShowTitle("WARDEN OFFLINE", "A voice comes through the static.", 3.5f);
            yield return new WaitForSeconds(3.6f);
            GameState.AddFragment();
            Sfx.Play2D(Sfx.Pickup);
            Campaign.Instance.ReadFragment("SIGNAL FRAGMENT 3 / 3", message);
        }

        void Update()
        {
            if (Campaign.Instance && Campaign.Instance.Current == Campaign.Page.Departure)
                sun.localScale = Vector3.MoveTowards(sun.localScale, initialSunSize * 3f, Time.deltaTime * 0.8f);
        }
    }
}
