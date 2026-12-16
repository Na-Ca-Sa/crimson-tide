using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

[ExecuteAlways]
public class MainMenuManager : MonoBehaviour
{
    [SerializeField] RectTransform panel;
    [SerializeField] RawImage sea;
    [SerializeField] GameObject[] pages;
    [SerializeField] Text volume, display;
    const string VolumeKey = "CrimsonTide.MasterVolume";
    RectTransform root;
    CanvasGroup fade;
    Texture2D coast;
    Button first;
    Vector2 origin;
    int page;
    bool loading, wide;
    float nextFrame;

    static Color Ink(string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out var color);
        return color;
    }

    void OnEnable()
    {
        if (sea) root = sea.transform.parent as RectTransform;
#if UNITY_EDITOR
        if (!Application.IsPlaying(gameObject)) Canvas.willRenderCanvases += Preview;
#endif
    }

#if UNITY_EDITOR
    void Preview()
    {
        if (!root || !sea || Application.IsPlaying(gameObject) || root.rect.height <= 0) return;
        wide = root.rect.width > root.rect.height * 1.2f;
        int width = Mathf.Clamp(Mathf.RoundToInt(Height*root.rect.width/root.rect.height),60,800);
        if (!coast || coast.width != width || sea.texture != coast) DrawCoast();
    }
#endif

    void Start()
    {
        if (!Application.IsPlaying(gameObject)) return;
        Time.timeScale = 1;
        AudioListener.pause = false;
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey,1);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (TryGetComponent<Camera>(out var menuCamera))
        {
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = Ink("111329");
        }
        origin = panel.anchoredPosition;
        if (!root.TryGetComponent(out fade)) fade = root.gameObject.AddComponent<CanvasGroup>();
        fade.alpha = 0;
        Home();
    }

    void Show(int index)
    {
        page = index;
        for (int i=0; i<pages.Length; ++i) pages[i].SetActive(i==index);
        first = pages[index].GetComponentInChildren<Button>();
        if (first) first.Select();
        if (index==1) UpdateLabels();
    }

    public void Home() => Show(0);
    public void Settings() => Show(1);
    public void Credits() => Show(2);
    public void ConfirmQuit() => Show(3);
    public void Fullscreen() => Screen.fullScreen = !Screen.fullScreen;

    public void Volume()
    {
        int level = (Mathf.RoundToInt(AudioListener.volume*10)+1)%11;
        AudioListener.volume = level/10f;
        PlayerPrefs.SetFloat(VolumeKey,AudioListener.volume);
        PlayerPrefs.Save();
        UpdateLabels();
    }

    void UpdateLabels()
    {
        volume.text = "VOLUME   " + Mathf.RoundToInt(AudioListener.volume*100) + "%";
        display.text = Screen.fullScreen ? "FULLSCREEN   ON" : "FULLSCREEN   OFF";
    }

    void Update()
    {
        if (!Application.IsPlaying(gameObject) || !panel || !fade || loading) return;
        fade.alpha = Mathf.MoveTowards(fade.alpha,1,Time.unscaledDeltaTime*3);
        wide = root.rect.width > root.rect.height*1.2f;
        if (!wide) panel.anchorMin = panel.anchorMax = new Vector2(.5f,.5f);
        else panel.anchorMin = panel.anchorMax = new Vector2(.275f,.5f);
        panel.anchoredPosition = origin + Vector2.up * ((fade.alpha-1)*22);
        if (Time.unscaledTime >= nextFrame)
        {
            DrawCoast();
            nextFrame = Time.unscaledTime + .1f;
        }
        if (page == 1) UpdateLabels();
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame) Show(page == 0 ? 3 : 0);
        else if (EventSystem.current && !EventSystem.current.currentSelectedGameObject &&
            (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)) first.Select();
    }

    public void Play()
    {
        if (loading) return;
        loading = true;
        fade.alpha = 1f;
        fade.interactable = false;
        var label = first ? first.GetComponentInChildren<Text>() : null;
        if (label) label.text = "LOADING...";
        // Keep the complete menu visible until Unity swaps in the gameplay scene.
        SceneManager.LoadSceneAsync("SampleScene36 1");
    }
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Low-resolution shoreline. Rebuild the sky only when the aspect ratio changes.
    const int Height = 200, Horizon = 72;
    Color32[] pixels, still;
    int sun;
    static int Hash(int n)
    {
        unchecked { n = (n ^ 61) ^ (n >> 16); n *= 9; n ^= n >> 4; n *= 0x27d4eb2d; return (n ^ (n >> 15)) & 65535; }
    }

    void Sky(int w)
    {
        ReleaseCoast();
        coast = new Texture2D(w,Height,TextureFormat.RGBA32,false) { hideFlags=HideFlags.HideAndDontSave, filterMode=FilterMode.Point };
        sea.texture = coast;
        pixels = new Color32[w*Height];
        still = new Color32[pixels.Length];
        sun = (int)(w*(wide ? .72f : .81f));
        var night = Ink("111329");
        var rose = Ink("BB425F");
        var amber = Ink("FF9461");
        var light = Ink("FFE3A0");
        var land = Ink("16162B");
        var far = Ink("562441");
        var water = Ink("912F50");
        for (int x=0;x<w;x++)
        {
            int dx = x-sun;
            float shade = wide ? Mathf.SmoothStep(.85f,0,Mathf.InverseLerp(.18f,.65f,(float)x/w)) : .38f;
            int hills = 81 + (int)(5*Mathf.Sin(x*.055f)+4*Mathf.Sin(x*.13f)) + Hash(x/3)%3;
            int cliff = 92-(w-x)/3 + Hash(x/4)%4;
            int tower = x-(w-32);
            for (int y=0;y<Height;y++)
            {
                int dy = y-110;
                Color c;
                if (y<Horizon) c = Color.Lerp(night,water,Mathf.Pow(y/72f,3));
                else
                {
                    c = y<110 ? Color.Lerp(amber,rose,(y-72)/38f) : Color.Lerp(rose,night,(y-110)/79f);
                    if (y>145 && Hash(y*w+x)%319==0) c = light;
                    if (dx*dx+dy*dy<27*27) c = light;
                    if (y<128 && Hash(y*97+x/36)%13==0) c = Color.Lerp(c,rose,.58f);
                    if (y<hills) c = far;
                    if (y<cliff || (y<108 && Mathf.Abs(tower)<=3+(108-y)/9)) c = land;
                    if (y>=108 && y<=112 && Mathf.Abs(tower)<4) c = light;
                    if ((y==107 && Mathf.Abs(tower)<6) || (y>=113 && y<119 && Mathf.Abs(tower)<119-y)) c=land;
                }
                still[y*w+x] = Color.Lerp(c,night,shade);
            }
        }
    }

    void DrawCoast()
    {
        int w = Mathf.Clamp(Mathf.RoundToInt(Height*root.rect.width/root.rect.height),60,800);
        if (!coast || coast.width!=w) Sky(w);
        System.Array.Copy(still,pixels,pixels.Length);
        int frame = (int)(Time.unscaledTime*10);
        var glint = Ink("FFAD72");
        var ripple = Ink("D05764");
        for (int y=1;y<Horizon;y+=2)
        {
            int seed = Hash(y);
            int center = sun + (int)(Mathf.Sin(y+frame*.19f)*(75-y)*.16f);
            for (int i=0;i<w/9;i++)
            {
                int x = (Hash(seed+i)+frame/(1+i%4))%w;
                float a = Mathf.Abs(x-center)<8+y/5 ? .9f : .17f;
                for (int j=x;j<Mathf.Min(w,x+2+Hash(i+y)%9);j++)
                    pixels[y*w+j] = Color.Lerp(still[y*w+j],a>.5f ? glint : ripple,a*(.26f+y/100f));
            }
        }
        coast.SetPixels32(pixels);
        coast.Apply(false);
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        Canvas.willRenderCanvases -= Preview;
#endif
        ReleaseCoast();
    }

    void ReleaseCoast()
    {
        if (!coast) return;
        if (sea && sea.texture == coast) sea.texture = null;
        if (Application.IsPlaying(gameObject)) Destroy(coast);
        else DestroyImmediate(coast);
        coast = null;
    }

}
