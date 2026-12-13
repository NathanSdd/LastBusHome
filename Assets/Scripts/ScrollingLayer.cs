using UnityEngine;

// background layer that loops forever
// 2 copies of the same image next to each other, when one goes off the left side I move it to the right
// factor 1 = same speed as the pavement, smaller number = further back so it moves slower (parallax)
public class ScrollingLayer : MonoBehaviour
{
    public float factor = 1f;
    public float width = 20f;   // 640 px image / 32 px per unit = 20

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null) return;

        float dx = gm.Speed * factor * Time.deltaTime;
        foreach (Transform part in transform)
        {
            Vector3 p = part.localPosition;
            p.x -= dx;
            if (p.x <= -width) p.x += width * 2f;
            part.localPosition = p;
        }
    }
}
