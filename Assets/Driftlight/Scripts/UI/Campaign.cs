using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Driftlight
{
    // Lives with the scene HUD. The run itself survives scene changes in GameState.
    public class Campaign : MonoBehaviour
    {
        public enum Page { Gameplay, StartRun, Log, Outfit, Departure, Ending, Loading }
        public static Campaign Instance { get; private set; }
        public static bool Blocked => Cinematic || InMenu || (Instance && Instance.changed == Time.frameCount);
        public Page Current { get; private set; }
        FlightSettings ui;
        GameObject panel;
        int changed = -1;
        string next;
        float previousScale;
        Canvas flightHud;
        GameObject settings;
        GameState.Run saved;
        readonly GameState.Run selection = new GameState.Run();
        Text mode, frameName, finish, flightNote;
        bool confirmNew;
        public static bool Cinematic { get; set; }
        public static bool InMenu => Instance && Instance.Current != Page.Gameplay;

        public void Initialize(Canvas hud)
        {
            Instance = this;
            ui = GetComponent<FlightSettings>();
            flightHud = hud;
            settings = ui.SettingsButton;
            string level = gameObject.scene.name;
            Cinematic = false;
            GameState.EnterLevel(level);
            AdaptiveMusic.Ensure();
            if (level == "Space" && !GameState.Started)
            {
                if (DemoMode.StartScene == "Space") GameState.Begin(selection);
                else if (string.IsNullOrEmpty(DemoMode.StartScene)) ShowHangar();
            }
        }

        void ShowHangar()
        {
            saved = GameState.ReadSave();
            Current = Page.StartRun;
            changed = Time.frameCount;
            previousScale = Time.timeScale;
            Time.timeScale = 0;
            CursorLock.SetLocked(false);
            flightHud.enabled = false;
            settings.SetActive(false);
            var backdrop = FlightSettings.Image(ui.CanvasRoot, "Hangar", Vector2.zero, Vector2.zero, new Color(.01f, .018f, .045f, .18f));
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            panel = backdrop.gameObject;
            var plate = FlightSettings.Image(panel.transform, "Navigation", new Vector2(-360, 0), new Vector2(800, 858), new Color(.02f,.042f,.08f,.94f));
            plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(.25f, .5f);
            plate.rectTransform.anchoredPosition = new Vector2(24, 0);
            var t = plate.transform;
            FlightSettings.Image(t, "Line", new Vector2(-346, 360), new Vector2(8, 22), Hud.Amber);
            Header(t, "S E R E N     /     O U T E R   S Y S T E M", 360, 18, Hud.Amber, 22);
            Header(t, "D R I F T L I G H T", 291, 58, Color.white);
            Header(t, "A silent system. Three fragments. One voice calling you home.", 225, 21, Hud.Accent);
            mode = Option(t, 142, CycleMode);
            frameName = Option(t, 74, CycleFrame);
            finish = Option(t, 6, CyclePaint);
            flightNote = Header(t, "", -54, 20, Color.white);
            Primary(t, "[ENTER]     NEW FLIGHT", -129, Advance, Hud.Accent);
            if (saved != null)
                Primary(t, $"[C]     CONTINUE     /     {saved.level.ToUpperInvariant()}     /     {saved.fragments} OF 3", -202, Resume, Hud.Violet);
            else Header(t, "Your progress saves automatically at checkpoints.", -202, 20, Hud.Violet);
            Header(t, "Mouse or arrows to steer     /     W to thrust     /     J or click to fire", -278, 20, Color.white);
            Header(t, "Esc to pause     /     V to toggle music", -314, 20, Color.white);
            ui.Button(t, "QUIT", new Vector2(-276, -375), new Vector2(150, 44), Quit);
            RefreshOptions();
            Debug.Log($"[CAMPAIGN] Hangar   continue={saved != null}");
        }

        Text Header(Transform t, string title, float y, int size, Color color, float indent = 0)
        {
            var text = ui.Label(t, title, new Vector2(indent, y), new Vector2(700, 78), size, color);
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        Text Option(Transform t, float y, UnityEngine.Events.UnityAction action)
        {
            var button = ui.Button(t, "", new Vector2(0,y), new Vector2(700,58), action);
            var text = button.GetComponentInChildren<Text>();
            text.alignment = TextAnchor.MiddleLeft;
            text.rectTransform.sizeDelta = new Vector2(648, 54);
            return text;
        }

        void Primary(Transform t, string title, float y, UnityEngine.Events.UnityAction action, Color tint)
        {
            var button = ui.Button(t, title, new Vector2(0,y), new Vector2(700,59), action);
            button.image.color = tint;
            var text = button.GetComponentInChildren<Text>();
            text.color = new Color(.016f,.035f,.073f);
            text.fontStyle = FontStyle.Bold;
        }

        public void CycleMode() { selection.mode = (GameState.Mode)(((int)selection.mode + 1) % 3); RefreshOptions(); }
        public void CycleFrame() { selection.frame = (GameState.Frame)(((int)selection.frame + 1) % 3); RefreshOptions(); }
        public void CyclePaint() { selection.paint = (GameState.Paint)(((int)selection.paint + 1) % 3); RefreshOptions(); }

        void RefreshOptions()
        {
            confirmNew = false;
            mode.text = $"[D]     DIFFICULTY        /       {selection.mode.ToString().ToUpperInvariant()}";
            frameName.text = $"[S]     AIRFRAME           /       {selection.frame.ToString().ToUpperInvariant()}";
            finish.text = $"[P]     PAINT                 /       {selection.paint.ToString().ToUpperInvariant()}";
            finish.color = ShipOutfit.ColorFor(selection.paint);
            flightNote.text = selection.frame == GameState.Frame.Atlas ? "Heavy frame    /    155 hull, 18% slower" :
                selection.frame == GameState.Frame.Kestrel ? "Interceptor    /    80 hull, 25% tighter turns" : "Balanced frame    /    100 hull, standard handling";
            if (ShipController.Player) ShipOutfit.Paint(ShipController.Player.visual, selection.paint);
        }

        public void Resume()
        {
            if (saved == null || Current != Page.StartRun) return;
            GameState.Begin(saved, true);
            Close(Page.Loading);
            Debug.Log($"[RUN] Continuing {saved.level} pad={saved.pad} tuned={saved.tuned}");
            SceneManager.LoadScene(saved.level);
        }

        void OnDestroy()
        {
            if (panel) Time.timeScale = previousScale;
            if (Instance == this) Instance = null;
        }

        void Open(Page page, string title, string kicker, string body)
        {
            if (!panel) previousScale = Time.timeScale;
            else { panel.SetActive(false); Destroy(panel); }
            Current = page;
            changed = Time.frameCount;
            Time.timeScale = 0f;
            CursorLock.SetLocked(false);
            flightHud.enabled = false;
            settings.SetActive(false);

            var shade = FlightSettings.Image(ui.CanvasRoot, "Transmission", Vector2.zero, Vector2.zero, new Color(0.008f, 0.018f, 0.055f, 0.58f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            panel = shade.gameObject;
            var frame = FlightSettings.Image(panel.transform, "Console", Vector2.zero, new Vector2(1020, 620), new Color(0.027f, 0.055f, 0.103f, 0.94f));
            Transform t = frame.transform;
            FlightSettings.Image(t, "Signal", new Vector2(0, 308), new Vector2(1020, 4), Hud.Violet);
            ui.Label(t, kicker, new Vector2(0, 241), new Vector2(940, 40), 21, Hud.Violet);
            ui.Label(t, title, new Vector2(0, 165), new Vector2(940, 80), 49, Hud.Accent);
            var copy = ui.Label(t, body, new Vector2(0, page == Page.Outfit ? 84 : -9), new Vector2(890, 244), 25, Color.white);
            copy.lineSpacing = 1.24f;
            copy.verticalOverflow = VerticalWrapMode.Overflow;
            Debug.Log($"[CAMPAIGN] {page} | fragments={GameState.FragmentsFound} salvage={GameState.Salvage}");
        }

        void ActionButton(string label, float y, UnityEngine.Events.UnityAction action)
        {
            var button = ui.Button(panel.transform, label, new Vector2(0, y), new Vector2(756, 53), action);
            var colors = button.colors;
            colors.highlightedColor = new Color(0.6f, 1f, 1f);
            button.colors = colors;
        }

        void Close(Page page)
        {
            panel.SetActive(false);
            Destroy(panel);
            panel = null;
            Time.timeScale = previousScale;
            Current = page;
            changed = Time.frameCount;
            flightHud.enabled = page == Page.Gameplay;
            settings.SetActive(page == Page.Gameplay);
            CursorLock.SetLocked(!DemoMode.Autoplay && page == Page.Gameplay && PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 0);
        }

        public void ReadFragment(string title, string log)
        {
            int count = GameState.FragmentsFound;
            next = count == 1 ? "Cinder" : "Source";
            string speaker = count == 1 ? "VERDANCE    /    THE GARDENER" : count == 2 ? "CINDER    /    THE FORGE-KEEPER" : "THE SOURCE    /    YOUR MOTHER";
            Open(Page.Log, title, speaker, log);
            ActionButton(count == 3 ? "[ENTER]    LEAVE THE SYSTEM" : "[ENTER]    PREPARE FOR " + next.ToUpperInvariant(), -212, Advance);
        }

        void Update()
        {
            if (Current == Page.Gameplay && GameState.Started) GameState.Current.seconds += Time.deltaTime;
            if (Current == Page.StartRun && ShipController.Player && Time.frameCount == changed + 1)
                ShipOutfit.Paint(ShipController.Player.visual, selection.paint);
            if (!panel || Time.frameCount == changed || DemoMode.Autoplay || !Application.isFocused) return;
            var keys = Keyboard.current;
            if (keys == null) return;
            if (Current == Page.StartRun)
            {
                if (keys.cKey.wasPressedThisFrame) { Resume(); return; }
                if (keys.dKey.wasPressedThisFrame) CycleMode();
                if (keys.sKey.wasPressedThisFrame) CycleFrame();
                if (keys.pKey.wasPressedThisFrame) CyclePaint();
            }
            if (Current == Page.Outfit)
            {
                if (keys.digit1Key.wasPressedThisFrame) Choose(GameState.Upgrade.Shields);
                else if (keys.digit2Key.wasPressedThisFrame) Choose(GameState.Upgrade.Blasters);
                else if (keys.digit3Key.wasPressedThisFrame) Choose(GameState.Upgrade.Boost);
                else if (keys.fKey.wasPressedThisFrame) Advance();
            }
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) Advance();
        }

        public void Advance()
        {
            if (changed == Time.frameCount) return;
            switch (Current)
            {
                case Page.StartRun:
                    if (saved != null && !confirmNew)
                    {
                        confirmNew = true;
                        flightNote.text = "Replace your checkpoint? Select New Flight again to confirm.";
                        changed = Time.frameCount;
                        return;
                    }
                    GameState.Begin(selection);
                    Close(Page.Gameplay);
                    break;
                case Page.Log:
                    if (GameState.FragmentsFound == 3)
                    {
                        Close(Page.Departure);
                        StartCoroutine(Depart());
                        return;
                    }
                    Open(Page.Outfit, "NEXT STOP    /    " + next.ToUpperInvariant(), $"SHIPYARD    /    {GameState.Salvage} SALVAGE",
                        $"Spend {GameState.UpgradeCost} salvage on one upgrade for the final fight, or fly on.");
                    if (GameState.Salvage >= GameState.UpgradeCost)
                    {
                        ActionButton("[1]    SHIELDS     /     +40 capacity", 6, () => Choose(GameState.Upgrade.Shields));
                        ActionButton("[2]    BLASTERS     /     +35% fire rate", -65, () => Choose(GameState.Upgrade.Blasters));
                        ActionButton("[3]    BOOST     /     +30% speed and faster recharge", -136, () => Choose(GameState.Upgrade.Boost));
                    }
                    ActionButton("[F]    CONTINUE WITHOUT UPGRADING", -232, Advance);
                    break;
                case Page.Outfit:
                    Close(Page.Loading);
                    StartCoroutine(Travel());
                    break;
                case Page.Ending:
                    Close(Page.Loading);
                    GameState.Begin(new GameState.Run { mode = GameState.Current.mode, frame = GameState.Current.frame, paint = GameState.Current.paint }, true);
                    SceneManager.LoadScene("Space");
                    break;
            }
        }

        public void Choose(GameState.Upgrade type)
        {
            if (Current != Page.Outfit || changed == Time.frameCount || !GameState.Purchase(type)) return;
            Debug.Log($"[CAMPAIGN] Installed {type}");
            Advance();
        }

        IEnumerator Travel()
        {
            Sfx.Play2D(Sfx.WarpCharge, .5f);
            var cam = Camera.main;
            var rest = cam.transform.position;
            var start = cam.transform.rotation;
            for (float t = 0; t < 2.45f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t/2.45f);
                cam.transform.position = rest + Vector3.up * (k*k*68f);
                cam.transform.rotation = Quaternion.Slerp(start, Quaternion.Euler(44,start.eulerAngles.y + 56,0), k);
                cam.fieldOfView = 70f + k*k*34;
                yield return null;
            }
            ScreenFader.FadeTo(Color.white, .6f);
            yield return new WaitForSeconds(.65f);
            SceneManager.LoadScene(next);
        }

        IEnumerator Depart()
        {
            var ship = ShipController.Player;
            Vector3 direction = ship.transform.forward;
            ship.Body.detectCollisions = false;
            ship.velocityOverride = direction * 230f;
            Sfx.Play2D(Sfx.Song);
            yield return new WaitForSeconds(2.5f);
            ScreenFader.FadeTo(Color.white, 1.5f);
            yield return new WaitForSeconds(1.6f);
            ScreenFader.FadeFrom(Color.white, 2f);
            GameState.Complete();
            var run = GameState.Current;
            Debug.Log($"[RUN] Completed {run.mode}   points={run.Score} rank={run.Rank} kills={run.kills} hits={run.hits}/{run.shots} caches={run.Finds} retries={run.retries}");
            Open(Page.Ending, $"RANK   {run.Rank}     /     {run.Score:N0} PTS", "JOURNEY COMPLETE    /    3 OF 3 FRAGMENTS",
                $"The system lights up behind you. The signal stops calling. It sings.\n\n" +
                $"{run.mode}    /    {run.frame}    /    {(int)run.seconds/60:00}m {(int)run.seconds%60:00}s    /    {run.retries} retries\n" +
                $"{run.kills} defeated    /    {run.Accuracy}% accuracy    /    {run.Finds} of 4 hidden echoes\n\n" +
                "Miguel Reese     /     Mark Guggenheim     /     Enzo Weiss");
            ActionButton("[ENTER]    PLAY AGAIN", -176, Advance);
            ActionButton("HANGAR    /    CHANGE SHIP OR DIFFICULTY", -242, () =>
            {
                Close(Page.Loading);
                GameState.ReturnToMenu();
                SceneManager.LoadScene("Space");
            });
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
