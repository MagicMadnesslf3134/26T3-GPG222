using UnityEngine;
using TMPro;

public class WaitingLobbyView : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private TMP_Text statusText;

    // Updates the waiting panel using the current match state.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
        {
            if (playerCountText != null)
                playerCountText.text = "Connecting...";

            if (statusText != null)
                statusText.text = "Connecting to host...";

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
}