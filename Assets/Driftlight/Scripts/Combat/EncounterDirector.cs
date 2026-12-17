using System.Collections;
using UnityEngine;

namespace Driftlight
{
    /// <summary>One flight per planet, with exactly three waves. Reinforcements count toward the current wave.</summary>
    public sealed class EncounterDirector : MonoBehaviour
    {
        public EnemyDrone dronePrefab;
        public GameObject warpInEffect;
        public int CurrentWave { get; private set; }
        public int Remaining { get; private set; }
        public int Sector { get; private set; }
        public bool Fighting { get; private set; }
        ShipController jet;
        Health health;
        int count;
        int startKills;

        IEnumerator Start()
        {
            jet = ShipController.Player;
            health = jet.GetComponent<Health>();
            Sector = GameState.Current.Sector;
            gameObject.AddComponent<OrbitField>().Build(Sector);
            jet.gameObject.AddComponent<Interceptor>().Build(jet.visual);
            jet.GetComponent<Blaster>().aimAssistDegrees = 6f;
            jet.yawRate = 76;
            jet.pitchRate = 82;
            while (!GameState.Started || Campaign.Blocked) yield return null;
            var run = GameState.Current;
            if (run.cleared > 0 || run.retries > 0) ScreenFader.FadeFrom(Color.black, .85f);
            string name = GameState.Names[Sector];
            var hud = Hud.Instance;
            hud.ShowTitle(name,$"ORBIT  0{Sector+1} / 04     •     {GameState.Sites[Sector]}",3.2f);
            hud.SetSector(Sector,run.Wave,GameState.Fighters(run.cleared));
            yield return new WaitForSeconds(3.65f);
            for (int w = run.Wave; w < GameState.Waves; w++)
            {
                if (health.IsDead) yield break;
                CurrentWave = w+1;
                startKills = run.kills;
                int index = Sector*3+w;
                count = Remaining = GameState.Fighters(index);
                int sent = 0;
                int limit = Sector < 2 ? 3 : 4;
                float spawnTimer = 0f;
                Fighting = true;
                hud.ShowTitle($"WAVE  0{CurrentWave}",$"{count} fighters     /     {name}",2.05f);
                Sfx.Play2D(Sfx.Alarm,.42f);
                Debug.Log($"[FLIGHT] START {index+1} {name} wave={CurrentWave} frame={Time.frameCount} fighters={count} speed={48+Sector*6+w*2} fire={1.05f+.22f*Sector+.08f*w:0.00}");
                while (run.kills-startKills < count || EnemyDrone.Active.Count != 0)
                {
                    if (health.IsDead) yield break;
                    if (Time.timeScale > 0)
                    {
                        spawnTimer -= Time.deltaTime;
                        if (sent<count && EnemyDrone.Active.Count < limit && spawnTimer<=0)
                        {
                            Spawn(sent++,w);
                            spawnTimer = sent >= limit ? 2.4f-.28f*Sector : .48f;
                        }
                        Remaining = count - (run.kills-startKills);
                        hud.SetSector(Sector,w,Remaining);
                    }
                    yield return null;
                }
                if (health.IsDead) yield break;
                Fighting = false;
                Remaining = 0;
                foreach (var shot in FindObjectsByType<Projectile>()) Destroy(shot.gameObject);
                GameState.ClearWave();
                hud.SetSector(Sector,w,0);
                Debug.Log($"[FLIGHT] CLEAR {run.cleared} {name} frame={Time.frameCount} wave={CurrentWave} totalKills={run.kills} hull={health.Hull:0} shields={health.Shield:0} enemyHits={Projectile.EnemyHits}");
                if (CurrentWave < GameState.Waves)
                {
                    health.Restore();
                    hud.ShowTitle("WAVE CLEAR","Hull and shields restored    /    Checkpoint saved",2.5f);
                    yield return new WaitForSeconds(3.2f);
                }
            }

            // No further gameplay input is required to leave a cleared orbit.
            jet.ControlsEnabled = false;
            jet.Body.detectCollisions = false;
            health.Protected = true;
            hud.SetObjective(null);
            bool final = run.cleared == GameState.TotalWaves;
            hud.ShowTitle("ORBIT CLEAR",final ? "All twelve waves defeated" : "Next orbit    /    " + GameState.Names[Sector+1],2.75f);
            yield return new WaitForSeconds(3f);
            if (final) Campaign.Instance.Victory();
            else yield return jet.GetComponent<WarpDrive>().Jump(GameState.Names[Sector+1]);
        }

        void Spawn(int i,int wave)
        {
            // Front pairs, then wider flanking approaches as the campaign progresses.
            float spread = 19f + Sector*9 + wave*3;
            float angle = i == 0 ? 0 : (i%2==0 ? -1 : 1) * spread * (i>=3 ? 1.55f : 1);
            Vector3 dir = jet.transform.rotation * Quaternion.Euler(Random.Range(-14f,14f),angle,0) * Vector3.forward;
            float distance = 215 - Sector * 10 + Random.Range(-12,13);
            Vector3 at = jet.transform.position + dir * distance;
            for (int j=0; j<10 && Physics.CheckSphere(at,12,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore); j++)
                at += dir*23;
            var fighter = Instantiate(dronePrefab,at,Quaternion.LookRotation(-dir));
            bool ace = wave == 2 && i == count-1;
            bool heavy = !ace && Sector > 0 && i%4 == 2;
            bool flank = !heavy && !ace && i%3 == 1;
            fighter.name = ace ? "Ace" : heavy ? "Bulwark" : flank ? "Needle" : "Hunter";
            fighter.Pilot.SetStyle(ace ? FighterPilot.Style.Skirmisher : flank ? FighterPilot.Style.Flanker : FighterPilot.Style.Pursuer);
            fighter.speed = (48+Sector*6+wave*2) * (heavy ? .76f : flank ? 1.12f : 1);
            fighter.acceleration = 36 + Sector*5;
            fighter.fireRange = 145 + 13*Sector;
            fighter.blaster.fireRate = (1.05f+.22f*Sector+.08f*wave) * (ace ? 1.5f : heavy ? 1.2f : 1);
            fighter.Health.maxHull = 21 + 7*Sector + (heavy ? 14 : ace ? 28 : 0);
            fighter.Health.Restore();
            fighter.transform.localScale = Vector3.one * (ace ? 1.65f : heavy ? 1.4f : 1.08f);
            Color color = ace ? Hud.Amber : heavy ? Hud.Violet : Hud.Warning;
            foreach (var part in fighter.visual.GetComponentsInChildren<MeshRenderer>())
                if (part.name.Contains("Stripe") || part.name.Contains("Cockpit")) SignalFx.Tint(part,color*2);
            if (warpInEffect) Instantiate(warpInEffect,at,Quaternion.identity);
            Sfx.Play(Sfx.WarpIn,at,.56f);
        }
    }
}
