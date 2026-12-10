    using UnityEngine;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Health")]
    [SerializeField]public int maxHealth = 100;
    public int currentHealth;

    [Header("Thirst")]
    [SerializeField]public int maxThirst = 100;
    public int currentThirst;

    [Header("Hunger")]
    [SerializeField]public int maxHunger = 100;
    public int currentHunger;


    [Header("Stamina")]
    [SerializeField]public int maxStamina = 100;
    public int currentStamina;

    [Header("Movement Stats")]
    [SerializeField]public float moveSpeed = 5f;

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
