
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject container;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    private bool isPaused = false;
    private float previousTimeScale = 1f;

    // Store mouse position before pausing
    private Vector2 savedMousePosition;
    private bool hasSavedMousePosition = false;

    private void Awake()
    {
        if (container == null)
        {
            Debug.LogError("Pause Menu Container is not assigned!", this);
            enabled = false;
            return;
        }

        Time.timeScale = 1f;
        isPaused = false;
        container.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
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

        container.SetActive(true);
    }

    public void Resume()
    {
        if (!isPaused) return;

        isPaused = false;

        Time.timeScale = previousTimeScale > 0f
            ? previousTimeScale
            : 1f;

        container.SetActive(false);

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
