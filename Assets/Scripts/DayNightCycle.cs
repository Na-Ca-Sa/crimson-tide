using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class DayNightCycle : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static bool isNight;
    public Light2D globalLight;
    public Gradient lightCol;
    public float DayTime = 20f;
    public AnimationCurve globalIntensity;
    const int MinutesPerDay = 24 * 60;
    const int Dawn = 6 * 60;
    const int Dusk = 19 * 60;
    const int WarningMinutes = 2;
    const float SecondsPerWarningMinute = 2f;
    const float WarningDuration = WarningMinutes * SecondsPerWarningMinute;
    double elapsed;
    float t;
    public Light2D playerLight;
    [SerializeField] SpriteMask playerLightMask;
    public Light2D flashLight;

    [SerializeField] RectTransform clockCanvas;
    [SerializeField] TMP_FontAsset clockFont;
    [Header("Ambience")]
    [SerializeField] AudioClip dayTheme;
    [SerializeField] AudioClip nightTheme;
    [SerializeField] AudioClip treeAmbience;
    [SerializeField] AudioClip creepyAmbience;
    [SerializeField, Range(0f, 1f)] float themeVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] float treeVolume = 0.35f;
    [SerializeField, Range(0f, 1f)] float creepyVolume = 0.25f;
    [SerializeField, Range(0f, 1f)] float creepyNightVolume = 0.5f;
    const float CreepyFadeSeconds = 2f;
    float nightBlend = 1f; // The clock starts at 05:58.
    AudioSource themeSource, treeSource, creepySource;
    int lastCue = -1;
    TextMeshProUGUI clock;
    static readonly string[] MorningLabels = {
        "<size=75%>DAY {0}</size>\n05:58",
        "<size=75%>DAY {0}</size>\n05:59",
        "<size=75%>DAY {0}</size>\n06:00"
    };
    static readonly string[] EveningLabels = { "18:58", "18:59", "19:00" };

    AudioSource CreateSource(AudioClip clip, bool loop, float volume)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.clip = clip;
        source.loop = loop;
        source.volume = volume;
        return source;
    }

    void Awake()
    {
        if (dayTheme || nightTheme) themeSource = CreateSource(null, false, themeVolume);
        if (treeAmbience) treeSource = CreateSource(treeAmbience, true, treeVolume);
        if (creepyAmbience) creepySource = CreateSource(creepyAmbience, true, creepyNightVolume);
    }

    void OnEnable()
    {
        if (treeSource) treeSource.Play();
        if (creepySource) creepySource.Play();
    }

    void Start()
    {
        if (!clockCanvas) return;

        clock = new GameObject("Day and night clock", typeof(RectTransform))
            .AddComponent<TextMeshProUGUI>();
        var rect = clock.rectTransform;
        rect.SetParent(clockCanvas, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(320f, 96f);
        clock.raycastTarget = false;
        clock.font = clockFont;
        clock.fontSize = 40f;
        clock.alignment = TextAlignmentOptions.Center;
        clock.outlineColor = Color.black;
        clock.outlineWidth = 0.2f;
        clock.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        elapsed += Time.deltaTime;
        if (clock)
        {
            double cycle = elapsed % DayTime;
            double daylight = DayTime * (Dusk - Dawn) / MinutesPerDay;
            bool morning = cycle < daylight;
            double shownFor = morning ? cycle : cycle - daylight;
            double duration = morning ? daylight : DayTime - daylight;
            int start = morning ? Dawn : Dusk;
            int end = morning ? Dusk : Dawn + MinutesPerDay;
            // Stretch the two visible minutes and compensate while the clock is hidden.
            double minutes = shownFor < WarningDuration
                ? start - WarningMinutes + shownFor / SecondsPerWarningMinute
                : start + (end - start - WarningMinutes) * (shownFor - WarningDuration) / (duration - WarningDuration);
            isNight = minutes < Dawn || minutes >= Dusk;
            // The light curve crosses 0.6 at phase 0.75 (dawn) and 0.25 (dusk).
            double lightPhase = isNight
                ? 0.25 + 0.5 * ((minutes + MinutesPerDay - Dusk) % MinutesPerDay) / (MinutesPerDay - (Dusk - Dawn))
                : 0.75 + 0.5 * (minutes - Dawn) / (Dusk - Dawn);
            t = (float)(lightPhase % 1.0);
            UpdateClock(morning, (float)shownFor);
        }
        else
        {
            t = (float)(elapsed % DayTime / DayTime);
            isNight = globalIntensity.Evaluate(t) < 0.6f;
        }
        if (creepySource)
        {
            nightBlend = Mathf.MoveTowards(nightBlend, isNight ? 1f : 0f, Time.deltaTime / CreepyFadeSeconds);
            creepySource.volume = Mathf.Lerp(creepyVolume, creepyNightVolume, nightBlend);
        }
        globalLight.color = lightCol.Evaluate(t);
        float g=globalIntensity.Evaluate(t);
        // Existing scene curves run from 0.067 at night to 1 at midday.
        float daylight = Mathf.InverseLerp(0.067f, 1f, g);
        globalLight.intensity = Mathf.Lerp(0.04f, 0.5f, daylight);
        isNight = g < 0.6f;
        playerLight.intensity = 2f + g;
        playerLight.shadowIntensity = 1f-g;
        flashLight.intensity = 2f + g;
        flashLight.shadowIntensity = 1f - g;
        if (!isNight)
        {
            playerLightMask.transform.localScale = new Vector3(50f, 50f, 50f);
        }
        else
        {
            playerLightMask.transform.localScale = new Vector3(3.67f, 3.67f, 3.67f);
        }
    }

    void UpdateClock(bool morning, float shownFor)
    {
        const float displayDuration = WarningDuration + 3f;
        if (shownFor >= displayDuration)
        {
            if (clock.gameObject.activeSelf) clock.gameObject.SetActive(false);
            return;
        }

        bool warning = shownFor < WarningDuration;
        int minute = warning ? (int)(shownFor / SecondsPerWarningMinute) : WarningMinutes;
        int day = 1 + (int)(elapsed / DayTime);
        // The final time stays visible for several frames. Play once per transition.
        int cue = day * 2 + (morning ? 0 : 1);
        if (!warning && themeSource && cue != lastCue)
        {
            lastCue = cue;
            themeSource.clip = morning ? dayTheme : nightTheme;
            if (themeSource.clip) themeSource.Play();
        }
        if (!clock.gameObject.activeSelf) clock.gameObject.SetActive(true);
        if (morning) clock.SetText(MorningLabels[minute], day);
        else clock.text = EveningLabels[minute];

        float slide = Mathf.Min(shownFor, displayDuration - shownFor) / 0.6f;
        clock.rectTransform.anchoredPosition = Vector2.up * Mathf.SmoothStep(100f, -12f, slide);
        Color color = warning ? (morning ? Color.white : Color.yellow)
                              : (morning ? Color.green : Color.red);
        if (warning) color.a = 0.65f + 0.35f * Mathf.Cos(shownFor * 2f * Mathf.PI / SecondsPerWarningMinute);
        clock.color = color;
    }

    void OnDisable()
    {
        if (themeSource) themeSource.Stop();
        if (treeSource) treeSource.Stop();
        if (creepySource) creepySource.Stop();
        if (clock) clock.gameObject.SetActive(false);
    }
}
