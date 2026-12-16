using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Driftlight
{
    /// <summary>Locks the pointer for mouse controls; Esc opens settings in either scene.</summary>
    public class CursorLock : MonoBehaviour
    {
        public bool lockOnStart = true;

        void Start()
        {
            var input = ShipController.Player ? ShipController.Player.GetComponent<ShipPlayerInput>() : null;
            bool keyboardOnly = input ? input.keyboardSteeringOnly : PlayerFootController.Player && PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 1;
            SetLocked(lockOnStart && !keyboardOnly && !Campaign.Blocked);
        }

        void Update()
        {
            if (Campaign.Blocked) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (FlightSettings.Instance) FlightSettings.Instance.Toggle();
                else SetLocked(false);
                return;
            }
            if (FlightSettings.Instance && FlightSettings.Instance.BlocksInput) return;
            var input = ShipController.Player ? ShipController.Player.GetComponent<ShipPlayerInput>() : null;
            bool keyboardOnly = input ? input.keyboardSteeringOnly : PlayerFootController.Player && PlayerPrefs.GetInt(ShipPlayerInput.KeyboardModeKey, 0) == 1;
            if (keyboardOnly) return;
            if (EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                SetLocked(true);
        }

        public static void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
