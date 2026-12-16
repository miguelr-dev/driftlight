using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    // The three spires sing in order. Their numbers stay visible for players playing without audio.
    public sealed class Resonator
    {
        static readonly string[] Patterns = { "132", "2312", "31213" };
        static readonly Color[] Colors = { Hud.Accent, Hud.Amber, Hud.Violet };
        readonly Renderer[] lamps = new Renderer[3];
        readonly AudioClip[] tones;
        readonly string pattern;
        readonly Transform root;
        float start, flashUntil, nextInput;
        int matched, lit;
        bool listening;
        public Vector3 Position => root.position;
        public bool Active { get; private set; }

        public Resonator(int number, Vector3 position, Material glow, AudioClip[] notes)
        {
            pattern = Patterns[number];
            tones = notes;
            root = new GameObject($"Seren chime {number+1}").transform;
            root.position = position;
            root.rotation = Quaternion.Euler(0, 40, 0);
            for (int i = 0; i < 3; i++)
            {
                var post = new Vector3((i-1)*1.36f, 1.35f + i*.32f, 0);
                SignalFx.Shape(root, glow, PrimitiveType.Cube, post, new Vector3(.44f,post.y*2,.45f), Colors[i]*.36f);
                var diamond = SignalFx.Shape(root, glow, PrimitiveType.Cube, post + Vector3.up*(post.y+.74f), Vector3.one*.65f, Colors[i]);
                diamond.localRotation = Quaternion.Euler(45,0,45);
                lamps[i] = diamond.GetComponent<Renderer>();
            }
            var ring = SignalFx.Halo(root, glow, 2.7f, Hud.Accent, 24);
            ring.localPosition = Vector3.up*.22f;
            ring.localRotation = Quaternion.Euler(90,0,0);
            SignalFx.Shape(root, glow, PrimitiveType.Cylinder, Vector3.up*11, new Vector3(.1f,8,.1f), Hud.Accent*2);
        }

        public static AudioClip[] CreateNotes()
        {
            var notes = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                var data = new float[16000];
                float hz = i == 0 ? 330 : i == 1 ? 440 : 660;
                for (int j = 0; j < data.Length; j++)
                {
                    float t = j/24000f;
                    data[j] = Mathf.Sin(2*Mathf.PI*hz*t)*Mathf.Exp(-7*t)*Mathf.Min(1,t*150)*.52f;
                }
                notes[i] = AudioClip.Create($"Garden bell {i+1}", data.Length, 1, 24000, false);
                notes[i].SetData(data,0);
            }
            return notes;
        }

        public void Begin()
        {
            Active = listening = true;
            start = Time.time;
            lit = -1;
            matched = 0;
        }

        void Ring(int key)
        {
            lit = key;
            flashUntil = Time.time + .38f;
            Sfx.Play2D(tones[key], .66f);
        }

        public bool Tick(bool inRange, bool interact, bool autoplay)
        {
            if (!inRange) Active = false;
            if (!Active && inRange && interact) Begin();
            if (!Active) return false;
            int beat = (int)((Time.time-start) / .68f);
            if (listening && beat < pattern.Length)
            {
                int key = pattern[beat]-'1';
                if (lit != key) Ring(key);
                Hud.Instance.SetPrompt("Listen to the chimes     /     " + pattern.Substring(0, beat+1));
            }
            else
            {
                if (listening) { listening = false; nextInput = Time.time + .42f; }
                Hud.Instance.SetPrompt($"Play   {pattern}   with keys 1, 2, 3     /     {matched} of {pattern.Length}     /     E to repeat");
                int key = -1;
                if (autoplay && Time.time >= nextInput) key = pattern[matched]-'1';
                var k = Keyboard.current;
                if (!autoplay && k != null)
                {
                    if (interact) { Begin(); return false; }
                    if (k.digit1Key.wasPressedThisFrame) key = 0;
                    if (k.digit2Key.wasPressedThisFrame) key = 1;
                    if (k.digit3Key.wasPressedThisFrame) key = 2;
                }
                if (key >= 0)
                {
                    Ring(key);
                    nextInput = Time.time + .43f;
                    if (key != pattern[matched]-'1')
                    {
                        Sfx.Play2D(Sfx.Alarm, .25f);
                        Begin();
                    }
                    else if (++matched == pattern.Length)
                    {
                        Active = false;
                        Object.Destroy(root.gameObject);
                        return true;
                    }
                }
            }
            for (int i = 0; i < 3; i++)
            {
                bool pulse = lit == i && Time.time < flashUntil;
                SignalFx.Tint(lamps[i], Colors[i] * (pulse ? 5f : .8f));
                lamps[i].transform.localScale = Vector3.one * (pulse ? 1.15f : .65f);
            }
            return false;
        }
    }
}
