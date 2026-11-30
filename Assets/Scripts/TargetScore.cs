using System;
using System.Collections;
using UnityEngine;

// Works out the ring score from where an arrow hits the face.
// 10 equal-width rings like a real archery target: 10 in the gold centre, 1 on the outer white ring.
// Also gives feedback: a floating score and a little wobble.
public class TargetScore : MonoBehaviour
{
    [Tooltip("The Face quad of this target")]
    [SerializeField] Transform face;

    // the round manager will listen to this later (target, points, where it hit)
    public static event Action<TargetScore, int, Vector3> OnHit;

    Coroutine wobble;

    void Awake()
    {
        // forgot to fill the Face slot? find the child called "Face" instead of crashing
        if (face == null) face = transform.Find("Face");
        if (face == null) Debug.LogWarning($"[TargetScore] {name}: no Face assigned, scoring from the target centre");
    }

    public int RegisterHit(Vector3 worldPoint)
    {
        Transform face = this.face != null ? this.face : transform;
        // convert the hit into the face's own coordinates. The quad goes from -0.5 to +0.5,
        // so this works whatever size the face is scaled to.
        Vector3 local = face.InverseTransformPoint(worldPoint);
        float r = new Vector2(local.x, local.y).magnitude / 0.5f;   // 0 = dead centre, 1 = outer edge

        int points = r <= 1f ? Mathf.Clamp(10 - Mathf.FloorToInt(r * 10f), 1, 10) : 0;

        OnHit?.Invoke(this, points, worldPoint);

        // feedback
        Color col = points >= 9 ? new Color(1f, 0.82f, 0.23f)    // gold
                  : points >= 7 ? new Color(1f, 0.35f, 0.3f)     // red
                  : Color.white;
        ScorePopup.Spawn(worldPoint + Vector3.up * 0.3f, points > 0 ? "+" + points : "0", col);
        if (wobble != null) StopCoroutine(wobble);
        wobble = StartCoroutine(Wobble());

        Debug.Log($"[TargetScore] {name}: {points} points");
        return points;
    }

    IEnumerator Wobble()
    {
        Quaternion start = transform.localRotation;
        for (float t = 0f; t < 0.35f; t += Time.deltaTime)
        {
            float angle = Mathf.Sin(t * 40f) * 2.5f * (1f - t / 0.35f);   // quick shake that dies away
            transform.localRotation = start * Quaternion.Euler(angle, 0f, 0f);
            yield return null;
        }
        transform.localRotation = start;
    }
}
