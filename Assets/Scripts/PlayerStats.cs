using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    private Knockback knockback;
    private void Awake()
    {
        if (!TryGetComponent(out knockback))
            knockback = gameObject.AddComponent<Knockback>();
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
            Destroy(gameObject, 2f);

            if (TryGetComponent(out Player movement))
                movement.enabled = false;

            if (TryGetComponent(out Animator anim))
                anim.SetTrigger("IsDead");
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
