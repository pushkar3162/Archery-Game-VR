using System.Collections.Generic;
using UnityEngine;

// One bonus bird. Builds its own simple low-poly body from Unity shapes (no model needed),
// flaps its wings and flies straight across the range. Hit it with an arrow for bonus points.
public class Bird : MonoBehaviour
{
    public static readonly List<Bird> Active = new List<Bird>();
    public static event System.Action<Bird, bool> Finished;   // bool = was it hit?

    Vector3 dir;
    float speed, endX, baseY, age;
    int points;
    bool hit;
    Transform wingL, wingR;

    AudioSource call;

    public static Bird Create(Material body, Material beak, Vector3 pos, Vector3 dir, float speed, float endX, int points, float size = 1f)
    {
        var go = new GameObject("Bird");
        go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
        go.transform.localScale = Vector3.one * size;

        // a generous invisible hit area (bigger than the bird itself) so moving birds are fair to hit
        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.6f;

        Part(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0f, 0f), new Vector3(0.25f, 0.22f, 0.5f), body);      // body
        Part(PrimitiveType.Sphere, go.transform, new Vector3(0f, 0.08f, 0.27f), Vector3.one * 0.17f, body);           // head
        Part(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.06f, 0.39f), new Vector3(0.05f, 0.05f, 0.12f), beak ? beak : body); // beak
        Part(PrimitiveType.Cube, go.transform, new Vector3(0f, 0.02f, -0.3f), new Vector3(0.18f, 0.02f, 0.16f), body); // tail

        var b = go.AddComponent<Bird>();
        b.wingL = Wing(go.transform, -1f, body);
        b.wingR = Wing(go.transform, 1f, body);
        b.dir = dir; b.speed = speed; b.endX = endX; b.points = points; b.baseY = pos.y;
        b.age = Random.value * 10f;   // so birds in the same wave don't flap in sync
        b.call = Sfx.Attach("bird_call", go, 0.9f);   // 3D chirp: you hear which side it comes from
        return b;
    }

    static Transform Part(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var p = GameObject.CreatePrimitive(type);
        Destroy(p.GetComponent<Collider>());              // only the root collider is used
        p.transform.SetParent(parent, false);
        p.transform.localPosition = localPos;
        p.transform.localScale = scale;
        if (mat != null) p.GetComponent<Renderer>().sharedMaterial = mat;   // no material set -> keep Unity's default
        return p.transform;
    }

    // wing = an empty pivot at the shoulder with a flat cube sticking out sideways, so rotating the pivot flaps it
    static Transform Wing(Transform parent, float side, Material mat)
    {
        var pivot = new GameObject(side < 0 ? "WingL" : "WingR").transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = new Vector3(0.1f * side, 0.05f, 0f);
        Part(PrimitiveType.Cube, pivot, new Vector3(0.3f * side, 0f, 0f), new Vector3(0.6f, 0.02f, 0.24f), mat);
        return pivot;
    }

    void OnEnable()  => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    void Update()
    {
        if (hit) return;
        age += Time.deltaTime;

        // flap: faster birds flap faster
        float flap = Mathf.Sin(age * (6f + speed)) * 35f;
        wingL.localRotation = Quaternion.Euler(0f, 0f, -flap);
        wingR.localRotation = Quaternion.Euler(0f, 0f, flap);

        // fly across with a gentle up-and-down bob
        Vector3 p = transform.position + dir * speed * Time.deltaTime;
        p.y = baseY + Mathf.Sin(age * 1.5f) * 0.3f;
        transform.position = p;

        // reached the other side without being hit -> escaped
        if ((dir.x > 0f && p.x > endX) || (dir.x < 0f && p.x < endX))
        {
            Finished?.Invoke(this, false);
            Destroy(gameObject);
        }
    }

    // ArrowFlight calls this: show the points, then the bird "pops" and disappears
    public void Hit(Vector3 where)
    {
        if (hit) return;
        hit = true;
        if (call != null) call.Stop();
        GetComponent<Collider>().enabled = false;   // can't be hit twice
        Sfx.Play("bird_hit", transform.position);

        // points always show where the bird was (the board also flashes "BIRD! +20" during a round)
        ScorePopup.Spawn(transform.position + Vector3.up * 0.4f, $"+{points}", new Color(0.6f, 0.9f, 1f));
        var gm = GameManager.Instance;
        if (gm != null && gm.IsPlaying) gm.AddPoints(points);
        Finished?.Invoke(this, true);

        StartCoroutine(Pop());
    }

    // quick swell then shrink to nothing (the arrow in it goes too)
    System.Collections.IEnumerator Pop()
    {
        Vector3 start = transform.localScale;
        const float time = 0.25f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            float s = k < 0.3f ? Mathf.Lerp(1f, 1.3f, k / 0.3f) : Mathf.Lerp(1.3f, 0f, (k - 0.3f) / 0.7f);
            transform.localScale = start * s;
            yield return null;
        }
        Destroy(gameObject);
    }

    public static void ClearAll()
    {
        foreach (var b in Active.ToArray()) Destroy(b.gameObject);
    }
}
