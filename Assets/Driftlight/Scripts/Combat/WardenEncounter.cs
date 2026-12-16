using System.Collections;
using System.Collections.Generic;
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
        readonly List<EnemyDrone> nodes = new List<EnemyDrone>();
        bool enraged;
        Health pilot;
        ShipController ship;
        Vector3 initialSunSize, pulseOrigin;
        Material glow;
        float pulseAt;
        Transform warning;
        int volley;
        public bool Warning => warning;

        IEnumerator Start()
        {
            ScreenFader.FadeFrom(Color.white, 1.5f);
            ship = ShipController.Player;
            pilot = ship.GetComponent<Health>();
            ShipOutfit.Install(ship);
            // Keep the star out of the initial aiming lane and limit glare on subsequent passes.
            sun.position = new Vector3(2350, 1580, 5100);
            sun.localScale = Vector3.one * .69f;
            SignalFx.Tint(sun.Find("Photosphere").GetComponent<Renderer>(), new Color(2.8f,1.68f,.86f));
            var corona = new MaterialPropertyBlock();
            corona.SetColor("_Color", new Color(1f,.65f,.36f,.62f));
            sun.Find("Corona").GetComponent<Renderer>().SetPropertyBlock(corona);
            initialSunSize = sun.localScale;
            glow = warden.visual.Find("Iris").GetComponent<Renderer>().sharedMaterial;
            MedKitPickup.Spawn(new Vector3(-42, 4, 88));
            MedKitPickup.Spawn(new Vector3(42, -4, 130));
            warden.Pilot.SetStyle(FighterPilot.Style.Skirmisher);
            Campaign.Cinematic = true;
            ship.ControlsEnabled = false;
            warden.enabled = false;
            var cam = Camera.main;
            var chase = cam.GetComponent<ChaseCamera>();
            chase.enabled = false;
            Hud.Instance.ShowTitle("THE SOURCE", "Destroy the orbiting seals to expose the Warden.", 4f);
            RaiseShield(2);
            for (float t = 0; t < 3.25f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 3.25f);
                cam.transform.position = Vector3.Lerp(warden.transform.position + new Vector3(-36, 11, -64), ship.transform.TransformPoint(chase.offset), k);
                cam.transform.LookAt(warden.transform);
                yield return null;
            }
            chase.enabled = true;
            ship.ControlsEnabled = true;
            Campaign.Cinematic = false;
            warden.enabled = true;
            pulseAt = Time.time + 7;
            while (warden && !warden.Health.IsDead && !pilot.IsDead)
            {
                float life = warden.Health.Hull01;
                if (!enraged && life <= .55f)
                {
                    enraged = true;
                    secondRing.SetActive(true);
                    crown.degreesPerSecond *= -2.3f;
                    warden.speed = 47f;
                    warden.blaster.fireRate = 6f;
                    warden.Pilot.SetStyle(FighterPilot.Style.Pursuer);
                    RaiseShield(3);
                    Sfx.Play2D(Sfx.Alarm);
                    Hud.Instance.ShowTitle("OVERDRIVE", "Three new seals. Watch for the pulse.", 3f);
                    Debug.Log("[CAMPAIGN] Warden entered overdrive");
                }
                nodes.RemoveAll(n => !n || n.Health.IsDead);
                warden.Health.Protected = nodes.Count != 0;
                string objective = nodes.Count > 0 ? $"Break the orbiting seals    /    {nodes.Count} left" :
                    $"Warden exposed    /    {Mathf.CeilToInt(life * 100)}% hull";
                if (Time.time >= pulseAt && !warning)
                {
                    pulseOrigin = ship.transform.position;
                    warning = SignalFx.Halo(null, glow, 14, Hud.Warning * 2, 24);
                    warning.position = pulseOrigin + ship.transform.forward * 19;
                    warning.rotation = ship.transform.rotation;
                    Sfx.Play2D(Sfx.Alarm, .54f);
                    volley++;
                }
                if (warning)
                {
                    float left = pulseAt + 2.15f - Time.time;
                    bool safe = Vector3.Distance(ship.transform.position, pulseOrigin) >= 18;
                    objective = safe ? $"Clear of pulse    /    {left:0.0}s" : $"PULSE    /    Strafe with A or D!    {left:0.0}s";
                    warning.localScale = Vector3.one * Mathf.Max(.12f, left/2.15f);
                    if (left <= 0)
                    {
                        if (!safe) pilot.TakeDamage(26, pulseOrigin);
                        Sfx.Play2D(Sfx.HullHit, .55f);
                        Debug.Log($"[RUN] Pulse {volley} evaded={safe}");
                        Destroy(warning.gameObject);
                        pulseAt = Time.time + (enraged ? 5 : 8);
                    }
                }
                Hud.Instance.SetObjective(objective);
                yield return null;
            }
            if (pilot.IsDead) yield break;
            if (warning) Destroy(warning.gameObject);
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

        void RaiseShield(int count)
        {
            warden.Health.Protected = true;
            var orbit = new GameObject("Seal orbit").transform;
            orbit.SetParent(warden.transform, false);
            orbit.gameObject.AddComponent<Rotator>().degreesPerSecond = Vector3.forward * (enraged ? -19 : 14);
            for (int i = 0; i < count; i++)
            {
                var seal = new GameObject("Warden seal");
                seal.transform.SetParent(orbit, false);
                seal.transform.localPosition = Quaternion.Euler(0,0,i * 360f / count) * Vector3.right * 31;
                seal.AddComponent<SphereCollider>().radius = 6;
                var health = seal.AddComponent<Health>();
                health.maxHull = 49;
                health.Restore();
                var node = seal.AddComponent<EnemyDrone>();
                node.IsNode = true;
                node.salvageReward = 0;
                node.explosionPrefab = warden.explosionPrefab;
                SignalFx.Shape(seal.transform, glow, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 9, Hud.Violet * 2);
                SignalFx.Halo(seal.transform, glow, 6.5f, Hud.Accent * 2);
                nodes.Add(node);
            }
            Debug.Log($"[RUN] Warden raised {count} seals");
        }

        void Update()
        {
            if (Campaign.Instance && Campaign.Instance.Current == Campaign.Page.Departure)
                sun.localScale = Vector3.MoveTowards(sun.localScale, initialSunSize * 3f, Time.deltaTime * .8f);
        }
    }
}
