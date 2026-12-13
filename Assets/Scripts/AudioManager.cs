using UnityEngine;

// music and sound effects
// if I leave a clip empty it just doesn't play, no errors
public class AudioManager : MonoBehaviour
{
    public static AudioManager I;

    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Clips - music from Incompetech, sfx from Pixabay")]
    public AudioClip music;
    public AudioClip jump;
    public AudioClip pint;
    public AudioClip hit;
    public AudioClip win;

    void Awake() { I = this; }

    public void PlayMusic()
    {
        if (music == null || musicSource == null || musicSource.isPlaying) return;
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void StopMusic() { if (musicSource != null) musicSource.Stop(); }

    public void PlayJump() { Play(jump); }
    public void PlayPint() { Play(pint); }
    public void PlayHit() { Play(hit); }
    public void PlayWin() { Play(win); }

    void Play(AudioClip clip)
    {
        if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
    }
}
