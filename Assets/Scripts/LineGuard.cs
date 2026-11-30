using UnityEngine;

// Keeps the player behind the shooting line.
// We can't stop someone physically walking forward in their room, so instead:
// - a see-through red barrier fades in as the head gets close to the line
// - both controllers buzz the moment you step over it
// - other scripts can check PlayerOverLine (BowString uses it to block shooting)
public class LineGuard : MonoBehaviour
{
    [SerializeField] Transform head;              // CenterEyeAnchor (the player's head)
    [SerializeField] Renderer barrier;            // the red LineBarrier quad
    [Tooltip("Z position of the white shooting line")]
    [SerializeField] float lineZ = 0.5f;
    [Tooltip("Barrier starts to appear this far before the line (m)")]
    [SerializeField] float warnDistance = 0.4f;
    [SerializeField] float maxAlpha = 0.5f;

    public static bool PlayerOverLine { get; private set; }

    Material mat;
    Color baseColor;
    bool wasOver;

    void Start()
    {
        mat = barrier.material;     // own copy so we can change its transparency
        baseColor = mat.color;
    }

    void Update()
    {
        float z = head.position.z;

        // 0 = well behind the line, 1 = right at the line
        float t = Mathf.InverseLerp(lineZ - warnDistance, lineZ, z);
        PlayerOverLine = z > lineZ;
        BowString.ShootingBlocked = PlayerOverLine;   // no shooting while you're over the line

        Color c = baseColor;
        c.a = (PlayerOverLine ? 1f : t) * maxAlpha;
        mat.color = c;
        barrier.enabled = c.a > 0.01f;   // hide it completely when you're nowhere near

        // buzz once when you cross
        if (PlayerOverLine && !wasOver)
        {
            OVRInput.SetControllerVibration(1f, 0.5f, OVRInput.Controller.Touch);
            Invoke(nameof(StopBuzz), 0.2f);
        }
        wasOver = PlayerOverLine;
    }

    void StopBuzz() => OVRInput.SetControllerVibration(0f, 0f, OVRInput.Controller.Touch);
}
