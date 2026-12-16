using UnityEngine;
using UnityEngine.UI;

public class SfxManager : MonoBehaviour
{
    private static SfxManager Instance;

    private static AudioSource audioSource;
    public static float Volume => audioSource != null ? audioSource.volume : 1f;
    private static SfxLibrary sfxLibrary;
    [SerializeField] private Slider sfxslider;
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            audioSource = GetComponent<AudioSource>();
            sfxLibrary = GetComponent<SfxLibrary>();
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public static AudioClip GetClip(string soundName)
    {
        return sfxLibrary != null ? sfxLibrary.GetRandomClip(soundName) : null;
    }

    public static void Play(string soundName)
    {
        if (sfxLibrary == null || audioSource == null)
            return;

        AudioClip audioClip = GetClip(soundName);
        if (audioClip != null)
        {
            audioSource.PlayOneShot(audioClip);
        }

    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // sfxslider.onValueChanged.AddListener(delegate { OnValueChange(); });
    }

    public static void SetVolume(float volume)
    {
        audioSource.volume = volume;
    }

    public void OnValueChange()
    {
        SetVolume(sfxslider.value);
    }


}
