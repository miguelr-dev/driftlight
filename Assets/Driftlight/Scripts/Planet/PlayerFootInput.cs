using UnityEngine;
using UnityEngine.InputSystem;

namespace Driftlight
{
    /// <summary>Keyboard and mouse controls for exploring on foot.</summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerFootController))]
    public class PlayerFootInput : MonoBehaviour
    {
        [Tooltip("Degrees of turn per pixel of mouse movement.")]
        public float mouseSensitivity = 0.09f;
        public bool invertY;
        public float keyboardLookSpeed = 100f;
        public bool KeyboardSteeringOnly => PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 1;
        public float SensitivityMultiplier => Mathf.Clamp(PlayerPrefs.GetFloat(ShipPlayerInput.SensitivityKey, 1f), 0.25f, 4f);

        PlayerFootController player;

        void Awake() => player = GetComponent<PlayerFootController>();

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || !Application.isFocused || !player.ControlsEnabled || (FlightSettings.Instance && FlightSettings.Instance.BlocksInput))
            {
                player.move = Vector2.zero;
                player.lookDelta = Vector2.zero;
                player.jetHeld = player.sprint = player.jump = player.interactPressed = false;
                return;
            }

            if (keyboard.mKey.wasPressedThisFrame)
            {
                bool keyboardOnly = !KeyboardSteeringOnly;
                PlayerPrefs.SetInt(ShipPlayerInput.KeyboardModeKey, keyboardOnly ? 1 : 0);
                CursorLock.SetLocked(!keyboardOnly);
            }
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Vector2 arrows = new Vector2(Axis(keyboard.rightArrowKey.isPressed, keyboard.leftArrowKey.isPressed),
                Axis(keyboard.upArrowKey.isPressed, keyboard.downArrowKey.isPressed));
            player.lookDelta += CalculateLook(mouse != null ? mouse.delta.ReadValue() : Vector2.zero, arrows, locked, Time.deltaTime);

            player.move = new Vector2(Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed), Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed));
            player.sprint = keyboard.leftShiftKey.isPressed;
            player.jetHeld = keyboard.spaceKey.isPressed;
            if (keyboard.spaceKey.wasPressedThisFrame) player.jump = true;
            player.interactPressed = keyboard.eKey.wasPressedThisFrame;
        }

        public Vector2 CalculateLook(Vector2 pointerDelta, Vector2 arrows, bool cursorLocked, float deltaTime)
        {
            Vector2 look = !KeyboardSteeringOnly && cursorLocked ? pointerDelta * mouseSensitivity * SensitivityMultiplier : Vector2.zero;
            if (invertY) look.y = -look.y;
            return look + Vector2.ClampMagnitude(arrows, 1f) * keyboardLookSpeed * deltaTime;
        }

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
