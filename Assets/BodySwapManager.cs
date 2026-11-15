using System;
using UnityEngine;

/// Swap which character your Quest body tracking drives.
/// The inactive character stays in the scene, back in its rest (standing) pose,
/// wherever you left it. On swap, the OVRCameraRig is moved so you appear in the
/// other character's spot.
[DefaultExecutionOrder(10000)] // run after OVR Body / retargeter
public class BodySwapController : MonoBehaviour
{
    [Serializable]
    public class Character
    {
        public string name;
        [Tooltip("Top object of the character (KyleRobot / human)")]
        public Transform root;
        [Tooltip("Drag in OVR Body, the Skeleton Retargeter, and RobotRootFollower if you use it")]
        public MonoBehaviour[] trackingComponents;

        [NonSerialized] public Vector3 homePos;
        [NonSerialized] public Quaternion homeRot;
        [NonSerialized] public Animator animator;
        [NonSerialized] public Transform[] bones;
        [NonSerialized] public Vector3[] pos;
        [NonSerialized] public Quaternion[] rot;
        [NonSerialized] public Vector3[] scl;
    }

    public OVRCameraRig rig;
    public Character[] characters = new Character[2];
    [Tooltip("Index of the character you start in")]
    public int startIndex = 0;
    public OVRInput.Button swapButton = OVRInput.Button.One;   // A on the right controller
    public OVRInput.Controller swapController = OVRInput.Controller.RTouch;

    [Tooltip("ON (recommended): on swap, you are moved to the new character's home spot and the old one returns to its own home spot.")]
    public bool moveRigOnSwap = true;

    [Header("Head fix")]
    [Tooltip("Every frame, shift the active character so its head sits exactly where your headset is")]
    public bool headLock = true;
    [Tooltip("Also match height (up/down). Turn off if the character sinks or floats.")]
    public bool matchHeight = true;
    [Tooltip("Your eyes relative to the head bone pivot, in the character's own up/forward directions (metres). Tune this if the view is too high or too far forward/back.")]
    public float eyeUp = 0.08f;
    public float eyeForward = 0.08f;

    [Tooltip("OFF (recommended): keep facing the same direction when you swap. ON: turn you to face the new character's home direction.")]
    public bool alignYawOnSwap = false;

    int current = -1;
    Coroutine enabling;

    void Awake()
    {
        foreach (var c in characters)
        {
            c.animator = c.root.GetComponent<Animator>();
            c.homePos = c.root.position;   // each character's own spot in the scene
            c.homeRot = c.root.rotation;

            // Auto-find the tracking components if the list is empty or has blanks
            bool needsFill = c.trackingComponents == null || c.trackingComponents.Length == 0;
            if (!needsFill)
                foreach (var m in c.trackingComponents) if (m == null) needsFill = true;
            if (needsFill)
            {
                var found = new System.Collections.Generic.List<MonoBehaviour>();
                foreach (var m in c.root.GetComponents<MonoBehaviour>())
                {
                    string t = m != null ? m.GetType().Name : "";
                    if (t == "OVRBody" || t == "OVRUnityHumanoidSkeletonRetargeter" || t == "RobotRootFollower" || t == "CharacterGrab")
                        found.Add(m);
                }
                c.trackingComponents = found.ToArray();
                Debug.Log($"BodySwap: auto-found {found.Count} tracking components on {c.root.name}");
            }

            var all = c.root.GetComponentsInChildren<Transform>(true);
            c.bones = new Transform[all.Length - 1];
            c.pos = new Vector3[c.bones.Length];
            c.rot = new Quaternion[c.bones.Length];
            c.scl = new Vector3[c.bones.Length];
            for (int i = 1; i < all.Length; i++)   // skip root itself
            {
                c.bones[i - 1] = all[i];
                c.pos[i - 1] = all[i].localPosition;
                c.rot[i - 1] = all[i].localRotation;
                c.scl[i - 1] = all[i].localScale;
            }
            SetTracking(c, false, restore: false);
        }
    }

    void Start()
    {
        current = startIndex;
        if (moveRigOnSwap) AlignRigTo(characters[current]);
        SetTracking(characters[current], true, restore: false);
    }

    void LateUpdate()
    {
        if (!headLock || current < 0 || rig == null) return;
        var c = characters[current];
        if (c.animator == null) return;
        Transform head = c.animator.GetBoneTransform(HumanBodyBones.Head);
        if (head == null) return;

        Vector3 eyeOffset = c.root.up * eyeUp + c.root.forward * eyeForward;
        Vector3 desiredHead = rig.centerEyeAnchor.position - eyeOffset;
        Vector3 delta = desiredHead - head.position;
        if (!matchHeight) delta.y = 0f;
        c.root.position += delta;
    }

    void Update()
    {
        if (OVRInput.GetDown(swapButton, swapController))
            SwapTo((current + 1) % characters.Length);
    }

    public void SwapTo(int next)
    {
        if (next == current) return;

        // Old body: stop tracking, go back to rest pose, stay where it is
        SetTracking(characters[current], false, restore: true);

        if (moveRigOnSwap) AlignRigTo(characters[next]);

        current = next;
        if (enabling != null) StopCoroutine(enabling);
        enabling = StartCoroutine(EnableInOrder(characters[current]));
    }

    // Enable OVR Body first, then the retargeter a frame later, so it starts with valid tracking data
    System.Collections.IEnumerator EnableInOrder(Character c)
    {
        foreach (var m in c.trackingComponents)
        {
            if (m != null) m.enabled = true;
            yield return null;
        }
    }

    void SetTracking(Character c, bool on, bool restore)
    {
        foreach (var m in c.trackingComponents)
            if (m != null) m.enabled = on;

        if (!on && restore)
        {
            c.root.SetPositionAndRotation(c.homePos, c.homeRot);
            for (int i = 0; i < c.bones.Length; i++)
            {
                c.bones[i].localPosition = c.pos[i];
                c.bones[i].localRotation = c.rot[i];
                c.bones[i].localScale = c.scl[i];
            }
        }
    }

    void AlignRigTo(Character c)
    {
        Transform eye = rig.centerEyeAnchor;
        Transform head = c.animator != null ? c.animator.GetBoneTransform(HumanBodyBones.Head) : null;
        Vector3 targetPos = head != null ? head.position : c.root.position;
        float targetYaw = c.root.eulerAngles.y;

        // rotate rig around your head so you face the way the character faces
        if (alignYawOnSwap)
        {
            float yawDelta = Mathf.DeltaAngle(eye.eulerAngles.y, targetYaw);
            rig.transform.RotateAround(eye.position, Vector3.up, yawDelta);
        }

        // slide rig horizontally so your head is over the character's head
        Vector3 delta = targetPos - eye.position;
        delta.y = 0f;
        rig.transform.position += delta;
    }
}