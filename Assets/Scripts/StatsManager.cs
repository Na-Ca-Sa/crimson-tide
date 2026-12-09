using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Health")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Thirst")]
    public int maxThirst = 100;
    public int currentThirst;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
