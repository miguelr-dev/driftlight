using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    // One checkpoint per forge island. The scanner targets the next safe landing.
    public class SurfaceGuide : MonoBehaviour
    {
        public Transform[] landings;
        public int Checkpoint { get; private set; }
        public int Rescues { get; private set; }
        public bool IsForge => landings != null && landings.Length > 0;
        public Vector3 Target => IsForge && Checkpoint + 1 < landings.Length
            ? landings[Checkpoint + 1].position : fragment.transform.position;

        PlayerFootController player;
        SignalFragment fragment;
        Vector3 origin;
        float scanUntil;

        void Start()
        {
            player = PlayerFootController.Player;
            origin = player.transform.position;
            fragment = FindAnyObjectByType<SignalFragment>();
            scanUntil = Time.time + 8f;
        }

        void LateUpdate()
        {
            if (!player || !fragment || fragment.Collected || Campaign.Blocked || Time.timeScale == 0f) return;
            Vector3 pos = player.transform.position;
            if (IsForge && player.IsGrounded)
            {
                for (int i = Checkpoint + 1; i < landings.Length; i++)
                {
                    if (Vector3.Distance(pos, landings[i].position) > 8.7f) continue;
                    Checkpoint = i;
                    Sfx.Play2D(Sfx.Pickup, 0.35f);
                    scanUntil = Time.time + 4f;
                }
            }
            if (pos.y < (IsForge ? -1.1f : -5f) || (!IsForge && (Mathf.Abs(pos.x) > 446 || Mathf.Abs(pos.z) > 446)))
            {
                player.ReturnTo(IsForge ? landings[Checkpoint].position : origin, Target);
                Rescues++;
                Hud.Instance.ShowTitle("SIGNAL RESTORED", IsForge ? "Hold Shift + W, then hold Space near the edge." : "Back at your landing site.", 2.5f);
                scanUntil = Time.time + 6f;
                return;
            }
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                scanUntil = Time.time + 7f;
                Sfx.Play2D(Sfx.Pickup, 0.4f);
            }
            Vector3 delta = Target - pos;
            delta.y = 0f;
            float turn = Vector3.SignedAngle(player.transform.forward, delta, Vector3.up);
            string heading = Mathf.Abs(turn) < 8f ? "AHEAD" : (turn > 0f ? "RIGHT " : "LEFT ") + $"{Mathf.Abs(turn):0}°";
            string label = IsForge && Checkpoint + 1 < landings.Length ? "LANDING " + (Checkpoint + 1) : "FRAGMENT";
            string scan = Time.time < scanUntil ? $"{label}   /   {delta.magnitude:0} m   /   {heading}" : "[R] Scan for " + label.ToLowerInvariant();
            if (IsForge)
                scan += $"\nJETPACK   {player.Fuel * 100:0}%    /    Land to refill";
            Hud.Instance.Guide(scan);
        }
    }
}
