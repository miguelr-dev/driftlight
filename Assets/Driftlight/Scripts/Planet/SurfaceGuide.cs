using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    public class SurfaceGuide : MonoBehaviour
    {
        public Transform[] landings;
        public int Checkpoint { get; private set; }
        public int Rescues { get; private set; }
        public bool IsForge => landings != null && landings.Length > 0;
        public bool Unlocked => IsForge ? Checkpoint == landings.Length-1 : GameState.Current.tuned == 3;
        public Vector3 Target => Unlocked ? fragment.transform.position :
            IsForge ? landings[Checkpoint+1].position : chimes[GameState.Current.tuned].Position;
        public Transform NearbyEcho()
        {
            // The optional route visits both hidden pickups on each planet.
            for (int i = 0; i < caches.Length; i++)
            {
                if (!caches[i]) continue;
                if (IsForge ? Checkpoint == (i == 0 ? 3 : landings.Length - 3) : GameState.Current.tuned == i + 1)
                    return caches[i];
            }
            return null;
        }
        public bool WaitAtRim => vents != null && vents.MustWait(Checkpoint);

        PlayerFootController player;
        SignalFragment fragment;
        Vector3 origin;
        float scanUntil;
        readonly Resonator[] chimes = new Resonator[3];
        readonly Transform[] caches = new Transform[2];
        AudioClip[] notes;
        ForgeVents vents;
        Material glow;
        static readonly Vector2[] Gardens = { new Vector2(26, 43), new Vector2(96, 56), new Vector2(64, 131) };
        static readonly string[] Echoes = { "A child counts three notes in the rain.", "A gardener leaves her gate open.", "Courier 07    /    One seat occupied.", "The last forge is cooling." };

        static Vector3 Ground(Vector2 at)
        {
            Vector3 p = new Vector3(at.x,0,at.y);
            var terrain = Terrain.activeTerrain;
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }

        void Start()
        {
            player = PlayerFootController.Player;
            origin = player.transform.position;
            fragment = FindAnyObjectByType<SignalFragment>();
            fragment.Guide = this;
            glow = fragment.crystal.GetComponentInChildren<Renderer>().sharedMaterial;
            var run = GameState.Current;
            if (IsForge)
            {
                Checkpoint = Mathf.Clamp(run.pad,0,landings.Length-1);
                vents = gameObject.AddComponent<ForgeVents>();
                vents.Build(landings, glow);
                if (Checkpoint > 0) player.ReturnTo(landings[Checkpoint].position, Unlocked ? landings[Checkpoint].position + Vector3.forward : Target);
            }
            else
            {
                notes = Resonator.CreateNotes();
                for (int i = run.tuned; i < chimes.Length; i++)
                    chimes[i] = new Resonator(i, Ground(Gardens[i]), glow, notes);
                if (run.tuned > 0) player.ReturnTo(Ground(Gardens[run.tuned-1]), Target);
            }
            for (int i = 0; i < caches.Length; i++)
            {
                if ((run.caches & (1 << CacheIndex(i))) != 0) continue;
                var site = IsForge ? landings[i == 0 ? 3 : landings.Length-3].position + Vector3.right*(i==0 ? 5 : -5) :
                    Ground(i == 0 ? new Vector2(53,39) : new Vector2(102,103));
                var cache = SignalFx.Shape(null, glow, PrimitiveType.Cube, site+Vector3.up*1.5f, Vector3.one*.68f, Hud.Amber*3);
                cache.rotation = Quaternion.Euler(35,0,45);
                cache.gameObject.AddComponent<Rotator>().degreesPerSecond = Vector3.up * 50;
                SignalFx.Halo(cache, glow, 1.6f, Hud.Amber, 9);
                caches[i] = cache;
            }
            scanUntil = Time.time + 12;
        }

        void OnDestroy()
        {
            if (notes != null) foreach (var note in notes) Destroy(note);
        }

        int CacheIndex(int slot) => IsForge ? slot + 2 : slot;

        string EchoHint(Vector3 pos)
        {
            float nearest = 50;
            for (int i = 0; i < caches.Length; i++)
            {
                if (!caches[i]) continue;
                float d = Vector3.Distance(pos, caches[i].position);
                nearest = Mathf.Min(nearest, d);
                if (d > 2.65f || !player.IsGrounded) continue;
                int id = CacheIndex(i);
                GameState.Current.caches |= 1 << id;
                GameState.AddSalvage(10);
                GameState.Save();
                Destroy(caches[i].gameObject);
                Sfx.Play2D(Sfx.Pickup);
                Hud.Instance.ShowTitle("ECHO  +10", Echoes[id], 4f);
                Debug.Log($"[RUN] Found echo {id}");
            }
            return nearest < 50 && Time.time < scanUntil ? $"     /     Gold echo   {nearest:0} m" : "";
        }

        void LateUpdate()
        {
            if (!player || !fragment || fragment.Collected || Campaign.Blocked || Time.timeScale == 0f) return;
            Vector3 pos = player.transform.position;
            var run = GameState.Current;
            if (IsForge && player.IsGrounded)
            {
                for (int i = Checkpoint + 1; i < landings.Length; i++)
                {
                    if (Vector3.Distance(pos, landings[i].position) > 8.7f) continue;
                    Checkpoint = run.pad = i;
                    GameState.Save();
                    Sfx.Play2D(Sfx.Pickup, .35f);
                    scanUntil = Time.time + 6;
                }
            }
            bool burned = IsForge && vents.InEruption(pos, Checkpoint);
            if (burned || pos.y < (IsForge ? -1.1f : -5f) || (!IsForge && (Mathf.Abs(pos.x)>446 || Mathf.Abs(pos.z)>446)))
            {
                var back = IsForge ? landings[Checkpoint].position : run.tuned > 0 ? Ground(Gardens[run.tuned-1]) : origin;
                player.ReturnTo(back, Target);
                Rescues++;
                run.retries++;
                Hud.Instance.ShowTitle(burned ? "HEAT SURGE" : "SIGNAL RESTORED",
                    burned ? "Wait for the blue opening before you jump." : IsForge ? "Sprint toward the rim and hold Space." : "Back on the trail.", 2.5f);
                scanUntil = Time.time + 6f;
                return;
            }
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                scanUntil = Time.time + 9f;
                Sfx.Play2D(Sfx.Pickup, .4f);
            }
            string echo = EchoHint(pos);
            Vector3 delta = Target - pos;
            delta.y = 0f;
            float turn = Vector3.SignedAngle(player.transform.forward, delta, Vector3.up);
            string heading = Mathf.Abs(turn) < 8f ? "AHEAD" : (turn > 0f ? "RIGHT " : "LEFT ") + $"{Mathf.Abs(turn):0}°";
            string label = Unlocked ? "FRAGMENT" : IsForge ? "LANDING " + (Checkpoint + 1) : "CHIME " + (run.tuned+1);
            string scan = $"{label}   /   {delta.magnitude:0} m   /   {heading}";
            if (Time.time < scanUntil) scan += echo;
            else scan += "    /    R scan";
            if (IsForge) scan += $"\nJETPACK   {player.Fuel*100:0}%    /    Land to refill";
            Hud.Instance.Guide(scan);
            if (Unlocked)
            {
                Hud.Instance.SetObjective("Follow the violet beam. Press E at the fragment.");
                return;
            }
            if (IsForge)
            {
                Hud.Instance.SetObjective(vents.Instruction(Checkpoint) ?? $"Forge {Checkpoint+1} of {landings.Length}    /    Sprint and hold Space");
                return;
            }
            var chime = chimes[run.tuned];
            bool near = delta.magnitude < 5.5f && Mathf.Abs(pos.y-Target.y)<5;
            Hud.Instance.SetObjective($"Tune the blue chimes    /    {run.tuned} of 3    /    R to scan");
            if (!chime.Active || !near) Hud.Instance.SetPrompt(near ? "[E]    Listen to the chime" : null);
            if (chime.Tick(near, player.interactPressed, DemoMode.Autoplay))
            {
                run.tuned++;
                GameState.Save();
                Hud.Instance.SetPrompt(null);
                Hud.Instance.ShowTitle("IN TUNE", Unlocked ? "The fragment is calling." : "Find the next blue chime.", 2.8f);
                Sfx.Play2D(Sfx.Pickup);
                scanUntil = Time.time + 10;
                Debug.Log($"[RUN] Chime {run.tuned} tuned");
            }
        }
    }
}
