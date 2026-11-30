using System.Collections;
using UnityEngine;

// Picking up the bow with either controller.
// Whichever hand grabs it becomes the bow hand, the other hand is the draw hand.
public class BowGrab : MonoBehaviour
{
    [Header("Controller anchors (from the Camera Rig)")]
    [SerializeField] Transform leftControllerAnchor;
    [SerializeField] Transform rightControllerAnchor;

    [Header("Grab")]
    [Tooltip("How close the hand has to be to the grip (m)")]
    [SerializeField] float grabRadius = 0.15f;
    [Tooltip("Where the bow sits in the hand")]
    [SerializeField] Vector3 holdPositionOffset = Vector3.zero;
    [Tooltip("Tilt so the bow stands upright in the hand (degrees)")]
    [SerializeField] Vector3 holdRotationOffset = new Vector3(40f, 0f, 0f);
    [Tooltip("On = press grip once to pick up, press again to drop. Off = hold grip to keep holding (like a real bow). " +
             "Handy for the simulator, and an accessibility option for players who get tired holding a button.")]
    [SerializeField] bool toggleGrab = false;

    [Header("Return to stand")]
    [SerializeField] Transform standPoint;
    [SerializeField] float returnDelay = 2f;

    // other scripts (quiver, string) use these
    public static BowGrab Instance { get; private set; }
    public bool IsHeld => heldBy != OVRInput.Controller.None;
    public OVRInput.Controller BowHand => heldBy;
    public OVRInput.Controller DrawHand =>
        heldBy == OVRInput.Controller.LTouch ? OVRInput.Controller.RTouch :
        heldBy == OVRInput.Controller.RTouch ? OVRInput.Controller.LTouch :
        OVRInput.Controller.None;
    public Transform DrawHandAnchor =>
        DrawHand == OVRInput.Controller.LTouch ? leftControllerAnchor : rightControllerAnchor;

    OVRInput.Controller heldBy = OVRInput.Controller.None;
    Transform originalParent;
    Coroutine returnRoutine;

    void Awake()
    {
        Instance = this;
        originalParent = transform.parent;
    }

    void Update()
    {
        if (!IsHeld)
        {
            // check both hands for a grip press near the bow
            TryGrab(OVRInput.Controller.LTouch, leftControllerAnchor);
            TryGrab(OVRInput.Controller.RTouch, rightControllerAnchor);
        }
        else
        {
            // toggle mode: a second press drops it. Hold mode: letting go drops it.
            bool drop = toggleGrab
                ? OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, heldBy)
                : OVRInput.GetUp(OVRInput.Button.PrimaryHandTrigger, heldBy);
            if (drop) Release();
        }
    }

    void TryGrab(OVRInput.Controller controller, Transform anchor)
    {
        if (IsHeld || anchor == null) return;
        if (!OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, controller)) return;   // grip button
        if (Vector3.Distance(anchor.position, transform.position) > grabRadius) return;  // too far away

        heldBy = controller;
        if (returnRoutine != null) { StopCoroutine(returnRoutine); returnRoutine = null; }

        // parent to the controller so it follows the hand, then snap into a fixed pose
        transform.SetParent(anchor, false);
        transform.localPosition = holdPositionOffset;
        transform.localRotation = Quaternion.Euler(holdRotationOffset);

        StartCoroutine(Buzz(controller, 0.4f, 0.08f));
    }

    void Release()
    {
        var controller = heldBy;
        heldBy = OVRInput.Controller.None;
        transform.SetParent(originalParent, true);   // stay where it was dropped
        StartCoroutine(Buzz(controller, 0.2f, 0.05f));
        if (standPoint != null) returnRoutine = StartCoroutine(ReturnToStand());
    }

    IEnumerator ReturnToStand()
    {
        yield return new WaitForSeconds(returnDelay);
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;

        // glide back over 0.4s (Slerp = smooth rotation blend)
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.SetPositionAndRotation(
                Vector3.Lerp(startPos, standPoint.position, k),
                Quaternion.Slerp(startRot, standPoint.rotation, k));
            yield return null;
        }
        transform.SetPositionAndRotation(standPoint.position, standPoint.rotation);
        returnRoutine = null;
    }

    static IEnumerator Buzz(OVRInput.Controller controller, float strength, float seconds)
    {
        OVRInput.SetControllerVibration(1f, strength, controller);
        yield return new WaitForSeconds(seconds);
        OVRInput.SetControllerVibration(0f, 0f, controller);
    }
}
