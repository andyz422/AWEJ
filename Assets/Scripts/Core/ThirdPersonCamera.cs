using UnityEngine;

// Follows the local player at a fixed angle, like a classic action RPG. The camera does not swing round as
// the character turns, so movement stays camera-relative: A/D walk left/right, S walks toward the camera.
// It lines up behind the character when it first sees them and whenever they are teleported (e.g. entering an area).
public class ThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 3.5f, -6f);
    public float lookHeight = 1.2f;

    private float yaw;
    private Transform yawTarget;
    private ThirdPersonController targetController;
    private int seenTeleports;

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

        Quaternion orbit = Quaternion.Euler(0f, yaw, 0f);
        transform.position = target.position + orbit * offset;

        Vector3 lookPoint = target.position + Vector3.up * lookHeight;
        Vector3 lookDirection = lookPoint - transform.position;

        if (lookDirection.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDirection.normalized, Vector3.up);
        }
    }
}
