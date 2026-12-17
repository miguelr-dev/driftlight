using UnityEngine;
using UnityEngine.SceneManagement;

namespace Driftlight
{
    // Exercise the same checkpoints, flight physics, crosshair aiming and damage as the game.
    public sealed class DemoDirector : MonoBehaviour
    {
        float elapsed, onPage;
        Campaign.Page lastPage;
        bool replay, forcedLoss, checkedLoss, resumed;
        int observed, sectorLoads;
        EncounterDirector field;

        void OnEnable() => SceneManager.sceneLoaded += Loaded;
        void OnDisable() => SceneManager.sceneLoaded -= Loaded;

        void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (!GameAudio.Muted) { Finish(false,"gameplay was not muted"); return; }
            Debug.Log("[TEST] Master output muted");
            var ship = ShipController.Player;
            field = FindAnyObjectByType<EncounterDirector>();
            if (scene.name != "Space" || !ship || !field) { Finish(false,"non-flight scene"); return; }
            if (replay)
            {
                if (DemoMode.SaveTest) GameState.ClearSave();
                Finish(GameState.Current.cleared==0 && GameState.Current.kills==0 && Time.timeScale>0 && !Campaign.Blocked,"replay reset");
                return;
            }
            ship.GetComponent<ShipPlayerInput>().enabled=false;
            ship.gameObject.AddComponent<ShipAutopilot>();
            var cursor=FindAnyObjectByType<CursorLock>();
            if (cursor) cursor.enabled=false;
            var run = GameState.Current;
            if (run.cleared!=observed || run.kills!=GameState.ClearedKills(observed)) { Finish(false,"invalid checkpoint"); return; }
            if (forcedLoss && !checkedLoss)
            {
                checkedLoss = run.cleared==4 && run.retries>=1;
                if (!checkedLoss) { Finish(false,"wrong retry"); return; }
                Debug.Log("[TEST] Restored orbit 2 wave 2 after loss");
            }
            if (run.Sector==sectorLoads) sectorLoads++;
            else if (run.Sector!=sectorLoads-1) Finish(false,"unexpected orbit");
        }

        void Update()
        {
            float step=DemoMode.Verify ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            elapsed+=step;
            if (elapsed>2400) { Finish(false,"timeout"); return; }
            var run=GameState.Current;
            if (run.cleared!=observed)
            {
                if (run.cleared!=observed+1 || run.kills!=GameState.ClearedKills(run.cleared) || EnemyDrone.Active.Count!=0)
                { Finish(false,"wave skipped"); return; }
                observed=run.cleared;
                if (DemoMode.Test=="-verifySave" && observed==7)
                { Finish(GameState.ReadSave()?.cleared==7,"saved orbit 3 wave 2"); return; }
            }
            if (DemoMode.Test=="-verifyRecovery" && !forcedLoss && run.cleared==4 && field.Fighting && run.kills>GameState.ClearedKills(4))
            {
                forcedLoss=true;
                var ship=ShipController.Player;
                ship.GetComponent<Health>().TakeDamage(10000,ship.transform.position);
            }
            var menu=Campaign.Instance;
            if (!menu) return;
            if (menu.Current!=lastPage) { lastPage=menu.Current; onPage=0; }
            onPage+=step;
            if (onPage < (DemoMode.CaptureFolder != null ? 3f : DemoMode.Verify ? .45f : 4)) return;
            if (lastPage==Campaign.Page.StartRun)
            {
                if (DemoMode.Test=="-verifyResume" && !resumed)
                {
                    if (GameState.ReadSave()?.cleared!=7) { Finish(false,"missing save"); return; }
                    observed=7; sectorLoads=2; resumed=true;
                    menu.Resume();
                }
                else menu.Advance();
            }
            if (lastPage==Campaign.Page.Ending && !replay)
            {
                if (observed!=12 || run.kills!=54 || sectorLoads!=4 || (DemoMode.Test=="-verifyRecovery" && !checkedLoss)
                    || (DemoMode.SaveTest && GameState.ReadSave()!=null)) { Finish(false,"incomplete run"); return; }
                Debug.Log($"[TEST] Verified 12 waves, 54 fighters, {run.retries} retries");
                replay=true;
                menu.Advance();
            }
        }

        void Finish(bool success,string message)
        {
            if (success) Debug.Log($"[TEST] PASS {message} after {elapsed:0.0}s");
            else Debug.LogError($"[TEST] FAIL {message} after {elapsed:0.0}s");
            enabled=false;
            Application.Quit(success?0:1);
        }
    }
}
