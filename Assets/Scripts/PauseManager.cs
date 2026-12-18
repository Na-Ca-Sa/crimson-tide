using UnityEngine.UI;


using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pauseContainer;
    [SerializeField] private GameObject inventoryContainer;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private bool isPaused = false;
    private float previousTimeScale = 1f;

    // Store mouse position before pausing
    private Vector2 savedMousePosition;
    private bool hasSavedMousePosition = false;

    [SerializeField] RectTransform card;
    [SerializeField] CanvasGroup overlay;
    [SerializeField] Button resumeButton;
    void FitPanel()
    {
        var size = ((RectTransform)pauseContainer.transform).rect.size;
        float scale = Mathf.Min(size.x/510f,size.y/570f);
        card.localScale = Vector3.one * scale * Mathf.Lerp(.96f,1f,overlay.alpha);
    }

    private void Awake()
    {
        if (pauseContainer == null)
        {
            Debug.LogError("Pause Menu Container is not assigned!", this);
            enabled = false;
            return;
        }

        Time.timeScale = 1f;
        isPaused = false;
        pauseContainer.SetActive(false);
    }

    private void Update()
    {
        if (isPaused && overlay)
        {
            overlay.alpha = Mathf.MoveTowards(overlay.alpha,1f,Time.unscaledDeltaTime*7);
            FitPanel();
        }
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (inventoryContainer.activeInHierarchy)
            {
                Inventory.Instance.ToggleInventory();
            }
            else
            {

                TogglePause();
            }
        }
    }

    public void TogglePause()
    {
        if (isPaused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        if (isPaused) return;

        // Save current mouse position
        if (Mouse.current != null)
        {
            savedMousePosition = Mouse.current.position.ReadValue();
            hasSavedMousePosition = true;
        }

        previousTimeScale = Time.timeScale > 0f
            ? Time.timeScale
            : 1f;

        isPaused = true;
        Time.timeScale = 0f;

        inventoryContainer.SetActive(false);
        transform.SetAsLastSibling();
        pauseContainer.SetActive(true);
        if (overlay)
        {
            overlay.alpha = 0;
            FitPanel();
            resumeButton.Select();
        }
    }

    public void Resume()
    {
        if (!isPaused) return;

        isPaused = false;

        Time.timeScale = previousTimeScale > 0f
            ? previousTimeScale
            : 1f;

        pauseContainer.SetActive(false);

        // Restore mouse position
        if (hasSavedMousePosition && Mouse.current != null)
        {
            Mouse.current.WarpCursorPosition(savedMousePosition);
            hasSavedMousePosition = false;
        }
    }

    public void MainMenu()
    {
        isPaused = false;
        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuScene);
    }

    private void OnDisable()
    {
        if (isPaused)
        {
            isPaused = false;

            Time.timeScale = previousTimeScale > 0f
                ? previousTimeScale
                : 1f;
        }
    }
}
