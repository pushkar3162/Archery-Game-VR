using UnityEngine;

// Lets the player choose START / EASY / HARD by pointing a controller and pulling the trigger.
// A thin laser comes out of each free hand only while a menu sign is visible, and turns gold
// when it's on a sign. The hand holding the bow doesn't get a laser.
// GameManager adds this automatically; the controller anchors are found by name if left empty.
public class MenuPointer : MonoBehaviour
{
    [SerializeField] Transform leftHand;    // LeftControllerAnchor
    [SerializeField] Transform rightHand;   // RightControllerAnchor
    [SerializeField] Material laserMaterial;
    [SerializeField] float maxDistance = 40f;
    [SerializeField] Color idleColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] Color hoverColor = new Color(1f, 0.82f, 0.23f, 1f);

    LineRenderer leftLine, rightLine;
    ShootButton leftHover, rightHover;

    void Start()
    {
        if (leftHand == null) leftHand = FindByName("LeftControllerAnchor");
        if (rightHand == null) rightHand = FindByName("RightControllerAnchor");
        if (leftHand == null || rightHand == null)
            Debug.LogWarning("[MenuPointer] Couldn't find the controller anchors - drag them into MenuPointer");

        leftLine = MakeLine("Laser_L");
        rightLine = MakeLine("Laser_R");
    }

    static Transform FindByName(string n)
    {
        var go = GameObject.Find(n);
        return go != null ? go.transform : null;
    }

    LineRenderer MakeLine(string n)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = 0.006f;
        line.endWidth = 0.003f;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        Material mat = laserMaterial != null ? new Material(laserMaterial) : null;
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            mat = new Material(shader);
        }
        line.material = mat;
        line.enabled = false;
        return line;
    }

    void Update()
    {
        bool menuOpen = ShootButton.Active.Count > 0;
        leftHover = UpdateHand(leftHand, leftLine, OVRInput.Controller.LTouch, menuOpen, leftHover);
        rightHover = UpdateHand(rightHand, rightLine, OVRInput.Controller.RTouch, menuOpen, rightHover);
    }

    ShootButton UpdateHand(Transform hand, LineRenderer line, OVRInput.Controller controller, bool menuOpen, ShootButton previous)
    {
        bool holdsBow = BowGrab.Instance != null && BowGrab.Instance.IsHeld && BowGrab.Instance.BowHand == controller;
        if (!menuOpen || hand == null || holdsBow)
        {
            line.enabled = false;
            if (previous != null) previous.SetHover(false);
            return null;
        }

        Vector3 origin = hand.position;
        Vector3 dir = hand.forward;
        Vector3 end = origin + dir * maxDistance;
        ShootButton target = null;

        // closest thing the laser touches, ignoring any arrow held in this hand
        var hits = Physics.RaycastAll(origin, dir, maxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.collider.GetComponentInParent<ArrowFlight>() != null) continue;
            if (h.distance < best) { best = h.distance; end = h.point; target = h.collider.GetComponentInParent<ShootButton>(); }
        }

        if (previous != null && previous != target) previous.SetHover(false);
        if (target != null) target.SetHover(true);

        line.enabled = true;
        line.SetPosition(0, origin);
        line.SetPosition(1, end);
        Color c = target != null ? hoverColor : idleColor;
        var m = line.material;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);   // URP shaders
        else if (m.HasProperty("_Color")) m.SetColor("_Color", c);     // fallback shader

        if (target != null && OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, controller))
            target.Press(controller);

        return target;
    }
}
