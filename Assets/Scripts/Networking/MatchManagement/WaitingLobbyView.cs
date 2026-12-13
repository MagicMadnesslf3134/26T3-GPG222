using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WaitingLobbyView : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button leaveButton;

    private bool isConnecting;

    private string connectingStatus =
        "Connecting to host...";

    // Configures the waiting interface for an ongoing connection attempt.
    public void BeginConnecting(string status)
    {
        isConnecting = true;

        connectingStatus = status;

        if (leaveButton != null)
            leaveButton.interactable = false;

        DisplayConnectingState();
    }

    // Updates the current connection progress message.
    public void SetConnectingStatus(string status)
    {
        connectingStatus = status;

        if (isConnecting)
            DisplayConnectingState();
    }

    // Restores the standard waiting lobby interface.
    public void EndConnecting()
    {
        isConnecting = false;

        if (leaveButton != null)
            leaveButton.interactable = true;
    }

    // Updates the waiting panel using connection and match states.
    private void Update()
    {
        if (isConnecting)
        {
            DisplayConnectingState();
            return;
        }

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
        {
            if (playerCountText != null)
                playerCountText.text = "Connecting...";

            if (statusText != null)
                statusText.text = "Synchronising match...";

            return;
        }

        if (match.CurrentState != MatchState.Waiting)
        {
            gameObject.SetActive(false);
            return;
        }

        if (playerCountText != null)
        {
            playerCountText.text =
                $"{match.ReadyPlayers} / {match.RequiredPlayers}";
        }

        if (statusText != null)
        {
            statusText.text =
                "The match will begin automatically " +
                "when all players have joined.";
        }
    }

    // Displays connection feedback before the match becomes available.
    private void DisplayConnectingState()
    {
        if (playerCountText != null)
            playerCountText.text = "Connecting...";

        if (statusText != null)
            statusText.text = connectingStatus;
    }
}