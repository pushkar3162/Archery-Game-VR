using System.Collections;
using UnityEngine;

// Sends bonus birds across the range in waves during a round.
// Speed, distance, height, birds per wave and points all come from the level (LevelSettings),
// so EASY birds are slow and close and HARD birds are fast and far.
// Adaptive difficulty: hit birds in a row -> they speed up, keep missing -> they slow down,
// but never outside that level's min/max speed.
public class BirdSpawner : MonoBehaviour
{
    [SerializeField] Material bodyMaterial;
    [SerializeField] Material beakMaterial;
    [Tooltip("Birds start this far to the left/right of the range centre and fly to the other side")]
    [SerializeField] float sideX = 12f;
    [SerializeField] float firstWaveDelay = 4f;
    [Tooltip("1 = normal size. Bigger birds are easier to see and hit")]
    [SerializeField] float birdSize = 1.4f;

    [Header("Adaptive speed")]
    [SerializeField] int hitsToSpeedUp = 2;
    [SerializeField] int missesToSlowDown = 3;
    [SerializeField] float speedUp = 1.15f;
    [SerializeField] float slowDown = 0.85f;

    LevelSettings level;
    float speed;
    int hitStreak, missStreak;
    Coroutine waves;

    void OnEnable()
    {
        GameManager.RoundStarted += OnRoundStarted;
        GameManager.RoundEnded += OnRoundEnded;
        Bird.Finished += OnBirdFinished;
    }

    void OnDisable()
    {
        GameManager.RoundStarted -= OnRoundStarted;
        GameManager.RoundEnded -= OnRoundEnded;
        Bird.Finished -= OnBirdFinished;
    }

    void OnRoundStarted(LevelSettings l)
    {
        level = l;
        speed = l.birdStartSpeed;   // every round starts at the level's normal speed
        hitStreak = missStreak = 0;
        if (waves != null) StopCoroutine(waves);
        waves = StartCoroutine(Waves());
    }

    void OnRoundEnded(LevelSettings l, int score)
    {
        if (waves != null) StopCoroutine(waves);
        waves = null;
        level = null;
        Bird.ClearAll();
    }

    IEnumerator Waves()
    {
        yield return new WaitForSeconds(firstWaveDelay);
        while (level != null)
        {
            int count = Random.Range(1, level.birdsPerWave + 1);
            for (int i = 0; i < count; i++)
            {
                SpawnBird();
                yield return new WaitForSeconds(0.7f);   // small gap between birds in a wave
            }
            yield return new WaitForSeconds(level.waveInterval);
        }
    }

    void SpawnBird()
    {
        bool fromLeft = Random.value < 0.5f;
        float startX = fromLeft ? -sideX : sideX;
        Vector3 dir = fromLeft ? Vector3.right : Vector3.left;
        float z = Random.Range(level.birdDistance.x, level.birdDistance.y);
        float y = Random.Range(level.birdHeight.x, level.birdHeight.y);

        Bird.Create(bodyMaterial, beakMaterial, new Vector3(startX, y, z), dir,
                    speed * Random.Range(0.9f, 1.1f), -startX, level.birdPoints, birdSize);
    }

    // dynamic difficulty adjustment
    void OnBirdFinished(Bird bird, bool wasHit)
    {
        if (level == null) return;

        if (wasHit) { hitStreak++; missStreak = 0; }
        else        { missStreak++; hitStreak = 0; }

        if (hitStreak >= hitsToSpeedUp)
        {
            speed = Mathf.Min(speed * speedUp, level.birdMaxSpeed);
            hitStreak = 0;
            Debug.Log($"[BirdSpawner] Doing well - birds faster: {speed:0.0} m/s");
        }
        else if (missStreak >= missesToSlowDown)
        {
            speed = Mathf.Max(speed * slowDown, level.birdMinSpeed);
            missStreak = 0;
            Debug.Log($"[BirdSpawner] Struggling - birds slower: {speed:0.0} m/s");
        }
    }
}
