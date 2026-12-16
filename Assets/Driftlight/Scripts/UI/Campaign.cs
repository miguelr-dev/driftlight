using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Driftlight
{
    // Lives with the scene HUD. The run itself survives scene changes in GameState.
    public class Campaign : MonoBehaviour
    {
        public enum Page { Gameplay, StartRun, Log, Outfit, Departure, Ending, Loading }
        public static Campaign Instance { get; private set; }
        public static bool Blocked => Instance && (Instance.Current != Page.Gameplay || Instance.changed == Time.frameCount);
        public Page Current { get; private set; }
        FlightSettings ui;
        GameObject panel;
        int changed = -1;
        string next;
        float previousScale;
        Canvas flightHud;
        GameObject settings;

        public void Initialize(Canvas hud)
        {
            Instance = this;
            ui = GetComponent<FlightSettings>();
            flightHud = hud;
            settings = ui.SettingsButton;
            string level = gameObject.scene.name;
            GameState.EnterLevel(level);
            if (level == "Space" && !GameState.Started && string.IsNullOrEmpty(DemoMode.StartScene))
            {
                Open(Page.StartRun, "D R I F T L I G H T", "OUTER SYSTEM    /    THE DRIFT",
                    "A signal is repeating from a silent star system.\nClear the relay and follow it home.\n\nMouse or arrows to steer     /     Hold J or click to fire\nW to thrust     /     S to brake     /     Esc for settings");
                ActionButton("[ENTER]    BEGIN FLIGHT", -176, Advance);
                ActionButton("QUIT", -242, Quit);
            }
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
            if (!panel || Time.frameCount == changed || DemoMode.Autoplay || !Application.isFocused) return;
            var keys = Keyboard.current;
            if (keys == null) return;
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
                    GameState.NewRun();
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
            Sfx.Play2D(Sfx.WarpCharge, 0.5f);
            ScreenFader.FadeTo(Color.white, 1.15f);
            yield return new WaitForSeconds(1.2f);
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
            Open(Page.Ending, "D R I F T L I G H T", "JOURNEY COMPLETE    /    3 OF 3 FRAGMENTS",
                "The system lights up behind you.\nFor the first time in years, the signal changes.\nIt stops calling. It sings.\n\nMiguel Reese     /     Mark Guggenheim     /     Enzo Weiss");
            ActionButton("[ENTER]    PLAY AGAIN", -176, Advance);
            ActionButton("QUIT", -242, Quit);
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
