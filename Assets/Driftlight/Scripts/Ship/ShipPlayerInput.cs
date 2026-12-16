using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    /// <summary>
    /// Reads trackpad/mouse or keyboard steering, with saved settings and a keyboard fire button.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ShipController))]
    public class ShipPlayerInput : MonoBehaviour
    {
        [Tooltip("How far one pixel of mouse movement pushes the virtual stick.")]
        public float mouseSensitivity = 0.0032f;
        [Tooltip("How fast the virtual stick drifts back to centre (per second).")]
        public float stickRecenter = 1.6f;
        public bool invertY;
        [Tooltip("Ignore mouse motion so trackpad palm movement cannot turn the ship. M toggles this in flight.")]
        public bool keyboardSteeringOnly;
        public const string SensitivityKey = "Driftlight.MouseSensitivity";
        public const string KeyboardModeKey = "Driftlight.KeyboardSteering";
        public float SensitivityMultiplier { get; private set; } = 1f;
        [Range(0.1f, 1f)] public float keyboardTurnStrength = 0.75f;
        public float keyboardSteerResponse = 5f;
        Vector2 mouseStick;
        Vector2 keyboardStick;

        /// <summary>Current virtual stick position (-1..1); the HUD draws it as the aim cursor.</summary>
        public Vector2 Stick { get; private set; }

        ShipController ship;
        Blaster[] blasters;
        WarpDrive warpDrive;

        void Awake()
        {
            ship = GetComponent<ShipController>();
            blasters = GetComponentsInChildren<Blaster>();
            warpDrive = GetComponent<WarpDrive>();
            SensitivityMultiplier = Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), 0.25f, 4f);
            keyboardSteeringOnly = PlayerPrefs.GetInt(KeyboardModeKey, 0) == 1;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || !Application.isFocused || !ship.ControlsEnabled || (FlightSettings.Instance && FlightSettings.Instance.BlocksInput))
            {
                ClearInput();
                return;
            }
            if (keyboard.mKey.wasPressedThisFrame)
            {
                SetKeyboardMode(!keyboardSteeringOnly);
                CursorLock.SetLocked(!keyboardSteeringOnly);
            }

            bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
            Vector2 delta = !keyboardSteeringOnly && cursorLocked && mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            if (invertY) delta.y = -delta.y;
            mouseStick = Vector2.ClampMagnitude(mouseStick + delta * mouseSensitivity * SensitivityMultiplier, 1f);
            mouseStick = Vector2.MoveTowards(mouseStick, Vector2.zero, stickRecenter * Time.deltaTime);

            Vector2 arrows = new Vector2(Axis(keyboard.rightArrowKey.isPressed, keyboard.leftArrowKey.isPressed),
                Axis(keyboard.upArrowKey.isPressed, keyboard.downArrowKey.isPressed));
            keyboardStick = Vector2.MoveTowards(keyboardStick, Vector2.ClampMagnitude(arrows, 1f) * keyboardTurnStrength,
                keyboardSteerResponse * Time.deltaTime);
            bool keyboardTurning = keyboardSteeringOnly || arrows != Vector2.zero || keyboardStick.sqrMagnitude > 0.0001f;
            if (keyboardTurning) mouseStick = Vector2.zero;
            Stick = keyboardTurning ? keyboardStick : mouseStick;
            ship.steer = Stick;
            ship.thrust = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
            ship.strafe = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
            ship.lift = Axis(keyboard.spaceKey.isPressed, keyboard.leftCtrlKey.isPressed);
            ship.roll = Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);
            ship.boost = keyboard.leftShiftKey.isPressed;

            bool fire = keyboard.jKey.isPressed || (cursorLocked && mouse != null && mouse.leftButton.isPressed);
            foreach (var blaster in blasters) blaster.triggerHeld = fire;

            if (warpDrive) warpDrive.chargeHeld = keyboard.fKey.isPressed;
        }

        public void SetSensitivity(float value)
        {
            SensitivityMultiplier = Mathf.Clamp(value, 0.25f, 4f);
            PlayerPrefs.SetFloat(SensitivityKey, SensitivityMultiplier);
            mouseStick = Vector2.zero;
        }

        public void SetKeyboardMode(bool keyboardOnly)
        {
            keyboardSteeringOnly = keyboardOnly;
            PlayerPrefs.SetInt(KeyboardModeKey, keyboardOnly ? 1 : 0);
            ClearInput();
        }

        void ClearInput()
        {
            Stick = mouseStick = keyboardStick = Vector2.zero;
            ship.steer = Vector2.zero;
            ship.thrust = ship.strafe = ship.lift = ship.roll = 0f;
            ship.boost = false;
            foreach (var blaster in blasters) blaster.triggerHeld = false;
            if (warpDrive) warpDrive.chargeHeld = false;
        }

        void OnDisable()
        {
            if (ship) ClearInput();
        }

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
