using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Driftlight
{
    /// <summary>Automatic jump between cleared orbits.</summary>
    [RequireComponent(typeof(ShipController))]
    public class WarpDrive : MonoBehaviour
    {
        public float tunnelTime = 2.4f;
        public float warpSpeed = 2500f;
        [Tooltip("Particle system parented to the camera, simulating in local space.")]
        public ParticleSystem streaks;

        ShipController ship;
        ChaseCamera chase;
        Volume volume;
        float streakBudget;

        void Start()
        {
            ship = GetComponent<ShipController>();
            chase = FindAnyObjectByType<ChaseCamera>();
            CreateWarpVolume();

        }

        public IEnumerator Jump(string destinationName)
        {
            ship.ControlsEnabled = false;
            if (ship.Body) ship.Body.detectCollisions = false;

            Vector3 direction = transform.forward;
            ship.alignDirection = direction;

            Hud.Instance?.SetObjective(null);
            Hud.Instance?.ShowTitle("WARP", destinationName, tunnelTime);
            Sfx.Play2D(Sfx.WarpBoom, 0.9f);

            float t = 0f;
            bool fading = false;
            while (t < tunnelTime)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / tunnelTime);
                float ramp = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, k));
                ship.velocityOverride = direction * Mathf.Lerp(ship.cruiseSpeed, warpSpeed, ramp * ramp);
                ApplyEffects(Mathf.Lerp(0.3f, 1f, Mathf.Clamp01(t / 0.6f)));
                ChaseCamera.Shake(Time.deltaTime * 1.5f);

                if (!fading && t > tunnelTime - 0.6f)
                {
                    fading = true;
                    ScreenFader.FadeTo(Color.black, 0.55f);
                }
                yield return null;
            }

            SceneManager.LoadScene("Space");
        }

        void ApplyEffects(float intensity)
        {
            if (chase) chase.warpAmount = intensity;
            if (volume) volume.weight = intensity;
            EmitStreaks(intensity);
        }

        void EmitStreaks(float intensity)
        {
            if (!streaks || intensity <= 0.01f) return;
            streakBudget += Mathf.Lerp(20f, 700f, intensity * intensity) * Time.deltaTime;
            var emit = new ParticleSystem.EmitParams();
            while (streakBudget >= 1f)
            {
                streakBudget -= 1f;
                Vector2 ring = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(7f, 40f);
                emit.position = new Vector3(ring.x, ring.y, UnityEngine.Random.Range(120f, 220f));
                emit.velocity = new Vector3(0f, 0f, -Mathf.Lerp(250f, 900f, intensity));
                emit.startLifetime = 0.6f;
                emit.startSize = UnityEngine.Random.Range(0.15f, 0.45f);
                streaks.Emit(emit, 1);
            }
        }

        void CreateWarpVolume()
        {
            var go = new GameObject("Warp Effects");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 0f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<LensDistortion>(true).intensity.value = -0.55f;
            profile.Add<ChromaticAberration>(true).intensity.value = 1f;
            volume.sharedProfile = profile;
        }
    }
}
