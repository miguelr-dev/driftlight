using System.Collections;
using UnityEngine;

namespace Driftlight
{
    /// <summary>Glide down through the player's view, then return the camera to its original rig.</summary>
    public class PlanetArrival : MonoBehaviour
    {
        public string planetName = "VERDANCE";
        public string subtitle = "Planet 1 of 2  -  The glowing jungle";
        public string objective = "Follow the beam of light to the signal fragment";
        public float fadeSeconds = 1.8f;

        IEnumerator Start()
        {
            Campaign.Cinematic = true;
            if (!GetComponent<SurfaceGuide>()) gameObject.AddComponent<SurfaceGuide>();
            var ship = GameObject.Find("Landed Ship");
            if (ship) ShipOutfit.Paint(ship.transform, GameState.Current.paint);
            ScreenFader.FadeFrom(Color.white, fadeSeconds);
            yield return null;
            Hud.Instance?.ShowTitle(planetName, subtitle, 5f);
            var cam = Camera.main;
            float fov = cam.fieldOfView;
            Vector3 rest = cam.transform.localPosition;
            Quaternion view = cam.transform.localRotation;
            for (float t = 0; t < 3.4f; t += Time.deltaTime)
            {
                float p = 1f - Mathf.SmoothStep(0, 1, t / 3.4f);
                cam.transform.localPosition = rest + new Vector3(-5 * p, 19 * p, -10 * p);
                cam.transform.localRotation = view * Quaternion.Euler(21 * p, 6 * p, -5 * p);
                cam.fieldOfView = fov + 9 * p;
                yield return null;
            }
            cam.transform.SetLocalPositionAndRotation(rest, view);
            cam.fieldOfView = fov;
            Campaign.Cinematic = false;
        }
    }
}
