using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Animator), typeof(Image))]
public class HPController : MonoBehaviour
{
    [SerializeField] private Image hpBackground;
    [SerializeField] private Image healthFill;
    [SerializeField] private Image healthTrack;

    private static readonly int IsFull = Animator.StringToHash("IsFull");
    private Animator animator;
    private int? displayedHealth;
    private StatBarMotion motion;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        displayedHealth = null;
        Refresh();
    }

    private void OnDisable() => motion?.Reset();

    private void Update()
    {
        Refresh();
        StatsManager stats = StatsManager.Instance;
        if (stats == null || healthFill == null || healthTrack == null) return;

        motion ??= new StatBarMotion(healthFill, healthTrack, false);
        motion.Refresh(stats.currentHealth, stats.maxHealth);
    }

    private void Refresh()
    {
        if (StatsManager.Instance == null) return;

        int health = StatsManager.Instance.currentHealth;
        if (displayedHealth == health) return;

        bool full = health >= 50;
        animator.SetBool(IsFull, full);
        if (full)
        {
            hpBackground.color = health switch
            {
                >= 75 => new Color(0, 1f, 1f),
                _ => Color.yellow
            };
        }
        else
        {
            hpBackground.color = health switch
            {
                >= 25 => new Color(1f, 0.5f, 0f),
                _ => Color.red
            };
        }
        
        displayedHealth = health;
    }
}
