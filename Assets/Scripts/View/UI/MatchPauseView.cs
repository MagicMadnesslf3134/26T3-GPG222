using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using UnityEngine.UI;
using TMPro;

public class MatchPauseView : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private TMP_Text pauseStatusText;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;

    private bool pauseVisible;

    // Hides the pause interface when the scene first loads.
    private void Awake()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    // Processes pause input and synchronises the pause interface.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
        {
            if (pauseVisible)
                HidePausePanel();

            return;
        }

        ProcessPauseInput(match);

        if (match.IsPaused)
        {
            if (!pauseVisible)
                ShowPausePanel();

            RefreshPausePanel(match);
        }
        else if (pauseVisible)
        {
            HidePausePanel();
        }
    }

    // Allows the host to toggle the pause state using Escape.
    private void ProcessPauseInput(MatchManager match)
    {
        NetworkManager networkManager =
            NetworkManager.Singleton;

        if (networkManager == null ||
            !networkManager.IsHost ||
            Keyboard.current == null ||
            !Application.isFocused)
            return;

        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (match.IsPlaying)
        {
            match.PauseMatch();
        }
        else if (match.IsPaused)
        {
            match.ResumeMatch();
        }
    }

    // Displays the pause interface and unlocks the cursor.
    private void ShowPausePanel()
    {
        pauseVisible = true;

        if (pausePanel != null)
            pausePanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Updates pause information and host-only button availability.
    private void RefreshPausePanel(MatchManager match)
    {
        NetworkManager networkManager =
            NetworkManager.Singleton;

        bool isHost =
            networkManager != null &&
            networkManager.IsHost;

        if (resumeButton != null)
            resumeButton.interactable = isHost;

        if (restartButton != null)
        {
            restartButton.interactable =
                isHost && match.CanRestart;
        }

        if (pauseStatusText != null)
        {
            int remainingSeconds =
                Mathf.CeilToInt(match.TimeRemaining);

            int minutes = remainingSeconds / 60;
            int seconds = remainingSeconds % 60;

            string status = isHost
                ? "You have paused the match."
                : "Waiting for the host to resume.";

            pauseStatusText.text =
                $"Time Remaining: {minutes:00}:{seconds:00}" +
                $"\n{status}";
        }
    }

    // Hides the pause interface and restores the appropriate cursor state.
    private void HidePausePanel()
    {
        pauseVisible = false;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        MatchManager match = MatchManager.Instance;

        bool lockCursor =
            match != null && match.IsPlaying;

        Cursor.lockState = lockCursor
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !lockCursor;
    }

    // Requests that the host resume the current match.
    public void OnResumePressed()
    {
        MatchManager match = MatchManager.Instance;

        if (match != null && match.IsPaused)
            match.ResumeMatch();
    }

    // Requests that the host restart the paused match.
    public void OnRestartPressed()
    {
        MatchManager match = MatchManager.Instance;

        if (match != null && match.IsPaused)
            match.RestartMatch();
    }
}