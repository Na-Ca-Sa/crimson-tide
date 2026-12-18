using UnityEngine;

public class StatsManager : MonoBehaviour
{
    private const int RecoveryStatThreshold = 20;
    private const int HealthPerRecoveryTick = 2;
    private const float RecoveryTickSeconds = 5f;
    private const int StaminaRecoveryThreshold = 10;
    private const float SprintStaminaPerSecond = 10f;
    private const float WalkRecoveryPerSecond = 12.5f;

    public static StatsManager Instance;

    [Header("Health")]
    [SerializeField] public int maxHealth = 100;
    public int currentHealth;

    [Header("Thirst")]
    [SerializeField] public int maxThirst = 100;
    [SerializeField, Min(0.01f)] private float thirstSecondsPerPoint = 3f;
    public int currentThirst;

    [Header("Hunger")]
    [SerializeField] public int maxHunger = 100;
    [SerializeField, Min(0.01f)] private float hungerSecondsPerPoint = 5f;
    public int currentHunger;

    [Header("Stamina")]
    [SerializeField] public int maxStamina = 100;
    public int currentStamina;

    [Header("Movement Stats")]
    [SerializeField] public float WalkSpeed = 3f;
    [SerializeField] public float RunSpeed = 6f;

    private float thirstElapsed;
    private float hungerElapsed;
    private float recoveryElapsed;
    private float pendingStaminaCost;
    private float pendingStaminaRecovery;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;

            // Existing scenes can contain a negative starting stamina value.
            if (currentStamina < 0)
                currentStamina = maxStamina;

            ClampCurrentStats();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LateUpdate()
    {
        Decay(ref currentHunger, ref hungerElapsed, hungerSecondsPerPoint);
        Decay(ref currentThirst, ref thirstElapsed, thirstSecondsPerPoint);

        // Gameplay and item scripts still write these serialized fields directly.
        ClampCurrentStats();
        RecoverHealth();
    }

    public bool UpdateMovementStamina(bool moving, bool sprintHeld)
    {
        if (!moving)
            return false;

        if (sprintHeld)
        {
            if (currentStamina <= 0)
                return false;

            pendingStaminaCost += SprintStaminaPerSecond * Time.deltaTime;
            int cost = Mathf.FloorToInt(pendingStaminaCost);
            pendingStaminaCost -= cost;
            currentStamina = Mathf.Max(0, currentStamina - cost);
            if (currentStamina == 0)
                pendingStaminaCost = 0f;

            return currentStamina > 0;
        }

        if (currentStamina < maxStamina && currentHunger > StaminaRecoveryThreshold
            && currentThirst > StaminaRecoveryThreshold)
        {
            pendingStaminaRecovery += WalkRecoveryPerSecond * Time.deltaTime;
            int recovery = Mathf.FloorToInt(pendingStaminaRecovery);
            pendingStaminaRecovery -= recovery;
            currentStamina = Mathf.Min(maxStamina, currentStamina + recovery);
            if (currentStamina == maxStamina)
                pendingStaminaRecovery = 0f;
        }

        return false;
    }

    private void RecoverHealth()
    {
        if (currentHealth <= 0 || currentHealth >= maxHealth
            || currentHunger <= RecoveryStatThreshold || currentThirst <= RecoveryStatThreshold)
        {
            recoveryElapsed = 0f;
            return;
        }

        recoveryElapsed += Time.deltaTime;
        int ticks = Mathf.FloorToInt(recoveryElapsed / RecoveryTickSeconds);
        recoveryElapsed -= ticks * RecoveryTickSeconds;
        currentHealth = Mathf.Min(maxHealth, currentHealth + ticks * HealthPerRecoveryTick);
    }

    private static void Decay(ref int value, ref float elapsed, float secondsPerPoint)
    {
        if (value <= 0 || secondsPerPoint <= 0f)
        {
            elapsed = 0f;
            return;
        }

        elapsed += Time.deltaTime;
        int points = Mathf.FloorToInt(elapsed / secondsPerPoint);
        elapsed -= points * secondsPerPoint;
        value = Mathf.Max(0, value - points);
    }

    private void ClampCurrentStats()
    {
        currentHealth = Mathf.Clamp(currentHealth, 0, Mathf.Max(0, maxHealth));
        currentThirst = Mathf.Clamp(currentThirst, 0, Mathf.Max(0, maxThirst));
        currentHunger = Mathf.Clamp(currentHunger, 0, Mathf.Max(0, maxHunger));
        currentStamina = Mathf.Clamp(currentStamina, 0, Mathf.Max(0, maxStamina));
    }
}
