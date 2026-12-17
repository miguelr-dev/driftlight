using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    /// <summary>
    /// Reads trackpad/mouse or keyboard steering, with saved settings. WASD moves, Space fires,
    /// arrow keys also steer. M cycles three steering modes:
    ///  - Trackpad joystick (default): swiping pushes a virtual stick; the further you push, the harder
    ///    the ship turns. When your finger stops (or lifts) the stick springs back to centre, like
    ///    letting go of a real joystick.
    ///  - Trackpad look: the ship turns exactly as far as your finger moves, like a first-person game.
    ///  - Keyboard only: arrow keys steer and the trackpad is ignored.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ShipController))]
    public class ShipPlayerInput : MonoBehaviour
    {
        [Tooltip("Degrees the ship turns per pixel of mouse/trackpad movement (times the saved sensitivity). " +
                 "A full swipe across a laptop trackpad is about 500 pixels, so 0.18 turns roughly 90 degrees.")]
        public float lookSensitivity = 0.18f;
        [Tooltip("Joystick mode: how far one pixel of trackpad movement pushes the stick (full deflection = 1).")]
        public float joystickSensitivity = 0.004f;
        [Tooltip("Joystick mode: stick positions closer to the middle than this count as flying straight.")]
        [Range(0f, 0.3f)] public float joystickDeadzone = 0.08f;
        [Tooltip("Joystick mode: seconds without trackpad movement before the stick springs back (a Mac trackpad can't report a lifted finger, only movement).")]
        public float joystickReleaseDelay = 0.12f;
        [Tooltip("Joystick mode: how fast the stick springs back to centre once released (full deflection per second).")]
        public float joystickReturnSpeed = 4f;
        [Tooltip("Joystick mode (spring-back stick) instead of look mode (turn only while the finger moves).")]
        public bool trackpadJoystick = true;
        public bool invertY;
        [Tooltip("Ignore mouse motion so trackpad palm movement cannot turn the ship. M toggles this in flight.")]
        public bool keyboardSteeringOnly;
        public const string SensitivityKey = "Driftlight.MouseSensitivity";
        public const string KeyboardModeKey = "Driftlight.KeyboardSteering";
        public const string JoystickModeKey = "Driftlight.TrackpadJoystick";
        public float SensitivityMultiplier { get; private set; } = 1f;
        [Range(0.1f, 1f)] public float keyboardTurnStrength = 0.75f;
        public float keyboardSteerResponse = 5f;
        Vector2 keyboardStick;
        Vector2 trackpadStick;
        float lastPointerMove = -1f;
        [Tooltip("Two W presses within this many seconds start a boost that lasts while W is held.")]
        public float doubleTapWindow = 0.3f;
        float lastForwardTap = -1f;
        bool boostLatched;

        public string ModeName => keyboardSteeringOnly ? "KEYBOARD ONLY" : trackpadJoystick ? "TRACKPAD JOYSTICK" : "TRACKPAD LOOK";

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
            trackpadJoystick = PlayerPrefs.GetInt(JoystickModeKey, 1) == 1;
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
                CycleMode();
                CursorLock.SetLocked(!keyboardSteeringOnly);
                Hud.Instance?.ShowTitle("STEERING", ModeName, 1.6f);
            }

            bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
            Vector2 delta = !keyboardSteeringOnly && cursorLocked && mouse != null ? mouse.delta.ReadValue() : Vector2.zero;
            if (invertY) delta.y = -delta.y;
            if (trackpadJoystick)
            {
                // Push the stick while the finger moves; spring back to centre once it stops or lifts.
                if (delta.sqrMagnitude > 0.25f) lastPointerMove = Time.unscaledTime;
                trackpadStick = Vector2.ClampMagnitude(trackpadStick + delta * joystickSensitivity * SensitivityMultiplier, 1f);
                if (Time.unscaledTime - lastPointerMove > joystickReleaseDelay)
                    trackpadStick = Vector2.MoveTowards(trackpadStick, Vector2.zero, joystickReturnSpeed * Time.unscaledDeltaTime);
            }
            else
            {
                // Look mode: turn by exactly how far the pointer moved.
                ship.lookDegrees += delta * lookSensitivity * SensitivityMultiplier;
            }

            // Arrow keys: steady turning while held; they take over from (and re-centre) the trackpad stick.
            Vector2 arrows = new Vector2(Axis(keyboard.rightArrowKey.isPressed, keyboard.leftArrowKey.isPressed),
                Axis(keyboard.upArrowKey.isPressed, keyboard.downArrowKey.isPressed));
            if (arrows != Vector2.zero) trackpadStick = Vector2.zero;
            keyboardStick = Vector2.MoveTowards(keyboardStick, Vector2.ClampMagnitude(arrows, 1f) * keyboardTurnStrength,
                keyboardSteerResponse * Time.deltaTime);
            bool arrowsSteering = keyboardStick.sqrMagnitude > 0.0001f;
            Stick = arrowsSteering ? keyboardStick : trackpadStick;
            ship.steer = arrowsSteering ? keyboardStick : ApplyDeadzone(trackpadStick);
            ship.thrust = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
            ship.strafe = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
            ship.lift = Axis(keyboard.rKey.isPressed, keyboard.cKey.isPressed);
            ship.roll = Axis(keyboard.eKey.isPressed, keyboard.qKey.isPressed);
            // Boost: double-tap W and keep holding it (Shift also works).
            if (keyboard.wKey.wasPressedThisFrame)
            {
                boostLatched = Time.unscaledTime - lastForwardTap < doubleTapWindow;
                lastForwardTap = Time.unscaledTime;
            }
            if (!keyboard.wKey.isPressed) boostLatched = false;
            ship.boost = boostLatched || keyboard.leftShiftKey.isPressed;

            // Space fires (thumb on a laptop, left hand on WASD, right hand on the trackpad); a click fires too.
            bool fire = keyboard.spaceKey.isPressed || (cursorLocked && mouse != null && mouse.leftButton.isPressed);
            foreach (var blaster in blasters) blaster.triggerHeld = fire;

            if (warpDrive) warpDrive.chargeHeld = keyboard.fKey.isPressed;
        }

        public void SetSensitivity(float value)
        {
            SensitivityMultiplier = Mathf.Clamp(value, 0.25f, 4f);
            PlayerPrefs.SetFloat(SensitivityKey, SensitivityMultiplier);
        }

        /// <summary>Trackpad joystick, then trackpad look, then keyboard only, then back.</summary>
        public void CycleMode()
        {
            if (keyboardSteeringOnly)
            {
                SetKeyboardMode(false);
                SetJoystickMode(true);
            }
            else if (trackpadJoystick)
            {
                SetJoystickMode(false);
            }
            else
            {
                SetKeyboardMode(true);
            }
        }

        public void SetJoystickMode(bool joystick)
        {
            trackpadJoystick = joystick;
            PlayerPrefs.SetInt(JoystickModeKey, joystick ? 1 : 0);
            ClearInput();
        }

        Vector2 ApplyDeadzone(Vector2 stick)
        {
            float magnitude = stick.magnitude;
            if (magnitude <= joystickDeadzone) return Vector2.zero;
            return stick / magnitude * ((magnitude - joystickDeadzone) / (1f - joystickDeadzone));
        }

        public void SetKeyboardMode(bool keyboardOnly)
        {
            keyboardSteeringOnly = keyboardOnly;
            PlayerPrefs.SetInt(KeyboardModeKey, keyboardOnly ? 1 : 0);
            ClearInput();
        }

        void ClearInput()
        {
            Stick = keyboardStick = trackpadStick = Vector2.zero;
            ship.steer = Vector2.zero;
            ship.lookDegrees = Vector2.zero;
            ship.thrust = ship.strafe = ship.lift = ship.roll = 0f;
            ship.boost = false;
            boostLatched = false;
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
