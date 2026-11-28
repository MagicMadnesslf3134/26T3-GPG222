using UnityEngine;
using Unity.Netcode;
using TMPro;
using UnityEngine.UI;

public class MatchResultsView : MonoBehaviour
{
    [Header("Results UI")]
    [SerializeField] private GameObject resultsPanel;
    [SerializeField] private TMP_Text winnerText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private Button restartButton;

    private bool resultsVisible;

    // Hides the results panel when the scene first loads.
    private void Start()
    {
        if (resultsPanel != null)
            resultsPanel.SetActive(false);
    }

    // Updates the results display using the current match state.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
        {
            if (resultsVisible)
                HideResults();

            return;
        }

        if (match.CurrentState == MatchState.Finished)
        {
            if (!resultsVisible)
                ShowResults();

            RefreshResults();
        }
        else if (resultsVisible)
        {
            HideResults();
        }
    }

    // Displays the results panel and unlocks the cursor.
    private void ShowResults()
    {
        resultsVisible = true;

        if (resultsPanel != null)
            resultsPanel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Refreshes the winner, final scores and restart availability.
    private void RefreshResults()
    {
        MatchManager match = MatchManager.Instance;
        TeamScoreManager scores = TeamScoreManager.Instance;

        if (match == null || scores == null)
            return;

        if (winnerText != null)
        {
            if (match.WinningTeam == PlayerTeam.None &&
                !match.IsTie)
            {
                winnerText.text = "MATCH ENDED";
            }
            else if (match.IsTie)
            {
                winnerText.text = "IT'S A TIE!";
            }
            else
            {
                winnerText.text =
                    $"{match.WinningTeam.ToString().ToUpper()} TEAM WINS!";
            }
        }

        if (scoreText != null)
        {
            string result =
                $"BLUE: {scores.BlueScore}\n" +
                $"GREEN: {scores.GreenScore}";

            if (match.RequiredPlayers >= 3)
                result += $"\nRED: {scores.RedScore}";

            if (match.RequiredPlayers >= 4)
                result += $"\nYELLOW: {scores.YellowScore}";

            scoreText.text = result;
        }

        if (restartButton != null)
        {
            bool isHost =
                NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsHost;

            restartButton.gameObject.SetActive(isHost);
            restartButton.interactable = match.CanRestart;
        }
    }

    // Hides the results panel when the match state changes.
    private void HideResults()
    {
        resultsVisible = false;

        if (resultsPanel != null)
            resultsPanel.SetActive(false);

        MatchManager match = MatchManager.Instance;

        bool lockCursor =
            match != null && match.IsPlaying;

        Cursor.lockState = lockCursor
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        Cursor.visible = !lockCursor;
    }

    // Requests a restart from the host's results screen.
    public void OnRestartPressed()
    {
        MatchManager match = MatchManager.Instance;

        if (match != null)
            match.RestartMatch();
    }
}