using System.Collections.Generic;
using UnityEngine;

namespace Driftlight
{
    /// <summary>
    /// A hostile fighter that approaches the player, breaks away after each pass and keeps apart
    /// from other drones. Gives salvage when destroyed.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class EnemyDrone : MonoBehaviour
    {
        /// <summary>Every live drone in the scene.</summary>
        public static readonly List<EnemyDrone> Active = new List<EnemyDrone>();

        [Header("Movement")]
        public float speed = 42f;
        public float acceleration = 36f;
        public float preferredDistance = 75f;
        [Tooltip("Sideways push that makes drones circle instead of hovering in place.")]
        public float orbitStrength = 34f;
        public float turnSpeed = 3.5f;

        [Header("Weapons")]
        public Blaster blaster;
        public float fireRange = 190f;
        public float fireAngle = 20f;
        public Vector2 firstShotDelay = new Vector2(1.2f, 2.8f);

        [Header("Reward and effects")]
        public int salvageReward = 15;
        public GameObject explosionPrefab;
        public Transform visual;
        public Transform spinner;

        public Health Health { get; private set; }
        public Vector3 Velocity { get; private set; }

        public bool IsNode { get; set; }
        public bool Targetable => Health && !Health.IsDead && !Health.Protected;
        public FighterPilot Pilot { get; private set; }
        float fireReadyTime;
        float punch;
        Health playerHealth;

        void Awake()
        {
            Health = GetComponent<Health>();
            Health.Died += OnDied;
            Pilot = new FighterPilot(Random.Range(0, int.MaxValue), (FighterPilot.Style)Random.Range(0, 3));
            Health.Damaged += (amount, point) => { punch = 1f; Pilot.ReactToHit(); };
            if (!blaster) blaster = GetComponentInChildren<Blaster>();

            // Upgrade old serialized prefabs without rebuilding teammates' scenes.
            if (visual && visual.Find("Shell") && blaster)
                gameObject.AddComponent<FighterModel>().Upgrade(this);
            fireReadyTime = Time.time + Random.Range(firstShotDelay.x, firstShotDelay.y);
        }

        Vector3 previousPosition;
        void OnEnable()
        {
            previousPosition = transform.position;
            Active.Add(this);
        }

        void LateUpdate()
        {
            if (!IsNode || Time.deltaTime <= 0) return;
            Velocity = Vector3.ClampMagnitude((transform.position-previousPosition) / Time.deltaTime, 95f);
            previousPosition = transform.position;
        }
        void OnDisable() => Active.Remove(this);

        void Update()
        {
            if (IsNode || Time.timeScale == 0f) return;
            float dt = Time.deltaTime;
            Vector3 desiredVelocity = Vector3.zero;
            var player = ShipController.Player;

            if (player)
            {
                if (!playerHealth) playerHealth = player.GetComponent<Health>();
                Vector3 toPlayer = player.transform.position - transform.position;
                float distance = toPlayer.magnitude;
                Pilot.Tick(dt, transform.position, transform.forward, player.transform.position, player.Velocity,
                    speed, preferredDistance, orbitStrength, Health.Hull01);
                desiredVelocity = Pilot.DesiredVelocity;

                // Keep some space from other drones.
                foreach (var other in Active)
                {
                    if (other == this || other.IsNode) continue;
                    Vector3 apart = transform.position - other.transform.position;
                    float d = apart.magnitude;
                    if (d < 18f && d > 0.01f) desiredVelocity += apart / d * (18f - d) * 1.5f;
                }

                desiredVelocity = Vector3.ClampMagnitude(desiredVelocity, speed * 1.35f);

                // Each pilot estimates a slightly different interception point.
                float boltSpeed = blaster && blaster.projectilePrefab ? blaster.projectilePrefab.speed : 200f;
                Vector3 lead = player.transform.position + player.Velocity * (distance / Mathf.Max(1f, boltSpeed)) * Pilot.LeadFactor;
                Vector3 aim = lead - transform.position;
                if (aim.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Pilot.IsDisengaging ? desiredVelocity.normalized : aim), 1f - Mathf.Exp(-turnSpeed * dt));

                if (blaster)
                {
                    bool playerAlive = !(playerHealth && playerHealth.IsDead) && player.ControlsEnabled;
                    blaster.triggerHeld = playerAlive && Pilot.WantsToFire && Time.time > fireReadyTime && distance < fireRange
                                          && Vector3.Angle(transform.forward, aim) < fireAngle;
                    blaster.externalVelocity = Velocity;
                    blaster.aimPoint = lead; // bolts go where the player will be, not where the drone happens to face
                }
            }
            else if (blaster)
            {
                blaster.triggerHeld = false;
            }

            Velocity = Vector3.MoveTowards(Velocity, desiredVelocity, acceleration * dt);
            transform.position += Velocity * dt;

            if (spinner) spinner.Rotate(0f, 0f, 120f * dt, Space.Self);
            if (visual)
            {
                punch = Mathf.MoveTowards(punch, 0f, dt * 5f);
                visual.localScale = Vector3.one * (1f + punch * 0.1f);
                float bank = -Vector3.Dot(transform.right, Velocity) * 0.8f;
                visual.localRotation = Quaternion.Slerp(visual.localRotation,
                    Quaternion.Euler(0f, 0f, Mathf.Clamp(bank, -35f, 35f)), dt * 5f);
            }
        }

        void OnDied()
        {
            if (explosionPrefab) Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            GameState.Current.kills++;
            GameState.AddSalvage(salvageReward);
            if (!IsNode) MedKitPickup.Spawn(transform.position);
            Sfx.Play(Sfx.Explosion, transform.position, 1f);
            var player = ShipController.Player;
            if (player && Vector3.Distance(player.transform.position, transform.position) < 160f) ChaseCamera.Shake(0.35f);
            Destroy(gameObject);
        }

        public static EnemyDrone Nearest(Vector3 position)
        {
            EnemyDrone best = null;
            float bestDistance = float.MaxValue;
            foreach (var drone in Active)
            {
                if (!drone.Targetable) continue;
                float d = (drone.transform.position - position).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = drone;
                }
            }
            return best;
        }
    }
}
