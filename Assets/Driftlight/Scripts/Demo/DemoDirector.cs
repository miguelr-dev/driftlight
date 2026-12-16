using UnityEngine;
using UnityEngine.SceneManagement;

namespace Driftlight
{
    /// <summary>Runs the playable campaign, including the menus and replay.</summary>
    public class DemoDirector : MonoBehaviour
    {
        float elapsed, onPage;
        Campaign.Page lastPage;
        bool replay, jumped;
        int transitions;
        bool testedFall, waitingForRespawn, testedDeath;
        int salvageBeforeDeath;
        SurfaceGuide guide;
        float nextReport = 5f;

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log($"[DEMO] Scene loaded: {scene.name}");
            if (!string.IsNullOrEmpty(DemoMode.StartScene) && !jumped)
            {
                jumped = true;
                if (scene.name != DemoMode.StartScene)
                {
                    SceneManager.LoadScene(DemoMode.StartScene);
                    return;
                }
            }
            onPage = 0f;
            if (replay)
            {
                bool reset = scene.name == "Space" && GameState.FragmentsFound == 0 && GameState.Salvage == 0
                    && GameState.Rank(GameState.Upgrade.Blasters) == 0 && GameState.Rank(GameState.Upgrade.Shields) == 0
                    && Time.timeScale > 0f && !Campaign.Blocked;
                Finish(reset, "replay reset");
                return;
            }
            if (waitingForRespawn)
            {
                waitingForRespawn = false;
                if (scene.name != "Source" || GameState.FragmentsFound != 2 || GameState.Salvage != salvageBeforeDeath)
                {
                    Finish(false, "lost progress on boss retry");
                    return;
                }
                testedDeath = true;
                Debug.Log("[DEMO] Source checkpoint restored");
            }
            else if (DemoMode.Verify && string.IsNullOrEmpty(DemoMode.StartScene))
            {
                string[] route = { "Space", "Verdance", "Cinder", "Source" };
                if (transitions >= route.Length || scene.name != route[transitions++])
                {
                    Finish(false, "unexpected scene or player death");
                    return;
                }
            }

            var cursor = FindAnyObjectByType<CursorLock>();
            if (cursor) cursor.enabled = false;

            var ship = FindAnyObjectByType<ShipController>();
            if (ship)
            {
                var input = ship.GetComponent<ShipPlayerInput>();
                if (input) input.enabled = false;
                if (!ship.GetComponent<ShipAutopilot>()) ship.gameObject.AddComponent<ShipAutopilot>();
                var health = ship.GetComponent<Health>();
                if (health && !DemoMode.Verify) health.minHull = 30f;
            }

            var walker = FindAnyObjectByType<PlayerFootController>();
            if (walker)
            {
                var input = walker.GetComponent<PlayerFootInput>();
                if (input) input.enabled = false;
                if (!walker.GetComponent<FootAutopilot>()) walker.gameObject.AddComponent<FootAutopilot>();
            }
        }

        void Update()
        {
            float step = DemoMode.Verify ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            elapsed += step;
            if (elapsed > 600f || (DemoMode.Verify && Time.frameCount > 42000)) { Finish(false, "timeout"); return; }
            if (DemoMode.Recovery) CheckRecovery();
            if (elapsed > nextReport)
            {
                nextReport += 5f;
                if (!guide) guide = FindAnyObjectByType<SurfaceGuide>();
                var walker = PlayerFootController.Player;
                if (walker && guide)
                    Debug.Log($"[DEMO] position={walker.transform.position} grounded={walker.IsGrounded} checkpoint={guide.Checkpoint} rescues={guide.Rescues}");
            }

            var campaign = Campaign.Instance;
            if (!campaign) return;
            if (campaign.Current != lastPage) { lastPage = campaign.Current; onPage = 0f; }
            onPage += step;
            if (onPage < (DemoMode.Verify ? 0.35f : lastPage == Campaign.Page.Log ? 15f : 4f)) return;
            switch (lastPage)
            {
                case Campaign.Page.StartRun:
                case Campaign.Page.Log:
                    campaign.Advance();
                    break;
                case Campaign.Page.Outfit:
                    if (GameState.Salvage >= GameState.UpgradeCost)
                        campaign.Choose(GameState.FragmentsFound == 1 ? GameState.Upgrade.Shields : GameState.Upgrade.Blasters);
                    else campaign.Advance();
                    break;
                case Campaign.Page.Ending:
                    if (DemoMode.Recovery && (!testedFall || !testedDeath)) { Finish(false, "missing retry"); return; }
                    if (GameState.FragmentsFound != 3) { Finish(false, "incomplete fragments"); return; }
                    if (!DemoMode.Verify) { Finish(true, "ending"); return; }
                    replay = true;
                    campaign.Advance();
                    break;
            }
        }

        // Force one missed jump and one ship loss, then resume using normal movement.
        void CheckRecovery()
        {
            if (guide && guide.IsForge && guide.Checkpoint == 2 && !testedFall)
            {
                if (guide.Rescues == 0)
                {
                    var player = PlayerFootController.Player;
                    player.move = Vector2.zero;
                    player.ReturnTo(guide.landings[2].position + Vector3.down * 7, guide.Target);
                }
                else
                {
                    testedFall = Vector3.Distance(PlayerFootController.Player.transform.position, guide.landings[2].position) < 1f;
                    if (!testedFall) Finish(false, "missed Cinder checkpoint");
                    else Debug.Log("[DEMO] Cinder checkpoint restored");
                }
            }
            if (testedDeath || waitingForRespawn || !ShipController.Player || GameState.FragmentsFound != 2 || Time.timeSinceLevelLoad < 2) return;
            var ship = ShipController.Player;
            var health = ship.GetComponent<Health>();
            if (health.maxShield != 100f || ship.GetComponent<Blaster>().fireRate <= 9f)
            {
                Finish(false, "upgrades missing at Source");
                return;
            }
            waitingForRespawn = true;
            salvageBeforeDeath = GameState.Salvage;
            health.TakeDamage(9999f, ship.transform.position);
        }

        void Finish(bool success, string stage)
        {
            if (success) Debug.Log($"[DEMO] PASS: {stage} after {elapsed:0.0}s");
            else Debug.LogError($"[DEMO] FAIL: {stage} after {elapsed:0.0}s");
            enabled = false;
            Application.Quit(success ? 0 : 1);
        }
    }
}
