using UnityEngine;

[System.Serializable]
public class EnemyAudio
{
    [SerializeField] AudioClip[] idle;
    [SerializeField, Range(0f, 1f)] float idleVolume = 1f;
    [SerializeField] AudioClip[] alert;

    AudioSource source;
    AudioSource footsteps;
    float stepTimer;
    bool alerted;
    float nextIdle = -1f;

    public void Initialize(GameObject owner)
    {
        if (idle == null || idle.Length == 0) return;
        source = CreateSource(owner);
        footsteps = CreateSource(owner);
    }

    static AudioSource CreateSource(GameObject owner)
    {
        var audio = owner.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1f;
        audio.dopplerLevel = 0f;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = 11f;
        audio.maxDistance = 24f;
        return audio;
    }

    public void UpdateState(bool seesPlayer, bool chasing, bool loopAlert)
    {
        if (!source) return;
        if (alerted != seesPlayer)
        {
            Stop();
            alerted = seesPlayer;
            if (alerted && alert != null && alert.Length > 0)
                PlayRandom(alert, loopAlert);
        }

        if (!chasing)
            stepTimer = 0f;
        else
        {
            stepTimer += Time.deltaTime;
            if (stepTimer >= 0.3f)
            {
                stepTimer -= 0.3f;
                var step = SfxManager.GetClip("Footstep");
                if (step) footsteps.PlayOneShot(step, 0.45f);
            }
        }

        if (alerted || source.isPlaying) return;
        // Start the delay only after playback has actually finished.
        if (nextIdle < 0f)
            nextIdle = Time.time + Random.Range(3f, 6f);
        else if (Time.time >= nextIdle)
        {
            PlayRandom(idle, false);
            nextIdle = -1f;
        }
    }

    void PlayRandom(AudioClip[] clips, bool loop)
    {
        source.clip = clips[Random.Range(0, clips.Length)];
        source.volume = alerted ? 1f : idleVolume;
        source.loop = loop;
        if (source.clip) source.Play();
    }

    public void PlayWarning(AudioClip clip)
    {
        if (!source || !clip) return;
        source.volume = 1f;
        source.loop = false;
        source.clip = clip;
        source.Play();
    }

    public void Stop()
    {
        if (source) source.Stop();
        if (footsteps) footsteps.Stop();
        stepTimer = 0f;
        alerted = false;
        nextIdle = -1f;
    }

    public static void PlayDeathSound(AudioClip clip, Vector3 position, float delay = 0f)
    {
        if (!clip) return;
        // Let the clip finish even if the enemy is destroyed.
        var emitter = new GameObject(clip.name);
        emitter.transform.position = position;
        var audio = CreateSource(emitter);
        audio.clip = clip;
        audio.PlayDelayed(delay);
        Object.Destroy(emitter, delay + clip.length + 0.1f);
    }
}
