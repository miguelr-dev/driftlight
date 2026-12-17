using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Driftlight
{
    /// <summary>Paused settings overlay with saved trackpad sensitivity and steering mode.</summary>
    public class FlightSettings : MonoBehaviour
    {
        public static FlightSettings Instance { get; private set; }
        public bool IsOpen { get; private set; }
        internal Transform CanvasRoot { get; private set; }
        internal GameObject SettingsButton { get; private set; }
        GameObject panel;
        Slider sensitivity;
        Text sensitivityValue, modeLabel, controlsHelp, soundLabel;
        Font font;
        float previousTimeScale;
        CursorLockMode previousCursorMode;
        int openedFrame = -1;
        public bool BlocksInput => Campaign.Blocked || IsOpen || Time.frameCount == openedFrame;

        ShipPlayerInput Input => ShipController.Player ? ShipController.Player.GetComponent<ShipPlayerInput>() : null;

        void Awake()
        {
            Instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObject = new GameObject("Settings Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (!FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("Settings Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var root = CanvasRoot = canvasObject.transform;
            var settingsButton = Button(root, "SETTINGS  [ESC]", new Vector2(0f, 0f), new Vector2(220f, 42f), Toggle);
            SettingsButton = settingsButton.gameObject;
            var buttonRect = (RectTransform)settingsButton.transform;
            buttonRect.anchorMin = buttonRect.anchorMax = buttonRect.pivot = Vector2.one;
            buttonRect.anchoredPosition = new Vector2(-52f, -12f);

            var dimmer = Image(root, "Settings Overlay", Vector2.zero, Vector2.zero, new Color(0f, 0.015f, 0.04f, 0.86f));
            dimmer.rectTransform.anchorMin = Vector2.zero;
            dimmer.rectTransform.anchorMax = Vector2.one;
            panel = dimmer.gameObject;
            var card = Image(panel.transform, "Settings Card", Vector2.zero, new Vector2(720f, 696f), new Color(0.035f, 0.065f, 0.11f, 1f));
            soundLabel = Button(card.transform, GameAudio.Label, new Vector2(0,282), new Vector2(400,48), GameAudio.Toggle).GetComponentInChildren<Text>();
            Label(card.transform, "CONTROL SETTINGS", new Vector2(0f, 202f), new Vector2(640f, 50f), 32, Hud.Accent);
            Label(card.transform, "Adjust your controls. The game is paused.", new Vector2(0f, 156f), new Vector2(640f, 30f), 20, Color.white);
            sensitivityValue = Label(card.transform, "", new Vector2(0f, 95f), new Vector2(640f, 40f), 24, Hud.Accent);

            var track = Image(card.transform, "Sensitivity Slider", new Vector2(0f, 45f), new Vector2(540f, 38f), new Color(0.09f, 0.15f, 0.22f));
            sensitivity = track.gameObject.AddComponent<Slider>();
            sensitivity.minValue = 0.25f;
            sensitivity.maxValue = 4f;
            var fillArea = Rect(track.transform, "Fill Area", Vector2.zero, new Vector2(510f, 8f));
            var fill = Image(fillArea, "Fill", Vector2.zero, Vector2.zero, Hud.Accent);
            fill.raycastTarget = false;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            var handleArea = Rect(track.transform, "Handle Area", Vector2.zero, new Vector2(510f, 38f));
            var handle = Image(handleArea, "Handle", Vector2.zero, new Vector2(24f, 38f), Color.white);
            sensitivity.fillRect = fill.rectTransform;
            sensitivity.handleRect = handle.rectTransform;
            sensitivity.targetGraphic = handle;
            sensitivity.onValueChanged.AddListener(SetSensitivity);
            Label(card.transform, "0.25x   precise                                     4.00x   faster turns", new Vector2(0f, 8f), new Vector2(640f, 28f), 18, Color.white);
            var mode = Button(card.transform, "", new Vector2(0f, -64f), new Vector2(570f, 48f), ToggleMode);
            modeLabel = mode.GetComponentInChildren<Text>();
            controlsHelp = Label(card.transform, "Joystick: push the trackpad to turn, let go to fly straight.\nHold Space to fire. M cycles joystick / look / keyboard.", new Vector2(0f, -125f), new Vector2(650f, 56f), 20, Color.white);
            Button(card.transform, "RESET", new Vector2(-152f, -204f), new Vector2(230f, 48f), ResetSettings);
            Button(card.transform, "RESUME", new Vector2(152f, -204f), new Vector2(230f, 48f), Toggle);
            Button(card.transform, "HANGAR    /    KEEP LAST CHECKPOINT", new Vector2(0,-267), new Vector2(560,44), () =>
            {
                if (!IsOpen) return;
                Toggle();
                GameState.ReturnToMenu();
                UnityEngine.SceneManagement.SceneManager.LoadScene("Space");
            });
            panel.SetActive(false);
        }

        void Update()
        {
            if (IsOpen && soundLabel) soundLabel.text = GameAudio.Label;
        }

        public void Toggle()
        {
            if (Campaign.Blocked) return;
            openedFrame = Time.frameCount;
            if (!IsOpen)
            {
                previousTimeScale = Time.timeScale;
                previousCursorMode = Cursor.lockState;
                IsOpen = true;
                Time.timeScale = 0f;
                CursorLock.SetLocked(false);
                panel.SetActive(true);
                Refresh();
            }
            else
            {
                IsOpen = false;
                panel.SetActive(false);
                Time.timeScale = previousTimeScale;
                PlayerPrefs.Save();
                bool keyboardOnly = Input ? Input.keyboardSteeringOnly : PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 1;
                CursorLock.SetLocked(Input ? !keyboardOnly : previousCursorMode == CursorLockMode.Locked);
                EventSystem.current?.SetSelectedGameObject(null);
            }
        }

        void SetSensitivity(float value)
        {
            if (Input) Input.SetSensitivity(value);
            else PlayerPrefs.SetFloat(ShipPlayerInput.SensitivityKey, value);
            sensitivityValue.text = $"TRACKPAD / MOUSE SENSITIVITY   {value:0.00}x";
        }

        void ToggleMode()
        {
            if (Input)
            {
                Input.CycleMode();
            }
            else
            {
                bool keyboardOnly = PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 1;
                PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, keyboardOnly ? 0 : 1);
            }
            Refresh();
        }

        void ResetSettings()
        {
            SetSensitivity(1f);
            if (Input)
            {
                Input.SetKeyboardMode(false);
                Input.SetJoystickMode(true);
            }
            else
            {
                PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, 0);
                PlayerPrefs.SetInt(ShipPlayerInput.JoystickModeKey, 1);
            }
            Refresh();
        }

        void Refresh()
        {
            controlsHelp.text = "Joystick: push the trackpad to turn, let go to fly straight.\nSpace fires, double-tap W boosts. M cycles joystick / look / keyboard.";
            float value = Input ? Input.SensitivityMultiplier : PlayerPrefs.GetFloat(ShipPlayerInput.SensitivityKey, 1f);
            sensitivity.SetValueWithoutNotify(value);
            sensitivityValue.text = $"TRACKPAD / MOUSE SENSITIVITY   {value:0.00}x";
            bool keyboardOnly = Input ? Input.keyboardSteeringOnly : PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 1;
            modeLabel.text = Input
                ? $"STEERING: {Input.ModeName}   (click to change)"
                : keyboardOnly ? "LOOK: KEYBOARD ONLY   (click to change)" : "LOOK: TRACKPAD / MOUSE   (click to change)";
        }

        void OnDestroy()
        {
            if (IsOpen) Time.timeScale = previousTimeScale;
            if (Instance == this) Instance = null;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Image Image(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var image = Rect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        internal Text Label(Transform parent, string text, Vector2 position, Vector2 size, int fontSize, Color color)
        {
            var label = Rect(parent, text, position, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        internal Button Button(Transform parent, string text, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
        {
            var image = Image(parent, text, position, size, new Color(0.10f, 0.20f, 0.29f, 1f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            Label(image.transform, text, Vector2.zero, size, 21, Color.white);
            return button;
        }
    }
}
