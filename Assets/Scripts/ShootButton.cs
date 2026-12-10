using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// A menu sign (START, EASY, HARD, PLAY AGAIN). Two ways to press it:
//   - point a controller at it and pull the trigger (MenuPointer)
//   - or shoot it with an arrow (ArrowFlight)
// Put it on a Cube: the cube's Box Collider is what gets hit.
// It makes its own text label on the front, so no extra objects are needed.
[RequireComponent(typeof(Collider))]
public class ShootButton : MonoBehaviour
{
    [SerializeField] string label = "START";
    [SerializeField] Color textColor = Color.white;
    [SerializeField] Color hoverColor = new Color(1f, 0.82f, 0.23f);   // gold when pointed at

    public static readonly List<ShootButton> Active = new List<ShootButton>();   // signs currently visible
    public event Action Shot;   // GameManager listens to this

    TextMeshPro text;
    bool busy;

    public string Label
    {
        get => label;
        set { label = value; if (text != null) text.text = value; }
    }

    void Awake()
    {
        // label as a child, counter-scaled so the cube's stretch doesn't squash the letters
        var go = new GameObject("Label");
        go.transform.SetParent(transform, false);
        Vector3 s = transform.lossyScale;
        go.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
        go.transform.localPosition = new Vector3(0f, 0f, -0.5f - 0.01f / s.z);   // just in front of the face towards the player

        text = go.AddComponent<TextMeshPro>();
        text.text = label;
        text.color = textColor;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;          // fits the text to the sign
        text.fontSizeMin = 0.5f;
        text.fontSizeMax = 10f;
        text.rectTransform.sizeDelta = new Vector2(s.x * 0.9f, s.y * 0.8f);
    }

    void OnEnable() => Active.Add(this);

    void OnDisable()
    {
        Active.Remove(this);
        busy = false;          // if the sign gets hidden mid-press, reset it
        SetHover(false);
    }

    public void SetHover(bool on)
    {
        if (text != null) text.color = on ? hoverColor : textColor;
    }

    // hand = the controller that pressed it (None = it was shot, so buzz the bow hand)
    public void Press(OVRInput.Controller hand = OVRInput.Controller.None)
    {
        if (!busy) StartCoroutine(PressRoutine(hand));
    }

    IEnumerator PressRoutine(OVRInput.Controller hand)
    {
        busy = true;
        Sfx.Play("click", transform.position);

        if (hand == OVRInput.Controller.None && BowGrab.Instance != null && BowGrab.Instance.IsHeld)
            hand = BowGrab.Instance.BowHand;
        if (hand != OVRInput.Controller.None) OVRInput.SetControllerVibration(1f, 0.5f, hand);

        // quick "punch" so you can see it was pressed
        Vector3 start = transform.localScale;
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            transform.localScale = start * (1f + 0.15f * Mathf.Sin(t / 0.25f * Mathf.PI));
            yield return null;
        }
        transform.localScale = start;

        if (hand != OVRInput.Controller.None) OVRInput.SetControllerVibration(0f, 0f, hand);
        busy = false;
        Shot?.Invoke();
    }
}
