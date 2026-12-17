using UnityEngine;

namespace Driftlight
{
    /// <summary>Shared luminous geometry, using the existing URP material and per-renderer colour.</summary>
    public static class SignalFx
    {
        static readonly MaterialPropertyBlock tint = new MaterialPropertyBlock();

        public static Transform Shape(Transform parent, Material material, PrimitiveType type, Vector3 offset, Vector3 size, Color color)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = "Signal light";
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Object.Destroy(collider);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = offset;
            obj.transform.localScale = size;
            var renderer = obj.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            Tint(renderer, color);
            return obj.transform;
        }

        public static void Tint(Renderer renderer, Color color)
        {
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_EmissionColor", color * .7f);
            renderer.SetPropertyBlock(tint);
        }

        public static Transform Halo(Transform parent, Material mat, float radius, Color color, int count = 16)
        {
            var ring = new GameObject("Signal ring").transform;
            ring.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                var angle = Quaternion.Euler(0,0,i * 360f / count);
                var bar = Shape(ring, mat, PrimitiveType.Cube, angle * Vector3.up * radius,
                    new Vector3(5f * radius / count, .048f * radius, .07f * radius), color);
                bar.localRotation = angle;
            }
            ring.gameObject.AddComponent<Rotator>().degreesPerSecond = Vector3.forward * 30;
            return ring;
        }
    }
}
