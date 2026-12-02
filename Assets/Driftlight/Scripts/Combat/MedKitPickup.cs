using System.Collections.Generic;
using UnityEngine;

namespace Driftlight
{
    /// <summary>Floating repair supplies. Fly close to collect; full-health ships leave them intact.</summary>
    public class MedKitPickup : MonoBehaviour
    {
        public static readonly List<MedKitPickup> Active = new List<MedKitPickup>();
        public const float RepairAmount = 35f;
        const float CollectRadius = 7f;
        const float MagnetRadius = 22f;
        const float Lifetime = 90f;
        const int MaxPickups = 6;

        Material casing, glow;
        Transform visual;
        Vector3 previousPlayerPosition;
        ShipController trackedPlayer;
        float age;
        bool collected;

        public static MedKitPickup Spawn(Vector3 position)
        {
            var player = ShipController.Player;
            var renderer = player && player.visual ? player.visual.GetComponentInChildren<Renderer>() : null;
            if (!renderer) return null;
            // Retire the oldest supply when a long fight would otherwise fill the scene.
            if (Active.Count >= MaxPickups)
            {
                var oldest = Active[0];
                oldest.gameObject.SetActive(false);
                Destroy(oldest.gameObject);
            }
            var root = new GameObject("Med Kit (+35 hull)");
            root.transform.position = position;
            var pickup = root.AddComponent<MedKitPickup>();
            pickup.Build(renderer.sharedMaterial);
            return pickup;
        }

        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        void Build(Material template)
        {
            casing = new Material(template);
            casing.color = new Color(0.85f, 0.93f, 0.94f);
            casing.EnableKeyword("_EMISSION");
            casing.SetColor("_EmissionColor", new Color(0.2f, 0.25f, 0.25f));
            glow = new Material(template);
            glow.color = Hud.Healthy;
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", Hud.Healthy * 2f);
            visual = new GameObject("Supply Crate").transform;
            visual.SetParent(transform, false);
            Part("Case", Vector3.zero, new Vector3(3.6f, 2.8f, 2.4f), casing);
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Cross Vertical", new Vector3(0f, 0f, side * 1.23f), new Vector3(0.45f, 2f, 0.12f), glow);
                Part("Cross Horizontal", new Vector3(0f, 0f, side * 1.23f), new Vector3(1.8f, 0.45f, 0.12f), glow);
            }
            var beacon = new GameObject("Beacon").AddComponent<Light>();
            beacon.transform.SetParent(visual, false);
            beacon.color = Hud.Healthy;
            beacon.range = 14f;
            beacon.intensity = 2f;
        }

        void Part(string name, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(visual, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false; // Supplies must not block lasers or cause crash damage.
            Destroy(collider);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Lifetime) { Destroy(gameObject); return; }
            if (visual) visual.Rotate(0f, 45f * Time.deltaTime, 0f, Space.Self);
            var player = ShipController.Player;
            if (!player || collected) return;
            if (trackedPlayer != player)
            {
                trackedPlayer = player;
                previousPlayerPosition = player.transform.position;
            }
            Vector3 position = player.transform.position;
            float sweptDistance = DistanceToSegment(transform.position, previousPlayerPosition, position);
            previousPlayerPosition = position;
            var health = player.GetComponent<Health>();
            if (!health || health.IsDead || health.Hull >= health.maxHull || !player.ControlsEnabled) return;
            if (sweptDistance <= CollectRadius)
            {
                float healed = health.Heal(RepairAmount);
                if (healed <= 0f) return;
                collected = true;
                Hud.Instance?.ShowRepair(healed);
                Sfx.Play2D(Sfx.Pickup, 0.65f);
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            if (Vector3.Distance(position, transform.position) < MagnetRadius)
                transform.position = Vector3.MoveTowards(transform.position, position, 40f * Time.deltaTime);
        }

        // Swept collection keeps boosted ships from skipping a kit between rendered frames.
        public static float DistanceToSegment(Vector3 point, Vector3 from, Vector3 to)
        {
            Vector3 step = to - from;
            float t = step.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(point - from, step) / step.sqrMagnitude) : 0f;
            return Vector3.Distance(point, from + step * t);
        }

        void OnDestroy()
        {
            if (casing) Destroy(casing);
            if (glow) Destroy(glow);
        }
    }
}
