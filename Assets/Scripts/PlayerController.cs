using UnityEngine;

// my player doesn't actually move forward, the street moves past him
// the only thing he can do is jump
// X is frozen on the rigidbody so he stays on the left side of the screen
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Jump")]
    public float jumpVelocity = 8.8f;   // about 1.2 units high, enough for the bin but not much more
    public float gravityScale = 3.2f;   // heavier gravity = shorter jump (~0.56s), you have to time it better
    public float jumpBuffer = 0.1f;     // if you press a bit before landing it still jumps, felt better in testing

    Rigidbody2D rb;
    SpriteAnimator anim;
    bool grounded;
    float lastPressTime = -10f;
    float inputDelay;                   // so clicking PLAY doesn't also make him jump

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = gravityScale;
        anim = GetComponent<SpriteAnimator>();
    }

    public void SetIdle()
    {
        anim.playbackSpeed = 1f;
        anim.Play("Idle");
    }

    public void StartRunning()
    {
        inputDelay = 0.25f;
        anim.Play("Run");
    }

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || gm.State != GameState.Playing) return;

        inputDelay -= Time.deltaTime;
        if (inputDelay <= 0f && InputHelper.JumpPressed()) lastPressTime = Time.time;

        // jump only if he's on the ground (no double jump in my rules)
        if (grounded && Time.time - lastPressTime <= jumpBuffer)
        {
            lastPressTime = -10f;
            grounded = false;
            rb.linearVelocity = new Vector2(0f, jumpVelocity);
            if (AudioManager.I != null) AudioManager.I.PlayJump();
        }

        // pick the animation: run on the ground, jump going up, fall coming down
        // legs move faster when the street moves faster
        anim.playbackSpeed = gm.Speed / 5f;
        if (grounded) anim.Play("Run");
        else anim.Play(rb.linearVelocity.y > 0f ? "Jump" : "Fall");
    }

    public void Crash()
    {
        anim.playbackSpeed = 1f;
        anim.Play("Hit");
        rb.linearVelocity = Vector2.zero;
    }

    public void Celebrate()
    {
        anim.playbackSpeed = 1f;
        anim.Play("Win");
    }

    // check if something is under his feet (the Ground box)
    void OnCollisionStay2D(Collision2D col)
    {
        foreach (var c in col.contacts)
            if (c.normal.y > 0.5f) { grounded = true; return; }
    }

    void OnCollisionExit2D(Collision2D col) { grounded = false; }
}
