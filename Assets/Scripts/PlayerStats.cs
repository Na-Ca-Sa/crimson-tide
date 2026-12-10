using UnityEngine;

public class PlayerStats : MonoBehaviour
{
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
        StatsManager.Instance.currentHealth -= damage;
        if (StatsManager.Instance.currentHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}
