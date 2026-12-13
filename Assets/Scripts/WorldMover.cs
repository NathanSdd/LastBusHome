using UnityEngine;

// moves pints, puddles, bins and the bus stop left at the same speed as the pavement
// and deletes them when they're off screen so they don't pile up
public class WorldMover : MonoBehaviour
{
    public float destroyX = -8f;
    public bool destroyOffscreen = true;

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;

        transform.position += Vector3.left * gm.Speed * Time.deltaTime;
        if (destroyOffscreen && transform.position.x < destroyX) Destroy(gameObject);
    }
}
