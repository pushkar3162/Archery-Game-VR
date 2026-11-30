using TMPro;
using UnityEngine;

// Floating "+9" that rises, faces the player and fades out.
// Uses TextMeshPro (works in both eyes on Quest).
public class ScorePopup : MonoBehaviour
{
    TextMeshPro tmp;
    Transform cam;
    float age;

    public static void Spawn(Vector3 position, string text, Color color)
    {
        var go = new GameObject("ScorePopup");
        go.transform.position = position;
        var popup = go.AddComponent<ScorePopup>();
        popup.tmp = go.AddComponent<TextMeshPro>();
        popup.tmp.text = text;
        popup.tmp.color = color;
        popup.tmp.fontSize = 3f;
        popup.tmp.fontStyle = FontStyles.Bold;
        popup.tmp.alignment = TextAlignmentOptions.Center;
        popup.tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);
        popup.cam = Camera.main != null ? Camera.main.transform : null;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * 0.4f * Time.deltaTime;

        if (cam != null)
        {
            // face the player, and grow with distance so a hit at 30 m is still readable
            transform.rotation = Quaternion.LookRotation(transform.position - cam.position);
            float dist = Vector3.Distance(transform.position, cam.position);
            transform.localScale = Vector3.one * Mathf.Max(0.5f, dist / 8f);
        }

        tmp.alpha = 1f - Mathf.Clamp01((age - 0.7f) / 0.5f);   // fade out at the end
        if (age > 1.2f) Destroy(gameObject);
    }
}
