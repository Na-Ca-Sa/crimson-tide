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
    public float currentStamina;
    [Min(0f)] public float sprintCostPerSecond = 20f;
    [Min(0.1f)] public float recoveryPerSecond = 12.5f;
    public bool Exhausted { get; private set; }

    public bool UpdateSprint(bool wantsToRun, float seconds)
    {
        if (currentStamina <= 0f) Exhausted = true;
        bool running = wantsToRun && !Exhausted;
        float rate = running ? -sprintCostPerSecond : recoveryPerSecond;
        currentStamina = Mathf.Clamp(currentStamina + rate * seconds, 0f, maxStamina);
        // Keep walking until the player has recovered enough for another sprint.
        Exhausted = currentStamina <= 0f || (Exhausted && currentStamina < maxStamina * 0.25f);
        return running && !Exhausted;
    }

    [Header("Movement Stats")]
    [SerializeField]public float WalkSpeed = 3f;
    [SerializeField] public float RunSpeed = 6f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            currentStamina = maxStamina;
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
