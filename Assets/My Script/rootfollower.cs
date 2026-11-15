using UnityEngine;

/// Keeps the robot's head bone horizontally under the real headset camera.
/// Put on KyleRobot (the object with the Animator + OVR components).
/// The skeleton retargeter keeps driving the bones; this only moves the root.
[DefaultExecutionOrder(10000)] // run after OVR Body / retargeter updates
[RequireComponent(typeof(Animator))]
public class RobotRootFollower : MonoBehaviour
{
    [Tooltip("The headset camera (XR Origin > Camera Offset > Main Camera)")]
    public Transform headCamera;

    [Tooltip("Also rotate the robot so it faces where you face (yaw only)")]
    public bool followYaw = true;

    [Tooltip("Keep robot feet on the ground; only X/Z follows the camera")]
    public bool lockHeight = true;

    Animator animator;
    Transform headBone;

    void Awake()
    {
        animator = GetComponent<Animator>();
        headBone = animator.GetBoneTransform(HumanBodyBones.Head);
        if (headCamera == null && Camera.main != null) headCamera = Camera.main.transform;
    }

    void LateUpdate()
    {
        if (headCamera == null || headBone == null) return;

        if (followYaw)
        {
            // Compare facing of camera vs robot head on the horizontal plane
            Vector3 camFwd = Vector3.ProjectOnPlane(headCamera.forward, Vector3.up);
            Vector3 botFwd = Vector3.ProjectOnPlane(headBone.forward, Vector3.up);
            if (camFwd.sqrMagnitude > 1e-4f && botFwd.sqrMagnitude > 1e-4f)
            {
                float yaw = Vector3.SignedAngle(botFwd, camFwd, Vector3.up);
                transform.RotateAround(headBone.position, Vector3.up, yaw);
            }
        }

        Vector3 delta = headCamera.position - headBone.position;
        if (lockHeight) delta.y = 0f;
        transform.position += delta;
    }
}