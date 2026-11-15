using UnityEngine;

/// Lets a character grab objects with ITS OWN hands (the hand bones), using the
/// controller grip buttons. Add to each character root (KyleRobot, human).
/// Objects to grab need a Collider and a Rigidbody.
[RequireComponent(typeof(Animator))]
public class CharacterGrab : MonoBehaviour
{
    public float grabRadius = 0.15f;
    [Tooltip("Only objects on these layers can be grabbed")]
    public LayerMask grabMask = ~0;

    class Hand
    {
        public Transform bone;
        public OVRInput.Controller controller;
        public Rigidbody held;
        public Vector3 lastPos, velocity;
    }

    Hand left, right;

    void Awake()
    {
        var a = GetComponent<Animator>();
        left = new Hand { bone = a.GetBoneTransform(HumanBodyBones.LeftHand), controller = OVRInput.Controller.LTouch };
        right = new Hand { bone = a.GetBoneTransform(HumanBodyBones.RightHand), controller = OVRInput.Controller.RTouch };
    }

    void Update()
    {
        Process(left);
        Process(right);
    }

    void Process(Hand h)
    {
        if (h.bone == null) return;
        h.velocity = (h.bone.position - h.lastPos) / Mathf.Max(Time.deltaTime, 0.0001f);
        h.lastPos = h.bone.position;

        if (h.held == null && OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, h.controller))
            TryGrab(h);
        else if (h.held != null && OVRInput.GetUp(OVRInput.Button.PrimaryHandTrigger, h.controller))
            Release(h);
    }

    void TryGrab(Hand h)
    {
        Rigidbody best = null;
        float bestDist = float.MaxValue;
        foreach (var col in Physics.OverlapSphere(h.bone.position, grabRadius, grabMask, QueryTriggerInteraction.Ignore))
        {
            var rb = col.attachedRigidbody;
            if (rb == null || rb.transform.IsChildOf(transform)) continue; // not the character itself
            float d = Vector3.Distance(h.bone.position, col.ClosestPoint(h.bone.position));
            if (d < bestDist) { bestDist = d; best = rb; }
        }
        if (best == null) return;

        // let go of it if the other hand has it
        foreach (var other in new[] { left, right })
            if (other != h && other.held == best) Release(other);

        h.held = best;
        best.isKinematic = true;
        best.transform.SetParent(h.bone, true);
    }

    void Release(Hand h)
    {
        if (h.held == null) return;
        h.held.transform.SetParent(null, true);
        h.held.isKinematic = false;
        h.held.linearVelocity = h.velocity;   // throw
        h.held = null;
    }

    void OnDisable()
    {
        if (left != null) Release(left);
        if (right != null) Release(right);
    }
}