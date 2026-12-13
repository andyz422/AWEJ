using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Follows the local player like a classic action RPG. The camera does not swing round as the character turns,
// so movement stays camera-relative: A/D walk left/right, S walks toward the camera.
// The player turns it themselves: drag with the right mouse button, push the gamepad's right stick, or drag a
// finger on an empty part of a touchscreen. It lines up behind the character when it first sees them and whenever
// they are teleported (e.g. entering an area).
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 3.5f, -6f);
    public float lookHeight = 1.2f;

    [Header("Turning")]
    public float mouseDegreesPerPixel = 0.25f;
    public float stickDegreesPerSecond = 160f;
    // Dragging a finger the full width of the screen turns this far.
    public float touchDegreesPerScreenWidth = 300f;

    private float yaw;
    private Transform yawTarget;
    private ThirdPersonController targetController;
    private int seenTeleports;
    private int dragTouchId = -1;
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

    void LateUpdate()
    {
        // Always follow this device's player. (The scene's saved target points at the player prefab
        // asset, which never moves, so it must not win; in co-op the player may also spawn later.)
        Transform local = PlayerRegistry.LocalTransform;
        if (local != null)
        {
            target = local;
        }
        if (target == null || !target.gameObject.scene.IsValid())
        {
            return;
        }

        if (yawTarget != target)
        {
            yawTarget = target;
            targetController = target.GetComponent<ThirdPersonController>();
            seenTeleports = targetController != null ? targetController.TeleportCount : 0;
            yaw = target.eulerAngles.y;
        }
        else if (targetController != null && targetController.TeleportCount != seenTeleports)
        {
            seenTeleports = targetController.TeleportCount;
            yaw = target.eulerAngles.y;
        }

        yaw += ReadTurn();

        Quaternion orbit = Quaternion.Euler(0f, yaw, 0f);
        transform.position = target.position + orbit * offset;

        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Vector3 lookDirection = lookPoint - transform.position;

        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        }
    }

    // Degrees to turn this frame from the mouse, gamepad and touchscreen.
    float ReadTurn()
    {
        float touchTurn = ReadTouchTurn(); // always read, so a drag in progress is tracked properly

        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.isInDialogue || gm.isTransitioning))
        {
            return 0f;
        }

        float turn = touchTurn;

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.rightButton.isPressed)
        {
            turn += mouse.delta.ReadValue().x * mouseDegreesPerPixel;
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            float x = pad.rightStick.ReadValue().x;
            if (Mathf.Abs(x) > 0.15f)
            {
                turn += x * stickDegreesPerSecond * Time.deltaTime;
            }
        }

        return turn;
    }

    // Follows one finger that started on an empty part of the screen (not on the joystick or buttons).
    float ReadTouchTurn()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null)
        {
            dragTouchId = -1;
            return 0f;
        }

        bool dragStillDown = false;
        float turn = 0f;

        foreach (var touch in screen.touches)
        {
            int id = touch.touchId.ReadValue();
            bool down = touch.press.isPressed;

            if (dragTouchId == -1 && touch.press.wasPressedThisFrame && !IsOverUI(touch.position.ReadValue()))
            {
                dragTouchId = id;
                continue; // its first frame has no meaningful movement yet
            }

            if (id == dragTouchId && down)
            {
                dragStillDown = true;
                turn += touch.delta.ReadValue().x / Mathf.Max(1, Screen.width) * touchDegreesPerScreenWidth;
            }
        }

        if (dragTouchId != -1 && !dragStillDown && !JustStarted(screen))
        {
            dragTouchId = -1;
        }
        return turn;
    }

    bool JustStarted(Touchscreen screen)
    {
        foreach (var touch in screen.touches)
        {
            if (touch.touchId.ReadValue() == dragTouchId && touch.press.wasPressedThisFrame)
            {
                return true;
            }
        }
        return false;
    }

    bool IsOverUI(Vector2 screenPosition)
    {
        EventSystem events = EventSystem.current;
        if (events == null)
        {
            return false;
        }

        PointerEventData pointer = new PointerEventData(events) { position = screenPosition };
        uiHits.Clear();
        events.RaycastAll(pointer, uiHits);
        return uiHits.Count > 0;
    }
}
