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
        // StatsManager.Instance.currentHealth = StatsManager.Instance.maxHealth;
        StatsManager.Instance.currentHealth = 60;
        StatsManager.Instance.currentThirst = 60;
        StatsManager.Instance.currentHunger = 60;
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
