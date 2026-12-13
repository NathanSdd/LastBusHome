using UnityEngine;

// spawns puddles, bins and pints just off the right side of the screen
// each level gives it different settings (faster, more bins, double hazards...)
public class Spawner : MonoBehaviour
{
    [Header("Prefabs")]
    public GameObject puddlePrefab;
    public GameObject binPrefab;
    public GameObject pintPrefab;

    [Header("Positions")]
    public float spawnX = 7f;            // a bit past the right edge
    public float groundY = -0.8125f;     // top of the pavement
    public float doubleGap = 0.7f;       // space between the puddle and the bin in a double (wider = harder at low speed)
    public float trapGapTime = 0.75f;    // seconds between the 2 hazards of a trap (jump takes about 0.56s)

    LevelSettings level;
    bool running;
    float timer;

    public void Begin(LevelSettings settings)
    {
        level = settings;
        running = true;
        timer = 1.5f;   // little break at the start of every level
    }

    public void Stop() { running = false; }

    void Update()
    {
        var gm = GameManager.I;
        if (!running || level == null || gm == null || gm.State != GameState.Playing) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        // time to the next hazard, gets shorter as the level goes on (+ a bit random)
        float interval = Mathf.Lerp(level.intervalStart, level.intervalEnd, gm.Progress) * Random.Range(0.95f, 1.25f);
        timer = interval;

        // don't spawn anything in the last 2 secs so the bus stop has a clear path
        if (gm.Elapsed > gm.levelDuration - 2f) return;

        if (Random.value < level.trapChance)
        {
            SpawnTrap(gm.Speed);
            timer += trapGapTime;   // the trap takes longer to go past
        }
        else SpawnHazard(spawnX, gm.Speed * interval, true);
    }

    // one hazard (or a double), maybe with a pint. returns how wide it is
    float SpawnHazard(float x, float distanceToNext, bool allowPints)
    {
        float width;
        if (Random.value < level.doubleChance)
        {
            // double: puddle then a bin straight after, one long jump clears both
            Instantiate(puddlePrefab, new Vector3(x, groundY, 0f), Quaternion.identity);
            Instantiate(binPrefab, new Vector3(x + doubleGap, groundY, 0f), Quaternion.identity);
            width = doubleGap;
        }
        else
        {
            var hazard = Random.value < level.binChance ? binPrefab : puddlePrefab;
            Instantiate(hazard, new Vector3(x, groundY, 0f), Quaternion.identity);
            width = 0f;
        }

        if (!allowPints) return width;

        float r = Random.value;
        if (r < level.airPintChance)
        {
            // risky one: pint high above the hazard, need a perfect jump to get it
            Instantiate(pintPrefab, new Vector3(x + width * 0.5f, groundY + level.airPintHeight, 0f), Quaternion.identity);
        }
        else if (r < level.airPintChance + level.groundPintChance)
        {
            // easy one: pint on the ground halfway to the next hazard
            Instantiate(pintPrefab, new Vector3(x + width + distanceToNext * 0.5f, groundY, 0f), Quaternion.identity);
        }
        return width;
    }

    // trap: 2 hazards close together and a pint in the gap
    // you have to land in the gap (grab the pint) and jump again straight away
    void SpawnTrap(float speed)
    {
        float firstWidth = SpawnHazard(spawnX, 0f, false);
        float gap = speed * trapGapTime;
        float secondX = spawnX + firstWidth + gap;
        Instantiate(pintPrefab, new Vector3(spawnX + firstWidth + gap * 0.7f, groundY, 0f), Quaternion.identity);
        SpawnHazard(secondX, 0f, false);
    }
}
