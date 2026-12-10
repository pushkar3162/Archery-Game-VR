using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// "Target cam" board beside the player: a close-up copy of the target face with a dot
// exactly where each arrow landed, plus a count of how many arrows hit each ring.
// Real ranges and TV archery use the same idea, and it avoids moving or zooming the
// player's view (which would cause motion sickness in VR).
// Bird hits are counted on the board too (bonus points per bird).
// The board builds itself: put this on an empty object, place it, assign two materials.
// It can be scaled up (e.g. 2,2,2) to read it from further away.
// It clears at the start of every round and keeps the result on show afterwards.
public class ShotPlot : MonoBehaviour
{
    [SerializeField] Material faceMaterial;    // M_TargetFace, the same picture as the real target
    [SerializeField] Material frameMaterial;   // M_Wood
    [Tooltip("Tick if the dots come out mirrored left/right compared with the real target")]
    [SerializeField] bool mirrorX = false;
    [SerializeField] float faceSize = 0.8f;    // width of the close-up target face (m)
    [SerializeField] Color dotColour = Color.black;                    // the arrow holes
    [SerializeField] Color rimColour = Color.white;                    // thin rim so black dots show on the black rings
    [SerializeField] Color latestRimColour = new Color(0f, 0.9f, 1f);  // newest arrow gets a cyan rim

    Transform faceGroup, markersRoot, lastDot;
    Renderer lastRim;
    TextMeshPro title, tally;
    readonly List<GameObject> dots = new List<GameObject>();
    readonly int[] ringCount = new int[11];   // [0] = outside the rings, [1]..[10] = ring scores
    int arrows, total, lastPoints = -1;
    int birdHits, birdTotal;
    bool lastWasBird;
    Coroutine pulse;

    void Awake()
    {
        Build();
        Clear();
    }

    void OnEnable()
    {
        TargetScore.OnHit += OnHit;
        GameManager.RoundStarted += OnRoundStarted;
        Bird.Finished += OnBirdFinished;
    }

    void OnDisable()
    {
        TargetScore.OnHit -= OnHit;
        GameManager.RoundStarted -= OnRoundStarted;
        Bird.Finished -= OnBirdFinished;
    }

    void OnRoundStarted(LevelSettings level)
    {
        Clear();
        title.text = $"TARGET CAM  <size=70%><color=#FFD23A>{level.levelName}</color></size>";
    }

    void OnHit(TargetScore target, int points, Vector3 worldPoint)
    {
        var gm = GameManager.Instance;
        if (gm != null && !gm.IsPlaying) return;   // only count arrows during a round

        // same maths as the scoring: the hit in the target face's own coordinates (-0.5..0.5)
        Transform targetFace = target.transform.Find("Face");
        if (targetFace == null) targetFace = target.transform;
        Vector3 local = targetFace.InverseTransformPoint(worldPoint);
        Vector2 p = new Vector2(mirrorX ? -local.x : local.x, local.y);
        p = Vector2.ClampMagnitude(p, 0.6f);       // hits on the straw outside the face stay on the board

        AddDot(p);
        ringCount[Mathf.Clamp(points, 0, 10)]++;
        arrows++;
        total += points;
        lastPoints = points;
        lastWasBird = false;
        UpdateTally();

        if (pulse != null) StopCoroutine(pulse);
        pulse = StartCoroutine(Pulse());
    }

    // a bird was hit: add its bonus points (20 on Easy, 50 on Hard, from the level settings)
    void OnBirdFinished(Bird bird, bool wasHit)
    {
        var gm = GameManager.Instance;
        if (!wasHit || gm == null || !gm.IsPlaying || gm.CurrentLevel == null) return;
        birdHits++;
        birdTotal += gm.CurrentLevel.birdPoints;
        lastWasBird = true;
        UpdateTally();
    }

    // ------------------------------------------------------------------ board

    void Build()
    {
        // wooden board and two posts down to the ground
        Block("Board", new Vector3(0.33f, -0.02f, 0.03f), new Vector3(1.6f, 1.1f, 0.04f), frameMaterial);
        float bottom = -0.57f;
        // posts reach the ground whatever the board's height and scale
        float postHeight = Mathf.Max(0.1f, transform.position.y / Mathf.Max(0.01f, transform.lossyScale.y) + bottom);
        foreach (float x in new[] { -0.3f, 0.95f })
            Block("Post", new Vector3(x, bottom - postHeight / 2f, 0.04f), new Vector3(0.06f, postHeight, 0.06f), frameMaterial);

        // the close-up target face (inside a group so the whole face can "zoom" on a hit)
        faceGroup = new GameObject("FaceGroup").transform;
        faceGroup.SetParent(transform, false);
        faceGroup.localPosition = new Vector3(0f, -0.05f, 0f);

        var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(face.GetComponent<Collider>());
        face.name = "Face";
        face.transform.SetParent(faceGroup, false);
        face.transform.localScale = new Vector3(faceSize, faceSize, 1f);
        if (faceMaterial != null) face.GetComponent<Renderer>().sharedMaterial = faceMaterial;

        markersRoot = new GameObject("Dots").transform;
        markersRoot.SetParent(faceGroup, false);
        markersRoot.localPosition = new Vector3(0f, 0f, -0.012f);   // just in front of the face

        title = Text("Title", new Vector3(0.33f, 0.44f, -0.01f), new Vector2(1.5f, 0.14f), TextAlignmentOptions.Center);
        tally = Text("Tally", new Vector3(0.8f, -0.05f, -0.01f), new Vector2(0.5f, 0.85f), TextAlignmentOptions.TopLeft);
    }

    void Clear()
    {
        foreach (var d in dots) Destroy(d);
        dots.Clear();
        System.Array.Clear(ringCount, 0, ringCount.Length);
        arrows = total = 0;
        birdHits = birdTotal = 0;
        lastPoints = -1;
        lastWasBird = false;
        lastDot = null;
        lastRim = null;
        title.text = "TARGET CAM";
        UpdateTally();
    }

    // each dot = a black hole with a thin coloured rim behind it
    void AddDot(Vector2 p)
    {
        if (lastRim != null) Tint(lastRim, rimColour);   // previous newest dot goes back to a white rim

        var dot = new GameObject("Dot").transform;
        dot.SetParent(markersRoot, false);
        dot.localPosition = new Vector3(p.x * faceSize, p.y * faceSize, 0f);

        lastRim = Disc(dot, "Rim", 0.046f, 0.002f, latestRimColour);
        Disc(dot, "Hole", 0.034f, -0.002f, dotColour);

        dots.Add(dot.gameObject);
        lastDot = dot;
    }

    Renderer Disc(Transform parent, string name, float size, float z, Color colour)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, 0f, z);
        go.transform.localScale = new Vector3(size, size, 0.008f);   // flat disc on the face
        var r = go.GetComponent<Renderer>();
        Tint(r, colour);
        return r;
    }

    // ring counts in two columns: 10-6 on the left, 5-1 on the right; the ring just hit is gold
    void UpdateTally()
    {
        string Entry(int ring)
        {
            string colour = !lastWasBird && ring == lastPoints ? "#FFD23A" : "#FFFFFF";
            return $"<color={colour}>{ring,2}: {ringCount[ring]}</color>";
        }

        float avg = arrows > 0 ? (float)total / arrows : 0f;
        var s = new System.Text.StringBuilder();
        s.Append($"ARROWS {arrows}\nAVG {avg:0.0}\n\n");
        for (int i = 0; i < 5; i++)
            s.Append($"{Entry(10 - i)}<pos=55%>{Entry(5 - i)}\n");
        string outsideColour = !lastWasBird && lastPoints == 0 ? "#FFD23A" : "#FFFFFF";
        s.Append($"<color={outsideColour}>Outside: {ringCount[0]}</color>\n");
        int each = GameManager.Instance != null && GameManager.Instance.CurrentLevel != null
                 ? GameManager.Instance.CurrentLevel.birdPoints : 20;
        string birdColour = lastWasBird ? "#FFD23A" : "#9BE7FF";
        s.Append($"<color={birdColour}>BIRDS: {birdHits} x {each} = +{birdTotal}</color>");
        tally.text = s.ToString();
    }

    // newest dot pops from big to normal, and the face gives a quick zoom pulse
    IEnumerator Pulse()
    {
        const float time = 0.4f;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            if (lastDot != null) lastDot.localScale = Vector3.one * Mathf.Lerp(3f, 1f, k);
            faceGroup.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (lastDot != null) lastDot.localScale = Vector3.one;
        faceGroup.localScale = Vector3.one;
    }

    // ------------------------------------------------------------------ helpers

    GameObject Block(string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());   // decoration only, arrows pass by
        go.name = name;
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    TextMeshPro Text(string name, Vector3 localPos, Vector2 size, TextAlignmentOptions align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localPos;
        var t = go.AddComponent<TextMeshPro>();
        t.rectTransform.sizeDelta = size;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMin = 0.2f;
        t.fontSizeMax = 4f;
        t.fontStyle = FontStyles.Bold;
        t.outlineWidth = 0.2f;                    // dark outline so it reads on the wood
        t.outlineColor = new Color32(0, 0, 0, 200);
        return t;
    }

    static void Tint(Renderer r, Color c)
    {
        var block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        block.SetColor("_BaseColor", c);
        block.SetColor("_Color", c);
        r.SetPropertyBlock(block);
    }
}
