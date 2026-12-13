using UnityEngine;

// the pint, +1 when the player grabs it
public class Collectible : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        if (GameManager.I == null || GameManager.I.State != GameState.Playing) return;

        GameManager.I.AddPint();
        Destroy(gameObject);
    }
}
