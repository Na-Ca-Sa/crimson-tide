using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Animator), typeof(Image))]
public class HPController : MonoBehaviour
{
    [SerializeField] private Image hpBackground;
    [SerializeField] private Image healthFill;
    [SerializeField] private Image healthTrack;
    [SerializeField] private bool shrinkTrack;

    private static readonly int IsFull = Animator.StringToHash("IsFull");
    private Animator animator;
    private float? displayedHealthRatio;
    private StatBarMotion motion;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    private void OnEnable()
    {
        displayedHealthRatio = null;
        Refresh();
    }

    private void OnDisable() => motion?.Reset();

    private void Update()
    {
        Refresh();
        StatsManager stats = StatsManager.Instance;
        if (stats == null || healthFill == null || healthTrack == null) return;

        motion ??= new StatBarMotion(healthFill, healthTrack, shrinkTrack);
        motion.Refresh(stats.currentHealth, stats.maxHealth);
    }

    private void Refresh()
    {
        StatsManager stats = StatsManager.Instance;
        if (stats == null) return;

        float ratio = stats.maxHealth > 0
            ? Mathf.Clamp01((float)stats.currentHealth / stats.maxHealth)
            : 0f;
        if (displayedHealthRatio == ratio) return;

        if (animator.runtimeAnimatorController != null)
            animator.SetBool(IsFull, ratio >= 0.5f);
        if (hpBackground != null)
        {
            hpBackground.color = ratio switch
            {
                >= 0.75f => Color.cyan,
                >= 0.5f => Color.yellow,
                >= 0.25f => new Color(1f, 0.5f, 0f),
                _ => Color.red
            };
        }

        displayedHealthRatio = ratio;
    }
}
