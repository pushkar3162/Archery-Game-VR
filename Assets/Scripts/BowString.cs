using System.Collections;
using UnityEngine;

// Handles the bow string: nocking the arrow, pulling back and shooting.
// String is just a line with 3 points (top tip, nock, bottom tip).
[RequireComponent(typeof(LineRenderer))]
public class BowString : MonoBehaviour
{
    [Header("String points")]
    [SerializeField] Transform topTip;
    [SerializeField] Transform bottomTip;
    [SerializeField] Transform nockRest;   // middle of the string when it's not pulled

    [Header("Nock / draw")]
    [Tooltip("How close the hand needs to be to the string to nock (m)")]
    [SerializeField] float nockRadius = 0.1f;
    [Tooltip("Max pull distance (m)")]
    [SerializeField] float maxDraw = 0.55f;

    [Header("Shooting")]
    [Tooltip("Arrow speed at full draw (m/s). Real recurve is ~55")]
    [SerializeField] float maxArrowSpeed = 50f;
    [Tooltip("If you barely pull, letting go just drops the arrow")]
    [SerializeField] float minDrawToShoot = 0.1f;
    [Tooltip("How long arrows stay in the world after being shot (s)")]
    [SerializeField] float arrowLifetime = 15f;

    public static BowString Instance { get; private set; }
    public static bool ShootingBlocked;               // LineGuard sets this when you're over the line
    public float DrawAmount { get; private set; }     // 0 = not pulled, 1 = full draw
    public bool HasArrow => nockedArrow != null;

    LineRenderer line;
    GameObject nockedArrow;

    void Awake()
    {
        Instance = this;
        line = GetComponent<LineRenderer>();
        line.positionCount = 3;
        line.useWorldSpace = true;
    }

    void Update()
    {
        var bow = BowGrab.Instance;
        Vector3 nockPos = nockRest.position;

        // nobody holding the bow -> get rid of any arrow on it
        if (bow == null || !bow.IsHeld)
        {
            if (nockedArrow != null) { Destroy(nockedArrow); nockedArrow = null; }
            DrawAmount = 0f;
            DrawString(nockPos);
            return;
        }

        OVRInput.Controller hand = bow.DrawHand;
        Transform anchor = bow.DrawHandAnchor;

        if (nockedArrow == null)
        {
            // hand has an arrow and is near the string -> clip it on
            var quiver = ArrowQuiver.Instance;
            if (quiver != null && quiver.HeldArrow != null &&
                Vector3.Distance(anchor.position, nockRest.position) < nockRadius)
            {
                Nock(quiver.TakeHeldArrow(), hand);
            }
        }
        else
        {
            // work out how far back the hand is pulled
            // (dot product only keeps the movement along the bow's backwards direction)
            Vector3 back = -transform.forward;
            float pull = Vector3.Dot(anchor.position - nockRest.position, back);
            pull = Mathf.Clamp(pull, 0f, maxDraw);
            DrawAmount = pull / maxDraw;
            nockPos = nockRest.position + back * pull;

            // keep the arrow on the string, facing the same way as the bow
            nockedArrow.transform.SetPositionAndRotation(nockPos, transform.rotation);

            // more pull = more vibration
            OVRInput.SetControllerVibration(1f, DrawAmount * 0.6f, hand);

            // let go of grip = shoot
            if (OVRInput.GetUp(OVRInput.Button.PrimaryHandTrigger, hand))
            {
                OVRInput.SetControllerVibration(0f, 0f, hand);
                if (DrawAmount >= minDrawToShoot && !ShootingBlocked) Shoot(bow.BowHand);
                else { Destroy(nockedArrow); nockedArrow = null; }
                DrawAmount = 0f;
                nockPos = nockRest.position;
            }
        }

        DrawString(nockPos);
    }

    void Nock(GameObject arrow, OVRInput.Controller hand)
    {
        nockedArrow = arrow;
        nockedArrow.transform.SetParent(transform, true);   // arrow follows the bow now
        StartCoroutine(Buzz(hand, 0.5f, 0.05f));            // small click
        Sfx.Play("nock", nockRest.position, 0.7f);
    }

    void Shoot(OVRInput.Controller bowHand)
    {
        GameObject arrow = nockedArrow;
        nockedArrow = null;

        // bow acts like a spring (E = 1/2 k x^2) so speed goes up linearly with draw
        Vector3 velocity = transform.forward * maxArrowSpeed * DrawAmount;
        // stronger draw = louder, slightly higher twang
        Sfx.Play("release", transform.position, 0.5f + 0.5f * DrawAmount, 0.9f + 0.2f * DrawAmount);

        var flight = arrow.GetComponent<ArrowFlight>();
        if (flight != null)
        {
            flight.Launch(velocity);   // ArrowFlight handles the physics, turning and sticking
        }
        else
        {
            // fallback if the prefab has no ArrowFlight yet
            arrow.transform.SetParent(null, true);
            Rigidbody rb = arrow.GetComponent<Rigidbody>();
            if (rb == null) rb = arrow.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.mass = 0.03f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = velocity;
        }

        Destroy(arrow, arrowLifetime);
        StartCoroutine(Buzz(bowHand, 0.8f, 0.06f));   // kick in the bow hand
    }

    void DrawString(Vector3 nockPos)
    {
        line.SetPosition(0, topTip.position);
        line.SetPosition(1, nockPos);
        line.SetPosition(2, bottomTip.position);
    }

    // TODO: same helper is in BowGrab and ArrowQuiver, move it into one shared class later
    static IEnumerator Buzz(OVRInput.Controller controller, float strength, float seconds)
    {
        OVRInput.SetControllerVibration(1f, strength, controller);
        yield return new WaitForSeconds(seconds);
        OVRInput.SetControllerVibration(0f, 0f, controller);
    }
}
