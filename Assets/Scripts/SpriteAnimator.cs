using UnityEngine;

// plays my piskel frames one after the other, like a flipbook
// each clip = a list of frames from player_sheet + how fast to play them
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteAnimator : MonoBehaviour
{
    [System.Serializable]
    public class Clip
    {
        public string name;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
    }

    public Clip[] clips;
    public float playbackSpeed = 1f;   // so the run gets faster when the game gets faster

    SpriteRenderer sr;
    Clip current;
    float timer;
    int index;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (clips != null && clips.Length > 0) Play(clips[0].name);
    }

    // change animation (if it's already playing I don't restart it)
    public void Play(string clipName)
    {
        if (current != null && current.name == clipName) return;
        foreach (var c in clips)
        {
            if (c.name != clipName) continue;
            current = c;
            index = 0;
            timer = 0f;
            if (c.frames != null && c.frames.Length > 0) sr.sprite = c.frames[0];
            return;
        }
    }

    void Update()
    {
        if (current == null || current.frames == null || current.frames.Length < 2) return;

        timer += Time.deltaTime * playbackSpeed;
        float frameTime = 1f / current.fps;
        while (timer >= frameTime)
        {
            timer -= frameTime;
            index++;
            if (index >= current.frames.Length)
                index = current.loop ? 0 : current.frames.Length - 1;
            sr.sprite = current.frames[index];
        }
    }
}
