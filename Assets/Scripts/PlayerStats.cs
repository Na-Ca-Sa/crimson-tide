using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    private Knockback knockback;
    [SerializeField] private AudioClip heartbeat;
    [SerializeField] private AudioClip panting;
    private AudioSource heartbeatLoop;
    private AudioSource pantingLoop;
    private LowHealthOverlay border;
    private void Awake()
    {
        if (!TryGetComponent(out knockback))
            knockback = gameObject.AddComponent<Knockback>();

        heartbeatLoop = CreateLoop(heartbeat);
        pantingLoop = CreateLoop(panting);
    }

    private AudioSource CreateLoop(AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.clip = clip;
        return source;
    }

    private static void SetLoop(AudioSource source, bool active)
    {
        if (!active || source.clip == null)
        {
            if (source.isPlaying) source.Stop();
            return;
        }

        source.volume = SfxManager.Volume;
        if (!source.isPlaying) source.Play();
    }

    private void LateUpdate()
    {
        StatsManager stats = StatsManager.Instance;
        bool alive = stats != null && stats.currentHealth > 0;
        bool lowHealth = alive && stats.currentHealth < stats.maxHealth * 0.25f;
        bool playing = Time.timeScale > 0f;
        SetLoop(heartbeatLoop, playing && lowHealth);
        SetLoop(pantingLoop, playing && alive && stats.Exhausted);

        if (lowHealth && border == null) border = LowHealthOverlay.Create();
        if (border != null) border.enabled = lowHealth;
    }

    private void OnDisable()
    {
        if (heartbeatLoop != null) heartbeatLoop.Stop();
        if (pantingLoop != null) pantingLoop.Stop();
        if (border != null) border.enabled = false;
    }

    private void OnDestroy()
    {
        if (border != null) Destroy(border.gameObject);
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StatsManager stats = StatsManager.Instance;
        stats.currentHealth = stats.maxHealth;
        stats.currentThirst = Mathf.Clamp(70, 0, Mathf.Max(0, stats.maxThirst));
        stats.currentHunger = Mathf.Clamp(70, 0, Mathf.Max(0, stats.maxHunger));
    }

    public void TakeDamage(int damage)
    {
        int previousHealth = StatsManager.Instance.currentHealth;
        StatsManager.Instance.currentHealth = Mathf.Max(0, previousHealth - damage);
        if (StatsManager.Instance.currentHealth < previousHealth)
            SfxManager.Play("PlayerHit");
        if (StatsManager.Instance.currentHealth <= 0)
        {
            Destroy(gameObject, 1.8f);

            if (TryGetComponent(out Player movement))
                movement.enabled = false;

            if (TryGetComponent(out Animator anim))
                anim.SetTrigger("IsDead");
          
            if (TryGetComponent(out RotateTowardMouse rotate))
                rotate.enabled = false;

        }
    }

    public void TakeHit(int damage, Vector2 attackOrigin)
    {
        if (damage <= 0 || StatsManager.Instance == null || StatsManager.Instance.currentHealth <= 0)
            return;

        Vector2 direction = (Vector2)transform.position - attackOrigin;
        if (direction.sqrMagnitude == 0f)
            direction = transform.up;

        TakeDamage(damage);
        if (StatsManager.Instance.currentHealth > 0)
            knockback.Push(direction);

        Camera camera = Camera.main;
        if (camera != null && camera.TryGetComponent(out CameraFollow follow))
            follow.ShakeOnHit();
    }
    
}
