using UnityEngine;

/// Walk with the left thumbstick, snap-turn with the right thumbstick.
/// Moves the OVRCameraRig, so the tracked character follows you.
/// Put on any object (e.g. BodySwap) and assign the rig.
public class RigLocomotion : MonoBehaviour
{
    public OVRCameraRig rig;
    public float speed = 1.6f;
    public float snapAngle = 45f;
    public float snapCooldown = 0.3f;

    float nextSnap;

    void Update()
    {
        if (rig == null) return;
        Transform eye = rig.centerEyeAnchor;

        Vector2 move = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch);
        if (move.sqrMagnitude > 0.04f)
        {
            Vector3 fwd = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            Vector3 rgt = Vector3.ProjectOnPlane(eye.right, Vector3.up).normalized;
            rig.transform.position += (fwd * move.y + rgt * move.x) * speed * Time.deltaTime;
        }

        Vector2 turn = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch);
        if (Mathf.Abs(turn.x) > 0.7f && Time.time >= nextSnap)
        {
            rig.transform.RotateAround(eye.position, Vector3.up, Mathf.Sign(turn.x) * snapAngle);
            nextSnap = Time.time + snapCooldown;
        }
    }
}