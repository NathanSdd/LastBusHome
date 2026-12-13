using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Menu, HowTo, Playing, Paused, LevelComplete, Won, Lost }

// settings for one level, I can tweak these in the inspector
[System.Serializable]
public class LevelSettings
{
    public string streetName = "O'CONNELL ST";
    public float speed = 3.5f;          // how fast the street moves
    public float intervalStart = 2.6f;  // seconds between hazards at the start of the level
    public float intervalEnd = 2.2f;    // ...and at the end of the level
    [Range(0, 1)] public float binChance = 0.3f;
    [Range(0, 1)] public float doubleChance = 0f;     // puddle + bin together, need a long jump
    [Range(0, 1)] public float trapChance = 0f;       // 2 hazards close together with a pint in the gap
    [Range(0, 1)] public float airPintChance = 0.25f; // pint up in the air above a hazard
    public float airPintHeight = 1.3f;                // higher = you have to jump at exactly the right time
    [Range(0, 1)] public float groundPintChance = 0.15f; // free pint on the pavement
}

// runs the whole game: menu -> 5 levels -> win / game over
// also keeps the speed, the timer and how many pints you got
public class GameManager : MonoBehaviour
{
    public static GameManager I;

    // these survive the scene reload so try again can go back to the same level
    static bool skipMenu;
    static int startLevel;
    static int startPints;

    [Header("Levels")]
    public float levelDuration = 60f;   // 1 min per level, 5 levels = 5 mins
    public LevelSettings[] levels =
    {
        // the last 2 levels are a lot faster, that's on purpose
        new LevelSettings { streetName = "O'CONNELL ST", speed = 5f,    intervalStart = 1.5f,  intervalEnd = 1.25f, binChance = 0.4f,  doubleChance = 0.15f, trapChance = 0.2f,  airPintChance = 0.3f,  airPintHeight = 1.15f, groundPintChance = 0.1f },
        new LevelSettings { streetName = "TEMPLE BAR",   speed = 6.5f,  intervalStart = 1.25f, intervalEnd = 1.05f, binChance = 0.5f,  doubleChance = 0.2f,  trapChance = 0.3f,  airPintChance = 0.3f,  airPintHeight = 1.2f,  groundPintChance = 0.05f },
        new LevelSettings { streetName = "GRAFTON ST",   speed = 8f,    intervalStart = 1.05f, intervalEnd = 0.9f,  binChance = 0.55f, doubleChance = 0.3f,  trapChance = 0.35f, airPintChance = 0.35f, airPintHeight = 1.25f, groundPintChance = 0f },
        new LevelSettings { streetName = "DAME ST",      speed = 10f,   intervalStart = 0.95f, intervalEnd = 0.8f,  binChance = 0.6f,  doubleChance = 0.35f, trapChance = 0.4f,  airPintChance = 0.35f, airPintHeight = 1.3f,  groundPintChance = 0f },
        new LevelSettings { streetName = "CAMDEN ST",    speed = 12f,   intervalStart = 0.85f, intervalEnd = 0.7f,  binChance = 0.6f,  doubleChance = 0.4f,  trapChance = 0.45f, airPintChance = 0.4f,  airPintHeight = 1.3f,  groundPintChance = 0f },
    };

    [Header("References")]
    public PlayerController player;
    public Spawner spawner;
    public FinishLine finish;
    public UIManager ui;

    public GameState State { get; private set; }
    public float Speed { get; private set; }     // how fast the street moves right now
    public float Elapsed { get; private set; }   // seconds since this level started
    public int Pints { get; private set; }
    public int LevelIndex { get; private set; }  // 0 to 4
    public int LevelCount => levels.Length;
    public LevelSettings Level => levels[LevelIndex];
    public float Progress => Mathf.Clamp01(Elapsed / levelDuration);
    public bool IsLastLevel => LevelIndex >= levels.Length - 1;

    bool finishSpawned;
    int pintsAtLevelStart;

    void Awake()
    {
        I = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (skipMenu)
        {
            skipMenu = false;
            LevelIndex = startLevel;
            Pints = startPints;
            StartLevel();
        }
        else ShowMenu();
    }

    // ---------- menu buttons ----------

    public void ShowMenu()
    {
        State = GameState.Menu;
        Speed = 0f;
        player.SetIdle();
        ui.ShowMenu(BestScore());
    }

    public void ShowHowTo()
    {
        State = GameState.HowTo;
        ui.ShowHowTo();
    }

    // PLAY on the menu = start from level 1
    public void StartRun()
    {
        LevelIndex = 0;
        Pints = 0;
        StartLevel();
    }

    void StartLevel()
    {
        State = GameState.Playing;
        Elapsed = 0f;
        Speed = Level.speed;
        finishSpawned = false;
        pintsAtLevelStart = Pints;

        player.StartRunning();
        spawner.Begin(Level);
        ui.ShowHUD();
        ui.ShowLevelIntro("LEVEL " + (LevelIndex + 1) + " - " + Level.streetName);
        if (AudioManager.I != null) AudioManager.I.PlayMusic();
    }

    // NEXT LEVEL button on the level clear screen
    public void NextLevel()
    {
        ClearStreet();
        finish.Hide();
        LevelIndex++;
        StartLevel();
    }

    // TRY AGAIN = same level again with the pints you had when it started
    public void Restart()
    {
        skipMenu = true;
        startLevel = State == GameState.Won ? 0 : LevelIndex;
        startPints = State == GameState.Won ? 0 : pintsAtLevelStart;
        Reload();
    }

    public void BackToMenu()
    {
        skipMenu = false;
        Reload();
    }

    void Reload()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    // ---------- every frame ----------

    void Update()
    {
        if (State == GameState.Playing)
        {
            if (InputHelper.PausePressed()) { Pause(); return; }

            Elapsed += Time.deltaTime;
            // speeds up a little bit inside the level too (10% by the end)
            Speed = Mathf.Lerp(Level.speed, Level.speed * 1.1f, Progress);

            // minute's up, stop spawning and send in the bus stop (with the bus on the last level)
            if (!finishSpawned && Elapsed >= levelDuration)
            {
                finishSpawned = true;
                spawner.Stop();
                finish.Activate(IsLastLevel);
            }

            ui.UpdateHUD(Pints, Progress, levelDuration - Elapsed, LevelIndex + 1, LevelCount);
        }
        else if (State == GameState.Paused)
        {
            if (InputHelper.PausePressed()) Resume();
        }
    }

    public void Pause()
    {
        State = GameState.Paused;
        Time.timeScale = 0f;   // freezes everything
        ui.ShowPause(true);
    }

    public void Resume()
    {
        State = GameState.Playing;
        Time.timeScale = 1f;
        ui.ShowPause(false);
        player.StartRunning();   // so clicking RESUME doesn't make him jump straight away
    }

    // ---------- called by the pint / hazards / bus stop ----------

    public void AddPint()
    {
        Pints++;
        if (AudioManager.I != null) AudioManager.I.PlayPint();
    }

    // the bus stop reached the player
    public void ReachedStop()
    {
        if (State != GameState.Playing) return;
        if (IsLastLevel) { Win(); return; }

        State = GameState.LevelComplete;
        Speed = 0f;
        player.Celebrate();
        SaveBest();
        StartCoroutine(ShowAfter(0.6f, () => ui.ShowLevelComplete(LevelIndex + 1, LevelCount, Pints)));
    }

    public void PlayerHit()
    {
        if (State != GameState.Playing) return;
        State = GameState.Lost;
        Speed = 0f;
        spawner.Stop();
        player.Crash();
        if (AudioManager.I != null) { AudioManager.I.PlayHit(); AudioManager.I.StopMusic(); }
        SaveBest();
        // wait a sec so you can see him fall before the game over screen
        StartCoroutine(ShowAfter(1f, () => ui.ShowGameOver(Pints, BestScore(), LevelIndex + 1, LevelCount, Elapsed)));
    }

    void Win()
    {
        State = GameState.Won;
        Speed = 0f;
        player.Celebrate();
        if (AudioManager.I != null) { AudioManager.I.StopMusic(); AudioManager.I.PlayWin(); }
        SaveBest();
        StartCoroutine(ShowAfter(0.8f, () => ui.ShowWin(Pints, BestScore())));
    }

    // gets rid of any puddles/bins/pints still on screen before the next level
    void ClearStreet()
    {
        foreach (var m in FindObjectsByType<WorldMover>(FindObjectsSortMode.None))
            if (m.destroyOffscreen) Destroy(m.gameObject);
    }

    IEnumerator ShowAfter(float seconds, System.Action action)
    {
        yield return new WaitForSeconds(seconds);
        action();
    }

    // best score is saved on the computer with PlayerPrefs
    void SaveBest()
    {
        if (Pints > BestScore()) PlayerPrefs.SetInt("BestPints", Pints);
    }

    int BestScore() { return PlayerPrefs.GetInt("BestPints", 0); }
}
