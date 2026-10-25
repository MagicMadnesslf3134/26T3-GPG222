using UnityEngine;
using TMPro;

public class MatchTimerView : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text timerText;

    // Retrieves the timer label if it has not been assigned.
    private void Awake()
    {
        if (timerText == null)
            timerText = GetComponent<TMP_Text>();
    }

    // Displays the current match time or waiting state.
    private void Update()
    {
        if (timerText == null)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
        {
            timerText.text = "--:--";
            return;
        }

        float remaining = match.CurrentState switch
        {
            MatchState.Waiting => match.MatchDuration,
            MatchState.Playing => match.TimeRemaining,
            _ => 0f
        };

        int totalSeconds = Mathf.CeilToInt(remaining);
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        timerText.text = $"{minutes:00}:{seconds:00}";
    }
}