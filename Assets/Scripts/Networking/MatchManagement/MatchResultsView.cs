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

    // Updates the results display based on the match state.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
            return;

        if (match.CurrentState == MatchState.Finished)
        {
            if (!resultsVisible)
                ShowResults();
        }
        else if (resultsVisible)
        {
            HideResults();
        }
    }

    // Displays the winning team and final scores.
    private void ShowResults()
    {
        MatchManager match = MatchManager.Instance;
        TeamScoreManager scores = TeamScoreManager.Instance;

        if (match == null || scores == null)
            return;

        resultsVisible = true;

        if (resultsPanel != null)
            resultsPanel.SetActive(true);

        if (winnerText != null)
        {
            winnerText.text = match.IsTie
                ? "IT'S A TIE!"
                : $"{match.WinningTeam.ToString().ToUpper()} TEAM WINS!";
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
            restartButton.gameObject.SetActive(
                NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsHost
            );
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Hides the results screen when another match begins.
    private void HideResults()
    {
        resultsVisible = false;

        if (resultsPanel != null)
            resultsPanel.SetActive(false);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Requests a restart from the host's results screen.
    public void OnRestartPressed()
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsHost)
            return;

        MatchManager match = MatchManager.Instance;

        if (match != null)
            match.RestartMatch();
    }
}