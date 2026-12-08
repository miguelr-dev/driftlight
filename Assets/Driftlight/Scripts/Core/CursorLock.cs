using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

namespace Driftlight
{
    /// <summary>Locks the mouse while playing. Esc frees it; clicking the game locks it again.</summary>
    public class CursorLock : MonoBehaviour
    {
        public bool lockOnStart = true;

        void Start()
        {
            var input = ShipController.Player ? ShipController.Player.GetComponent<ShipPlayerInput>() : null;
            if (lockOnStart && !(input && input.keyboardSteeringOnly)) SetLocked(true);
        }

        void Update()
        {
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
            if (input && input.keyboardSteeringOnly) return;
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
