using UnityEngine;

namespace Driftlight
{
    /// <summary>Vents cycle between a safe crossing, an amber warning and a burst of lava.</summary>
    public class ForgeVents : MonoBehaviour
    {
        Transform[] plumes;
        Renderer[] lamps;
        const float Cycle = 9f;
        float Phase(int i) => (Time.timeSinceLevelLoad + i * 2.37f) % Cycle;
        bool HasVent(int i) => i >= 0 && i < plumes.Length && plumes[i];

        public void Build(Transform[] pads, Material glow)
        {
            plumes = new Transform[pads.Length];
            lamps = new Renderer[pads.Length];
            for (int i = 2; i < pads.Length - 1; i += 3)
            {
                var center = (pads[i].position + pads[i+1].position) * .5f;
                var jet = new GameObject("Lava vent").transform;
                jet.position = center - Vector3.up * 1.25f;
                for (int j = -3; j <= 3; j++)
                {
                    float h = 4.5f + Mathf.Cos(2.1f*j)*1.4f;
                    var plume = SignalFx.Shape(jet, glow, PrimitiveType.Cylinder, new Vector3(j*1.45f,h,0),
                        new Vector3(1.47f,h,1.5f), new Color(4,.31f,.025f));
                    plume.localRotation = Quaternion.Euler(0,0,j*-2);
                    SignalFx.Shape(jet, glow, PrimitiveType.Sphere, new Vector3(j*1.6f,h*2+1,0), Vector3.one*.68f, Hud.Amber*3);
                }
                plumes[i] = jet;
                lamps[i] = SignalFx.Shape(pads[i],glow,PrimitiveType.Cube,new Vector3(0,.065f,6.2f),new Vector3(6,.1f,.5f),Hud.Accent).GetComponent<Renderer>();
            }
        }

        public bool MustWait(int i) => HasVent(i) && Phase(i) >= 3.8f;
        public bool InEruption(Vector3 position, int i) => HasVent(i) && Phase(i) >= 6 &&
            Mathf.Abs(position.z - plumes[i].position.z) < 1.65f && Mathf.Abs(position.x-plumes[i].position.x) < 6;

        public string Instruction(int i)
        {
            if (!HasVent(i)) return null;
            return MustWait(i) ? $"Hot vent    /    Wait for blue   {Cycle - Phase(i):0.0}s" : "Vent clear    /    Sprint and launch now";
        }

        void Update()
        {
            for (int i = 0; i < plumes.Length; i++)
            {
                if (!HasVent(i)) continue;
                float phase = Phase(i);
                float h = phase >= 6 ? 1f + Mathf.Sin(Time.time * 14)*.12f : phase >= 3.8f ? .18f : .02f;
                plumes[i].localScale = new Vector3(1,h,1);
                SignalFx.Tint(lamps[i], (MustWait(i) ? Hud.Amber : Hud.Accent)*2);
            }
        }
    }
}
