using UnityEngine;

// the bus stop at the end of every level
// on the last level the bus is waiting there too
public class FinishLine : MonoBehaviour
{
    public Transform player;
    public GameObject bus;
    public float spawnX = 10f;

    public void Activate(bool withBus)
    {
        Vector3 p = transform.position;
        p.x = spawnX;
        transform.position = p;
        if (bus != null) bus.SetActive(withBus);
        gameObject.SetActive(true);
    }

    public void Hide() { gameObject.SetActive(false); }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.State != GameState.Playing || player == null) return;
        if (transform.position.x <= player.position.x + 0.6f) gm.ReachedStop();
    }
}
