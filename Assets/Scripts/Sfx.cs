using System.Collections.Generic;
using UnityEngine;

// Plays the game's sound effects. No setup needed in the scene:
// the clips are loaded by name from Assets/Resources/Sounds (e.g. "release" = Sounds/release.wav).
// Sounds are 3D (spatial) by default, so they come from where they happen: the bow in your hands,
// the target 20 m away, a bird flying from left to right.
public static class Sfx
{
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    static AudioClip Get(string name)
    {
        if (!clips.TryGetValue(name, out var clip))
        {
            clip = Resources.Load<AudioClip>("Sounds/" + name);
            if (clip == null) Debug.LogWarning($"[Sfx] No sound called '{name}' in Assets/Resources/Sounds");
            clips[name] = clip;   // remember it (even if missing, so we only warn once)
        }
        return clip;
    }

    // one-shot sound at a position. spatial = false for "UI" sounds that should sound the same everywhere
    public static void Play(string name, Vector3 position, float volume = 1f, float pitch = 1f, bool spatial = true)
    {
        var clip = Get(name);
        if (clip == null) return;

        var go = new GameObject("Sfx_" + name);
        go.transform.position = position;
        var source = go.AddComponent<AudioSource>();
        Setup(source, spatial);
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.05f, pitch) + 0.1f);
    }

    // looping sound that travels with an object (used for the bird call)
    public static AudioSource Attach(string name, GameObject target, float volume = 1f)
    {
        var clip = Get(name);
        if (clip == null) return null;

        var source = target.AddComponent<AudioSource>();
        Setup(source, true);
        source.clip = clip;
        source.volume = volume;
        source.loop = true;
        source.time = Random.value * clip.length;   // so several birds don't call in sync
        source.Play();
        return source;
    }

    static void Setup(AudioSource s, bool spatial)
    {
        s.playOnAwake = false;
        s.spatialBlend = spatial ? 1f : 0f;     // 1 = fully 3D
        s.spatialize = spatial;                 // uses the HRTF spatializer if one is selected in Project Settings > Audio
        s.rolloffMode = AudioRolloffMode.Logarithmic;   // quieter with distance, like real sound
        s.minDistance = 1.5f;
        s.maxDistance = 60f;
        s.dopplerLevel = 1f;                    // moving sources (birds) shift pitch as they pass
    }
}
