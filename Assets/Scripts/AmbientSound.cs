using UnityEngine;

// Plays a looping background sound (e.g. wind) for the whole game.
// The clip is loaded by name from Assets/Resources/Sounds, like the other sound effects.
// Spatial off = background sound heard the same everywhere (good for wind).
// Spatial on  = the sound comes from this object's position (e.g. birdsong from a tree).
public class AmbientSound : MonoBehaviour
{
    [SerializeField] string soundName = "wind";
    [Range(0f, 1f)] [SerializeField] float volume = 0.3f;
    [SerializeField] bool spatial = false;

    void Start()
    {
        AudioSource source = Sfx.Attach(soundName, gameObject, volume);   // loops forever
        if (source == null) return;

        if (spatial)
        {
            source.minDistance = 8f;      // full volume within 8 m, fades out further away
            source.maxDistance = 80f;
            source.dopplerLevel = 0f;     // it doesn't move, so no Doppler
        }
        else
        {
            source.spatialBlend = 0f;     // plain stereo background
            source.spatialize = false;
        }
    }
}
