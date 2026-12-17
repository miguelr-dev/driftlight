using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Driftlight
{
    /// <summary>
    /// Makes boosting feel fast: a whoosh and camera kick when it starts, speed streaks rushing past the
    /// camera, a slight lens warp and colour fringe, and a light rumble while it lasts. Everything fades
    /// out smoothly when the boost ends. ShipController adds this to the player's ship automatically.
    /// </summary>
    [RequireComponent(typeof(ShipController))]
    public class BoostEffects : MonoBehaviour
    {
        public float streakRate = 260f;
        public float streakSpeed = 320f;
        [Range(-1f, 0f)] public float lensDistortion = -0.2f;
        [Range(0f, 1f)] public float chromaticAberration = 0.4f;

        ShipController ship;
        ParticleSystem streaks;
        Volume volume;
        float intensity;
        float streakBudget;
        bool wasBoosting;

        void Start()
        {
            ship = GetComponent<ShipController>();
            streaks = FindStreaks();
            CreateVolume();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool boosting = ship.IsBoosting && ship.ControlsEnabled;

            if (boosting && !wasBoosting)
            {
                Sfx.Play2D(Sfx.WarpIn, 0.45f);
                ChaseCamera.Shake(0.18f);
                Emit(40, 1f);
            }
            wasBoosting = boosting;

            intensity = Mathf.MoveTowards(intensity, boosting ? 1f : 0f, dt * (boosting ? 4f : 2.5f));
            if (volume) volume.weight = intensity;
            if (boosting) ChaseCamera.Shake(dt * 0.06f);

            streakBudget += streakRate * intensity * dt;
            int count = Mathf.FloorToInt(streakBudget);
            streakBudget -= count;
            if (count > 0) Emit(count, intensity);
        }

        void Emit(int count, float strength)
        {
            if (!streaks) return;
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(5f, 28f);
                emit.position = new Vector3(ring.x, ring.y, Random.Range(60f, 120f));
                emit.velocity = new Vector3(0f, 0f, -streakSpeed * Mathf.Lerp(0.6f, 1f, strength));
                emit.startLifetime = 0.45f;
                emit.startSize = Random.Range(0.08f, 0.2f);
                streaks.Emit(emit, 1);
            }
        }

        // Reuse the warp drive's streak particles on the camera; scenes without them get a simple copy.
        ParticleSystem FindStreaks()
        {
            var cam = Camera.main;
            if (!cam) return null;
            var existing = cam.transform.Find("Warp Streaks");
            if (existing && existing.TryGetComponent(out ParticleSystem ps)) return ps;

            var go = new GameObject("Boost Streaks");
            go.transform.SetParent(cam.transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startSpeed = 0f;
            main.maxParticles = 800;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 2f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var shader = Shader.Find("Driftlight/Additive");
            if (shader)
            {
                var material = new Material(shader);
                material.SetColor("_Color", new Color(1.2f, 1.9f, 3.2f, 0.8f));
                renderer.sharedMaterial = material;
            }
            ps.Play();
            return ps;
        }

        void CreateVolume()
        {
            var go = new GameObject("Boost Effects");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 9f;
            volume.weight = 0f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<LensDistortion>(true).intensity.value = lensDistortion;
            profile.Add<ChromaticAberration>(true).intensity.value = chromaticAberration;
            volume.sharedProfile = profile;
        }
    }
}
