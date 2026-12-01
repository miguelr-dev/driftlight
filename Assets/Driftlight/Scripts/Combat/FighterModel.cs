using UnityEngine;

namespace Driftlight
{
    /// <summary>Shared geometry for generated prefabs and existing scenes' legacy drones.</summary>
    public class FighterModel : MonoBehaviour
    {
        Material[] materials;

        public void Upgrade(EnemyDrone drone)
        {
            var template = drone.visual.GetComponentInChildren<Renderer>().sharedMaterial;
            materials = new[] {
                Tint(template, new Color(0.5f, 0.57f, 0.66f)),
                Tint(template, new Color(0.12f, 0.16f, 0.22f)),
                Tint(template, new Color(0.85f, 0.12f, 0.07f)),
                Tint(template, new Color(0.25f, 0.75f, 0.95f)),
                Tint(template, new Color(1f, 0.45f, 0.1f))
            };
            foreach (Transform child in drone.visual) child.gameObject.SetActive(false);
            drone.spinner = null;
            drone.blaster.muzzles = Build(drone.visual, materials[0], materials[1], materials[2], materials[3], materials[4]);
            drone.blaster.fireRate = 1.6f;
            drone.Health.maxHull = 35f;
            drone.Health.Restore();
            drone.speed = 72f;
            drone.acceleration = 50f;
            drone.turnSpeed = 2.8f;
            var oldCollider = drone.GetComponent<SphereCollider>();
            if (oldCollider) oldCollider.enabled = false;
            var collider = drone.gameObject.AddComponent<BoxCollider>();
            collider.size = new Vector3(10f, 2.2f, 9f);
        }

        static Material Tint(Material template, Color color)
        {
            var material = new Material(template);
            material.color = color;
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.35f);
            return material;
        }

        void OnDestroy()
        {
            if (materials != null)
                foreach (var material in materials) Destroy(material);
        }

        public static Transform[] Build(Transform visual, Material shell, Material dark, Material accent, Material glass, Material engine)
        {
            Part("Fuselage", PrimitiveType.Capsule, visual, Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(2.1f, 2.8f, 1.5f), shell);
            Part("Cockpit", PrimitiveType.Sphere, visual, new Vector3(0f, 0.8f, 1.6f), Vector3.zero, new Vector3(1.3f, 0.7f, 2.6f), glass);
            Part("Tail Fin", PrimitiveType.Cube, visual, new Vector3(0f, 1.1f, -2.9f), new Vector3(-20f, 0f, 0f), new Vector3(0.25f, 2.3f, 2.4f), accent);
            var muzzles = new System.Collections.Generic.List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                string name = side < 0f ? "Left" : "Right";
                Part(name + " Swept Wing", PrimitiveType.Cube, visual, new Vector3(side * 3.4f, 0f, -0.8f), new Vector3(0f, side * 24f, side * -8f), new Vector3(5.5f, 0.3f, 2.8f), shell);
                Part(name + " Stripe", PrimitiveType.Cube, visual, new Vector3(side * 3.4f, 0.22f, -0.8f), new Vector3(0f, side * 24f, side * -8f), new Vector3(4.5f, 0.12f, 0.4f), accent);
                Part(name + " Engine", PrimitiveType.Cylinder, visual, new Vector3(side * 2.2f, 0f, -2.6f), new Vector3(90f, 0f, 0f), new Vector3(1.1f, 1.6f, 1.1f), dark);
                Part(name + " Exhaust", PrimitiveType.Sphere, visual, new Vector3(side * 2.2f, 0f, -4.3f), Vector3.zero, new Vector3(0.85f, 0.85f, 1.4f), engine);
                Part(name + " Cannon", PrimitiveType.Cylinder, visual, new Vector3(side * 4f, 0f, 1f), new Vector3(90f, 0f, 0f), new Vector3(0.3f, 1.6f, 0.3f), dark);
                var muzzle = new GameObject(name + " Muzzle").transform;
                muzzle.SetParent(visual, false);
                muzzle.localPosition = new Vector3(side * 4f, 0f, 2.8f);
                muzzles.Add(muzzle);
            }

            return muzzles.ToArray();
        }

        static void Part(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 rotation, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localEulerAngles = rotation;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying) Destroy(collider); else DestroyImmediate(collider);
        }
    }
}
