using UnityEngine;

// puddles and bins, if the player touches one it's game over
public class Hazard : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        if (GameManager.I != null) GameManager.I.PlayerHit();
    }
}
