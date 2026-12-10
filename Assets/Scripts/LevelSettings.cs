using UnityEngine;

// One asset per level (EASY / MEDIUM / HARD). All levels share the same code,
// only these numbers change. Create with: right-click in Project > Create > Archery > Level Settings
[CreateAssetMenu(menuName = "Archery/Level Settings", fileName = "Level_")]
public class LevelSettings : ScriptableObject
{
    public string levelName = "EASY";
    [Tooltip("Length of a round in seconds")]
    public float roundTime = 60f;

    [Header("Bonus birds")]
    public float birdStartSpeed = 2.5f;
    public float birdMinSpeed = 2f;
    public float birdMaxSpeed = 3.5f;
    [Tooltip("How far away the birds fly (min, max) in metres")]
    public Vector2 birdDistance = new Vector2(8f, 12f);
    [Tooltip("How high the birds fly (min, max) in metres - keep them above the target")]
    public Vector2 birdHeight = new Vector2(3f, 5f);
    public int birdsPerWave = 1;
    [Tooltip("Seconds between bird waves")]
    public float waveInterval = 12f;
    public int birdPoints = 20;
}
