using System.Collections;
using UnityEngine;

// What the arrow does after it leaves the bow:
// - nose follows the flight path every physics step, so it tips down as gravity pulls it
// - every step it looks ahead with a raycast; if it's about to hit something it sticks there
//   (more reliable than collisions for a thin, fast object - no bouncing, no passing through)
// - if it hit a target, asks the target for the score
[RequireComponent(typeof(Rigidbody))]
public class ArrowFlight : MonoBehaviour
{
    [Tooltip("The Tip child of the arrow. If empty, it looks for a child called 'Tip'")]
    [SerializeField] Transform tip;
    [Tooltip("Only used if there's no Tip: distance from the arrow's origin to its tip (m)")]
    [SerializeField] float tipOffset = 0.78f;
    [Tooltip("How far the tip sinks into what it hits (m)")]
    [SerializeField] float stickDepth = 0.05f;

    Rigidbody rb;
    bool flying;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;   // while it's in the hand or on the string, physics is off

        if (tip == null) tip = transform.Find("Tip");
        // work out the real tip distance from the model, so the arrow sticks in the right place
        if (tip != null) tipOffset = transform.InverseTransformPoint(tip.position).z;
    }

    // BowString calls this when you let go of the string
    public void Launch(Vector3 velocity)
    {
        transform.SetParent(null, true);

        // colliders off: the raycast below does the hit detection, so the arrow can't bounce off things
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = velocity;
        flying = true;
    }

    void FixedUpdate()
    {
        if (!flying) return;

        Vector3 v = rb.linearVelocity;
        if (v.sqrMagnitude < 0.01f) return;

        // LookRotation builds a quaternion that points the arrow's +Z along its velocity
        rb.MoveRotation(Quaternion.LookRotation(v));

        // look ahead by the distance the arrow travels this physics step (about 1 m at full draw)
        Vector3 tipPos = transform.position + transform.forward * tipOffset;
        float stepDistance = v.magnitude * Time.fixedDeltaTime + 0.05f;
        if (Physics.Raycast(tipPos, v.normalized, out RaycastHit hit, stepDistance,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Stick(hit, v.normalized);
        }
    }

    void Stick(RaycastHit hit, Vector3 dir)
    {
        flying = false;
        Debug.Log($"[ArrowFlight] Hit {hit.collider.name}");   // tells you exactly what the arrow hit

        // stop the physics and freeze it in place
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.None;   // otherwise interpolation keeps sliding it after we place it

        // place it so the tip is a little way inside what it hit
        transform.SetPositionAndRotation(hit.point + dir * stickDepth - dir * tipOffset,
                                         Quaternion.LookRotation(dir));

        // hit a bird? stick in it (it falls with the arrow) and give bonus points
        var bird = hit.collider.GetComponentInParent<Bird>();
        if (bird != null)
        {
            transform.SetParent(bird.transform, true);
            bird.Hit(hit.point);   // plays its own squawk
            if (BowGrab.Instance != null && BowGrab.Instance.IsHeld)
                StartCoroutine(Buzz(BowGrab.Instance.BowHand, 0.5f, 0.08f));
            return;
        }

        // hit a menu sign (START, EASY...)? press it and remove the arrow
        var button = hit.collider.GetComponentInParent<ShootButton>();
        if (button != null)
        {
            button.Press();
            Destroy(gameObject, 0.3f);
            return;
        }

        // hit a target? stick to it (so it moves with it) and get the score
        var target = hit.collider.GetComponentInParent<TargetScore>();
        Sfx.Play(target != null ? "hit_target" : "hit_ground", hit.point, target != null ? 1f : 0.6f);
        if (target != null)
        {
            transform.SetParent(target.transform, true);
            int points = target.RegisterHit(hit.point);
            if (points > 0 && BowGrab.Instance != null && BowGrab.Instance.IsHeld)
                StartCoroutine(Buzz(BowGrab.Instance.BowHand, 0.3f, 0.05f));   // small "thock" in the bow hand
        }
    }

    static IEnumerator Buzz(OVRInput.Controller controller, float strength, float seconds)
    {
        OVRInput.SetControllerVibration(1f, strength, controller);
        yield return new WaitForSeconds(seconds);
        OVRInput.SetControllerVibration(0f, 0f, controller);
    }
}
