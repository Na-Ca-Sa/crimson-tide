using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        StatsManager.Instance.currentHealth = StatsManager.Instance.maxHealth;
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
