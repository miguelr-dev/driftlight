using UnityEngine;

namespace Driftlight
{
    /// <summary>Each fighter owns its decisions, random stream, attack lane and weapon rhythm.</summary>
    public sealed class FighterPilot
    {
        public enum Style { Pursuer, Flanker, Skirmisher }
        public enum Maneuver { Attack, Flank, Strafe, BreakAway, Evade }

        public Style Personality { get; private set; }
        public Maneuver Current { get; private set; }
        public Vector3 DesiredVelocity { get; private set; }
        public bool WantsToFire { get; private set; }
        public bool IsDisengaging => Current == Maneuver.BreakAway || Current == Maneuver.Evade;
        public float LeadFactor { get; }

        readonly System.Random random;
        readonly float speedScale, distanceScale, phase;
        Vector3 lane, escape;
        float remaining, age, weaponTimer, evadeCooldown;
        bool firing, hit;

        public FighterPilot(int seed, Style style)
        {
            random = new System.Random(seed);
            speedScale = Range(0.88f, 1.12f);
            distanceScale = Range(0.8f, 1.25f);
            LeadFactor = Range(0.65f, 1f);
            phase = Range(0f, Mathf.PI * 2f);
            weaponTimer = Range(1.2f, 2.8f);
            SetStyle(style);
        }

        public void SetStyle(Style style)
        {
            Personality = style;
            Begin(style == Style.Pursuer ? Maneuver.Attack : style == Style.Flanker ? Maneuver.Flank : Maneuver.Strafe);
        }

        public void ReactToHit() => hit = true;

        public void Tick(float dt, Vector3 position, Vector3 forward, Vector3 target, Vector3 targetVelocity,
            float speed, float preferredDistance, float orbitStrength, float hullFraction)
        {
            if (dt <= 0f) return;
            age += dt;
            remaining -= dt;
            evadeCooldown -= dt;
            Vector3 toTarget = target - position;
            float distance = toTarget.magnitude;
            Vector3 toward = distance > 0.001f ? toTarget / distance : forward;
            // A local 3D attack plane keeps lanes meaningful even above/below the player.
            Vector3 right = Vector3.Cross(Mathf.Abs(toward.y) > 0.9f ? Vector3.forward : Vector3.up, toward).normalized;
            Vector3 up = Vector3.Cross(toward, right);
            Vector3 lateral = (right * lane.x + up * lane.y).normalized;

            if (hit && evadeCooldown <= 0f && !IsDisengaging)
            {
                Begin(Maneuver.Evade);
                escape = (-toward * 0.45f + lateral).normalized;
                evadeCooldown = Range(3.5f, 6f); // sustained hits cannot lock a fighter into fleeing forever
            }
            else if (!IsDisengaging && distance < 24f)
            {
                Begin(Maneuver.BreakAway);
                escape = (forward + lateral * 0.8f).normalized;
            }
            else if (remaining <= 0f)
            {
                if (IsDisengaging) Begin(Maneuver.Attack);
                else if (Current == Maneuver.Attack && distance < preferredDistance * 1.5f)
                {
                    Begin(Maneuver.BreakAway);
                    escape = (-toward * 0.6f + lateral).normalized;
                }
                else
                {
                    // Personality biases the choice, but no pilot repeats a fixed route.
                    float roll = Range(0f, 1f);
                    Begin(roll < (Personality == Style.Pursuer ? 0.65f : 0.3f) ? Maneuver.Attack :
                        roll < (Personality == Style.Skirmisher ? 0.45f : 0.85f) ? Maneuver.Flank : Maneuver.Strafe);
                }
            }
            hit = false;
            lateral = (right * lane.x + up * lane.y).normalized;
            float cruise = speed * speedScale;
            float standOff = preferredDistance * distanceScale;
            Vector3 lead = target + targetVelocity * LeadFactor * 0.45f;
            switch (Current)
            {
                case Maneuver.BreakAway:
                case Maneuver.Evade:
                    DesiredVelocity = escape * cruise * 1.12f;
                    break;
                case Maneuver.Flank:
                    // Seek an offset interception point, then commit to a pass.
                    Vector3 flankPoint = lead + lateral * standOff;
                    DesiredVelocity = (flankPoint - position).normalized * cruise;
                    if (distance < standOff * 1.15f) Begin(Maneuver.Attack);
                    break;
                case Maneuver.Strafe:
                    float radial = Mathf.Clamp((distance - standOff) / 40f, -1f, 1f);
                    DesiredVelocity = Vector3.ClampMagnitude(toward * cruise * radial + lateral * orbitStrength
                        + up * Mathf.Sin(age * 0.9f + phase) * 9f, cruise);
                    break;
                default:
                    DesiredVelocity = (lead - position + lateral * Mathf.Sin(age + phase) * 12f).normalized * cruise;
                    break;
            }
            // Damaged pilots take longer between bursts; health does not increase their damage output.
            weaponTimer -= dt;
            if (weaponTimer <= 0f)
            {
                firing = !firing;
                weaponTimer = firing ? Range(0.65f, 1.5f) : Range(1f, 2.3f) * (hullFraction < 0.4f ? 1.35f : 1f);
            }
            WantsToFire = firing && !IsDisengaging;
        }

        void Begin(Maneuver maneuver)
        {
            Current = maneuver;
            float angle = Range(0f, Mathf.PI * 2f);
            lane = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            remaining = maneuver == Maneuver.Evade ? Range(0.8f, 1.5f) :
                maneuver == Maneuver.BreakAway ? Range(1.6f, 2.8f) : Range(2.5f, 5.5f);
        }

        float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
