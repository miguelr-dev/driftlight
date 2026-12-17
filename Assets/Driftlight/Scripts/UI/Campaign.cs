using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Driftlight
{
    public sealed class Campaign : MonoBehaviour
    {
        public enum Page { Gameplay, StartRun, Ending, Loading }
        public static Campaign Instance { get; private set; }
        public static bool Blocked => Instance && (Instance.Current != Page.Gameplay || Instance.changed == Time.frameCount);
        public Page Current { get; private set; }
        int changed = -1;
        FlightSettings ui;
        Canvas flightHud;
        GameObject panel;
        GameState.Run saved;
        Text note, soundLabel;
        bool confirmNew;

        public void Initialize(Canvas hud)
        {
            Instance = this;
            ui = GetComponent<FlightSettings>();
            flightHud = hud;
            AdaptiveMusic.Ensure();
            if (GameState.Started) return;
            saved = GameState.ReadSave();
            var t = Open(Page.StartRun);
            Label(t, "O R B I T A L     /     F I G H T E R    W I N G", 342, 19, Hud.Amber);
            Label(t, "D R I F T L I G H T", 278, 56, Color.white);
            Label(t, "Four planets. Three waves each. Stay in the fight.", 218, 24, Hud.Accent);
            Label(t,"THREAT",190,15,Hud.Accent,565);
            for (int i = 0; i < GameState.Planets; i++)
            {
                float y = 152 - i*51;
                Label(t,$"0{i+1}     {GameState.Names[i]}",y,21,Color.white);
                Label(t,GameState.Sites[i],y,20,new Color(.66f,.78f,.88f),242);
                for (int j=0; j<4; j++)
                    FlightSettings.Image(t,"Threat",new Vector2(227+j*30,y),new Vector2(22,10),
                        j<=i ? Color.Lerp(Hud.Accent,Hud.Warning,i/3f) : new Color(.13f,.2f,.27f));
            }
            note = Label(t, saved == null ? "Checkpoint after every wave" : "Saved flight available", -62, 20, Hud.Amber);
            Action(t, "[ENTER]     LAUNCH", -124, Advance, Hud.Accent);
            if (saved != null)
                Action(t,$"[C]     CONTINUE    /    {GameState.Names[saved.Sector]}    /    WAVE {saved.Wave+1}",-194,Resume,Hud.Violet);
            else Label(t,"Automatic jump after each third wave",-194,20,Color.white);
            Label(t,"Trackpad to steer     /     W to fly, double-tap to boost     /     Space to fire",-268,20,Color.white);
            Label(t,"Esc to pause",-306,20,Color.white);
            soundLabel = ui.Button(t,GameAudio.Label,new Vector2(193,-366),new Vector2(310,44),GameAudio.Toggle).GetComponentInChildren<Text>();
            ui.Button(t,"QUIT",new Vector2(-276,-366),new Vector2(150,44),Quit);
        }

        Transform Open(Page page)
        {
            Current = page;
            changed = Time.frameCount;
            Time.timeScale = 0;
            CursorLock.SetLocked(false);
            flightHud.enabled = false;
            ui.SettingsButton.SetActive(false);
            var shade = FlightSettings.Image(ui.CanvasRoot,"Flight menu",Vector2.zero,Vector2.zero,new Color(.008f,.018f,.05f,.22f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            panel = shade.gameObject;
            var plate = FlightSettings.Image(panel.transform,"Navigation",Vector2.zero,new Vector2(800,846),new Color(.014f,.035f,.065f,.95f));
            if (page == Page.StartRun)
            {
                plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(.25f,.5f);
                plate.rectTransform.anchoredPosition = new Vector2(24,0);
            }
            FlightSettings.Image(plate.transform,"Stripe",new Vector2(0,421),new Vector2(800,4),Hud.Accent);
            return plate.transform;
        }

        Text Label(Transform t,string value,float y,int size,Color color,float x=0)
        {
            var label = ui.Label(t,value,new Vector2(x/2,y),new Vector2(700-x,64),size,color);
            label.alignment = TextAnchor.MiddleLeft;
            return label;
        }

        void Action(Transform t,string title,float y,UnityEngine.Events.UnityAction action,Color tint)
        {
            var button = ui.Button(t,title,new Vector2(0,y),new Vector2(700,57),action);
            button.image.color = tint;
            var text = button.GetComponentInChildren<Text>();
            text.color = new Color(.02f,.04f,.07f);
            text.fontStyle = FontStyle.Bold;
        }

        void Close(bool reload)
        {
            if (!panel) return;
            panel.SetActive(false);
            Destroy(panel);
            Time.timeScale = 1;
            Current = reload ? Page.Loading : Page.Gameplay;
            changed = Time.frameCount;
            if (reload) { SceneManager.LoadScene("Space"); return; }
            flightHud.enabled = true;
            ui.SettingsButton.SetActive(true);
            CursorLock.SetLocked(!DemoMode.Autoplay && PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey,0)==0);
        }

        void Update()
        {
            if (soundLabel) soundLabel.text = GameAudio.Label;
            if (Current == Page.Gameplay && GameState.Started) GameState.Current.seconds += Time.deltaTime;
            if (!panel || Time.frameCount == changed || DemoMode.Autoplay || !Application.isFocused) return;
            var k = Keyboard.current;
            if (k == null) return;
            if (k.cKey.wasPressedThisFrame) Resume();
            else if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Advance();
        }

        public void Resume()
        {
            if (saved == null || Current != Page.StartRun) return;
            GameState.Begin(saved);
            Close(true);
        }

        public void Advance()
        {
            if (changed == Time.frameCount) return;
            if (Current == Page.StartRun && saved != null && !confirmNew)
            {
                confirmNew = true;
                changed = Time.frameCount;
                note.text = "Launch again to replace the saved flight, or press C to continue.";
                return;
            }
            if (Current != Page.StartRun && Current != Page.Ending) return;
            GameState.Begin(new GameState.Run());
            Close(Current == Page.Ending);
        }

        public void Victory()
        {
            var run = GameState.Current;
            var t = Open(Page.Ending);
            Label(t,"D R I F T L I G H T    /    FLIGHT REPORT",342,20,Hud.Amber);
            Label(t,"ALL ORBITS CLEAR",267,55,Color.white);
            Label(t,"04 PLANETS      /      12 WAVES",193,25,Hud.Accent);
            Label(t,$"{run.Score:N0}   PTS",92,54,Hud.Amber);
            Label(t,$"{run.kills} fighters down      /      {run.Accuracy}% accuracy",15,28,Color.white);
            Label(t,$"{(int)run.seconds/60:00}m {(int)run.seconds%60:00}s      /      {run.retries} retries",-52,24,Hud.Accent);
            Action(t,"[ENTER]     FLY AGAIN",-174,Advance,Hud.Accent);
            Action(t,"HANGAR",-246,()=> { GameState.ReturnToMenu(); Close(true); },Hud.Violet);
            ui.Button(t,"QUIT",new Vector2(-276,-350),new Vector2(150,44),Quit);
            Debug.Log($"[FLIGHT] VICTORY waves={run.cleared} kills={run.kills} retries={run.retries} shots={run.shots} hits={run.hits}");
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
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
