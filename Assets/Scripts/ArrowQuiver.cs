using System.Collections;
using UnityEngine;

/// <summary>
/// An invisible "quiver" zone over the player's shoulder.
/// While the bow is held, the OTHER hand (the draw hand) can reach into the zone
/// and squeeze the grip to take an arrow. A soft buzz tells you when your hand is
/// inside the zone, because you can't see behind your own head.
/// Letting go of the grip before the arrow is on the string drops (removes) the arrow.
/// </summary>
public class ArrowQuiver : MonoBehaviour
{
    [SerializeField] GameObject arrowPrefab;
    [Tooltip("Size of the reach zone behind your head, in metres.")]
    [SerializeField] float zoneRadius = 0.25f;

    public static ArrowQuiver Instance { get; private set; }
    public GameObject HeldArrow { get; private set; }   // the arrow currently in the draw hand

    bool handWasInZone;

    void Awake() => Instance = this;

    void Update()
    {
        var bow = BowGrab.Instance;
        // No bow in hand = no arrows. This keeps the game simple to learn.
        if (bow == null || !bow.IsHeld) { handWasInZone = false; return; }

        OVRInput.Controller hand = bow.DrawHand;        // the hand NOT holding the bow
        Transform anchor = bow.DrawHandAnchor;

        // Is the draw hand inside the quiver zone?
        bool inZone = Vector3.Distance(anchor.position, transform.position) < zoneRadius;

        // Soft buzz the moment the hand enters the zone (only if it has no arrow yet).
        if (inZone && !handWasInZone && HeldArrow == null) StartCoroutine(Buzz(hand, 0.15f, 0.04f));
        handWasInZone = inZone;

        if (HeldArrow == null && inZone && OVRInput.GetDown(OVRInput.Button.PrimaryHandTrigger, hand))
        {
            TakeArrow(anchor, hand);
        }
        else if (HeldArrow != null && OVRInput.GetUp(OVRInput.Button.PrimaryHandTrigger, hand))
        {
            DropArrow();
        }
    }

    void TakeArrow(Transform anchor, OVRInput.Controller hand)
    {
        // Spawn the arrow as a child of the hand: nock at the hand, tip pointing forward.
        HeldArrow = Instantiate(arrowPrefab, anchor);
        HeldArrow.transform.localPosition = Vector3.zero;
        HeldArrow.transform.localRotation = Quaternion.identity;
        StartCoroutine(Buzz(hand, 0.5f, 0.06f));      // firmer "got it" buzz
    }

    void DropArrow()
    {
        Destroy(HeldArrow);
        HeldArrow = null;
    }

    /// <summary>Feature 7 (nocking) calls this to take the arrow from the hand and put it on the string.</summary>
    public GameObject TakeHeldArrow()
    {
        GameObject arrow = HeldArrow;
        HeldArrow = null;
        return arrow;
    }

    static IEnumerator Buzz(OVRInput.Controller controller, float strength, float seconds)
    {
        OVRInput.SetControllerVibration(1f, strength, controller);
        yield return new WaitForSeconds(seconds);
        OVRInput.SetControllerVibration(0f, 0f, controller);
    }

    // Shows the zone as a green ball in the Scene view, so you can see where it is.
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 0.4f, 0.35f);
        Gizmos.DrawSphere(transform.position, zoneRadius);
    }
}
