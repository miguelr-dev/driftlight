using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    // Four synchronised stems share a 16-bar score. Scene changes mix them without restarting the phrase.
    public sealed class AdaptiveMusic : MonoBehaviour
    {
        const int Rate = 24000, Beat = 15000, Length = 64 * Beat;
        static AdaptiveMusic instance;
        readonly AudioSource[] stems = new AudioSource[4];
        public static void Ensure()
        {
            if (!instance) instance = new GameObject("Seren score").AddComponent<AdaptiveMusic>();
        }

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var sound = new float[4][];
            for (int i = 0; i < sound.Length; i++) sound[i] = new float[Length];
            int[] roots = { 50, 46, 53, 48, 50, 46, 55, 48, 46, 48, 50, 53, 55, 46, 48, 50 };
            int[] melody = { 0, 7, 14, 12, 7, 19, 12, 14 };
            var rng = new System.Random(189);
            for (int bar = 0; bar < roots.Length; bar++)
            {
                int start = bar * Beat * 4, root = roots[bar];
                int third = root == 50 || root == 55 ? 3 : 4;
                foreach (int interval in new[] { -12, 0, third, 7, 14 })
                    Tone(sound[0], start, Beat * 6, root + interval, .078f, .9f);
                for (int beat = 0; beat < 4; beat++)
                {
                    int at = start + beat * Beat;
                    if (beat != 1 || bar % 2 == 0)
                        Tone(sound[1], at + (beat == 3 ? Beat/2 : 0), Beat * 3, root + 12 + melody[(bar * 3 + beat) % 8], .14f, .018f);
                    Tone(sound[2], at, Beat, root - 12, .2f, .008f);
                    Tone(sound[2], at + Beat * 3/4, Beat/3, root + 7, .108f, .01f);
                    if (beat == 0 || beat == 2) Tone(sound[3], at, Beat * 2, root - 24, .20f, .012f);
                    for (int i = 0; i < Beat; i++)
                    {
                        double t = (double)i / Rate;
                        double noise = rng.NextDouble() * 2 - 1;
                        double hit = beat % 2 == 0 ? Math.Sin(304*t + 20*(1-Math.Exp(-32*t))) * Math.Exp(-12*t)
                            : .32 * noise * Math.Exp(-16*t);
                        sound[3][at + i] += (float)(.37 * hit + .045 * noise * Math.Exp(-75*(i%(Beat/2))/(double)Rate));
                    }
                }
            }
            for (int i = 0; i < stems.Length; i++)
            {
                var clip = AudioClip.Create("Seren " + i, Length, 1, Rate, false);
                clip.SetData(sound[i], 0);
                var stem = stems[i] = gameObject.AddComponent<AudioSource>();
                stem.clip = clip;
                stem.loop = true;
                stem.volume = 0;
                stem.spatialBlend = 0;
                stem.priority = 16;
            }
            double cue = AudioSettings.dspTime + .1;
            foreach (var s in stems) s.PlayScheduled(cue);
        }

        static void Tone(float[] samples, int start, int duration, int midi, float gain, float attack)
        {
            double step = 2 * Math.PI * 440 * Math.Pow(2, (midi - 69) / 12.0) / Rate;
            double phase = 0;
            for (int i = 0; i < duration; i++)
            {
                double t = (double)i / duration;
                double envelope = Math.Min(1, i / (Rate * attack)) * (1 - t) * (1 - t);
                double tone = Math.Sin(phase) + .28 * Math.Sin(phase * 2.004) + .12 * Math.Sin(phase * 3);
                samples[(start + i) % Length] += (float)(gain * envelope * tone);
                phase += step;
            }
        }

        void Update()
        {
            if (!DemoMode.Autoplay && Application.isFocused && Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
            {
                GameAudio.Toggle();
            }
            bool combat = EnemyDrone.Active.Count > 0;
            int sector = GameState.Current.Sector;
            float volume = Time.timeScale == 0 ? .32f : .68f;
            Mix(0, volume * .8f);
            Mix(1, volume * (combat ? .22f : .68f));
            Mix(2, volume * (combat || sector > 0 ? .62f : .04f));
            Mix(3, volume * (combat ? .48f + .14f*sector : .16f));
        }

        void Mix(int i, float target) => stems[i].volume = Mathf.MoveTowards(stems[i].volume, target, Time.unscaledDeltaTime * .35f);
    }
}
