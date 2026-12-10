using System;
using TMPro;
using UnityEngine;

// Runs the game: START -> choose level -> 60 s round -> results -> PLAY AGAIN.
//   Start:       START sign + How to Play sign visible
//   LevelSelect: the level signs (EASY / HARD) are visible
//   Playing:     only the chosen target is shown, timer counts down, hits add to the score
//   Results:     score + best score on the board, START sign comes back as PLAY AGAIN
public class GameManager : MonoBehaviour
{
    [Serializable]
    public class Level
    {
        public LevelSettings settings;
        public ShootButton button;    // the EASY / HARD sign
        public TargetScore target;    // the target used for this level (10 m / 30 m)
        [NonSerialized] public Vector3 home;   // where the target normally stands
    }

    public enum State { Start, LevelSelect, Playing, Results }

    [Header("Menu")]
    [SerializeField] ShootButton startButton;
    [SerializeField] GameObject howToPlaySign;      // optional
    [SerializeField] GameObject levelSelectGroup;   // parent of the level signs

    [Header("Levels (e.g. EASY, HARD)")]
    [SerializeField] Level[] levels;
    [Tooltip("During a round the chosen target slides to this X, straight in front of the player")]
    [SerializeField] float laneX = 0f;

    [Header("Scoreboard")]
    [SerializeField] TextMeshPro board;

    [Header("Auto-setup (only used when a slot above is empty)")]
    [Tooltip("Material for signs the game creates itself, e.g. M_Wood")]
    [SerializeField] Material signMaterial;
    [SerializeField] Vector3 startButtonPosition = new Vector3(0f, 1.5f, 5f);
    [SerializeField] Vector3 signScale = new Vector3(1.6f, 0.6f, 0.1f);
    [SerializeField] Vector3 boardPosition = new Vector3(0f, 5f, 33.4f);
    [Tooltip("Adds a solid board behind the score text")]
    [SerializeField] bool addBoardBacking = true;
    [Tooltip("Board colour, e.g. a dark material. Empty = uses Sign Material")]
    [SerializeField] Material boardMaterial;

    public static GameManager Instance { get; private set; }
    public static event Action<LevelSettings> RoundStarted;   // birds will listen to these
    public static event Action<LevelSettings, int> RoundEnded;

    public State Current { get; private set; }
    public LevelSettings CurrentLevel => current?.settings;
    public bool IsPlaying => Current == State.Playing;

    Level current;
    int score;
    float timeLeft;
    int lastTick;

    void Awake()
    {
        Instance = this;
        AutoSetup();
        if (GetComponent<MenuPointer>() == null) gameObject.AddComponent<MenuPointer>();   // point + trigger to pick
        startButton.Shot += ShowLevelSelect;
        foreach (var level in levels)
        {
            var l = level;                       // copy for the lambda
            if (l.settings == null || l.target == null)
                Debug.LogError("[GameManager] A level is missing its Settings or Target - fill both in the Levels list");
            else l.home = l.target.transform.position;
            l.button.Shot += () => StartRound(l);
        }
        if (board != null)
        {
            board.alignment = TextAlignmentOptions.Center;
            board.enableAutoSizing = true;
            board.fontSizeMin = 1f;
            board.fontSizeMax = 40f;
        }
    }

    void OnEnable()  { TargetScore.OnHit += OnTargetHit; }
    void OnDisable() { TargetScore.OnHit -= OnTargetHit; }

    void Start() => ShowStart();

    void ShowStart()
    {
        Current = State.Start;
        startButton.Label = "START";
        startButton.gameObject.SetActive(true);
        if (howToPlaySign != null) howToPlaySign.SetActive(true);
        levelSelectGroup.SetActive(false);
        ShowAllTargets();
        SetBoard("VR ARCHERY\n<size=60%>Grab the bow and shoot START</size>");
    }

    void ShowLevelSelect()
    {
        Current = State.LevelSelect;
        startButton.gameObject.SetActive(false);
        if (howToPlaySign != null) howToPlaySign.SetActive(false);
        levelSelectGroup.SetActive(true);
        ShowAllTargets();
        // e.g. "EASY 10 m  -  HARD 30 m", built from whatever levels are in the list
        var parts = new System.Collections.Generic.List<string>();
        foreach (var l in levels)
            parts.Add($"{l.settings.levelName} {Mathf.RoundToInt(l.target.transform.position.z)} m");
        SetBoard($"CHOOSE A LEVEL\n<size=60%>{string.Join("  -  ", parts)}</size>");
    }

    void StartRound(Level level)
    {
        current = level;
        score = 0;
        timeLeft = level.settings.roundTime;
        Current = State.Playing;

        levelSelectGroup.SetActive(false);
        foreach (var l in levels) l.target.gameObject.SetActive(l == level);   // only the chosen target
        // move it straight in front of the player, same distance as before
        level.target.transform.position = new Vector3(laneX, level.home.y, level.home.z);
        ClearArrows(level.target.transform);

        lastTick = -1;
        Sfx.Play("round_start", Vector3.zero, 0.8f, 1f, false);
        RoundStarted?.Invoke(level.settings);
    }

    void Update()
    {
        if (Current != State.Playing) return;

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f) { EndRound(); return; }

        int secs = Mathf.CeilToInt(timeLeft);
        if (secs <= 3 && secs != lastTick) { lastTick = secs; Sfx.Play("tick", Vector3.zero, 0.7f, 1f, false); }   // 3-2-1 beeps
        string timeColour = secs <= 10 ? "#FF5A4A" : "#FFFFFF";   // timer turns red for the last 10 s
        SetBoard($"{current.settings.levelName}\n<color={timeColour}>{secs / 60}:{secs % 60:00}</color>   SCORE {score}");
    }

    void EndRound()
    {
        Current = State.Results;
        string key = "best_" + current.settings.levelName;
        int best = PlayerPrefs.GetInt(key, 0);
        bool newBest = score > best;
        if (newBest) { best = score; PlayerPrefs.SetInt(key, best); PlayerPrefs.Save(); }

        RoundEnded?.Invoke(current.settings, score);
        Sfx.Play(newBest ? "new_best" : "time_up", Vector3.zero, 0.9f, 1f, false);

        SetBoard($"TIME'S UP!\nSCORE {score}\n<size=60%>{(newBest ? "<color=#FFD23A>NEW BEST!</color>" : $"Best {best}")}</size>");
        ShowAllTargets();
        startButton.Label = "PLAY AGAIN";
        startButton.gameObject.SetActive(true);
    }

    // birds will call this for bonus points
    public void AddPoints(int points)
    {
        if (IsPlaying) score += points;
    }

    void OnTargetHit(TargetScore target, int points, Vector3 where)
    {
        if (IsPlaying && target == current.target) score += points;
    }

    void ShowAllTargets()
    {
        foreach (var l in levels)
        {
            l.target.transform.position = l.home;   // back to its normal spot
            l.target.gameObject.SetActive(true);
        }
    }

    // remove arrows left stuck in the target from the last round
    static void ClearArrows(Transform target)
    {
        foreach (var arrow in target.GetComponentsInChildren<ArrowFlight>()) Destroy(arrow.gameObject);
    }

    // anything not set up in the scene gets made here, so the game always has a START button,
    // level signs and a scoreboard
    void AutoSetup()
    {
        if (startButton == null)
        {
            startButton = MakeSign("StartButton", "START", startButtonPosition, transform);
            Debug.Log("[GameManager] No START button assigned - created one");
        }

        if (levelSelectGroup == null)
        {
            levelSelectGroup = new GameObject("LevelSelect");
            levelSelectGroup.transform.SetParent(transform, false);
        }

        if (levels == null) levels = new Level[0];
        for (int i = 0; i < levels.Length; i++)
        {
            if (levels[i].button != null) continue;
            float x = (i - (levels.Length - 1) / 2f) * 2.4f;   // spread the signs side by side
            string name = levels[i].settings != null ? levels[i].settings.levelName : "LEVEL " + (i + 1);
            levels[i].button = MakeSign(name, name, new Vector3(x, startButtonPosition.y, startButtonPosition.z),
                                        levelSelectGroup.transform);
        }

        if (board == null)
        {
            var go = new GameObject("Scoreboard");
            go.transform.SetParent(transform, true);
            go.transform.position = boardPosition;
            board = go.AddComponent<TextMeshPro>();
            board.rectTransform.sizeDelta = new Vector2(12f, 3.5f);
        }

        // solid board behind the text so it reads like a real scoreboard
        if (addBoardBacking && board.transform.Find("Backing") == null)
        {
            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Backing";
            back.transform.SetParent(board.transform, false);
            Vector2 size = board.rectTransform.sizeDelta;
            back.transform.localPosition = new Vector3(0f, 0f, 0.08f);      // just behind the text
            back.transform.localScale = new Vector3(size.x + 0.6f, size.y + 0.6f, 0.1f);
            var mat = boardMaterial != null ? boardMaterial : signMaterial;
            if (mat != null) back.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }

    ShootButton MakeSign(string objectName, string label, Vector3 worldPos, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);   // comes with a Box Collider for the arrow to hit
        go.name = objectName;
        go.transform.SetParent(parent, true);
        go.transform.position = worldPos;
        go.transform.localScale = signScale;
        if (signMaterial != null) go.GetComponent<Renderer>().sharedMaterial = signMaterial;
        var button = go.AddComponent<ShootButton>();
        button.Label = label;
        return button;
    }

    void SetBoard(string text)
    {
        if (board != null) board.text = text;
    }
}
