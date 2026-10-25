using UnityEngine;
using TMPro;

public class TeamScoreboardView : MonoBehaviour
{
    [Header("Team Score Labels")]
    [SerializeField] private TMP_Text blueScoreText;
    [SerializeField] private TMP_Text greenScoreText;
    [SerializeField] private TMP_Text redScoreText;
    [SerializeField] private TMP_Text yellowScoreText;

    // Refreshes all team scores using the current networked values.
    private void Update()
    {
        TeamScoreManager scores = TeamScoreManager.Instance;

        if (scores == null || !scores.IsSpawned)
            return;

        if (blueScoreText != null)
            blueScoreText.text = $"Blue: {scores.BlueScore}";

        if (greenScoreText != null)
            greenScoreText.text = $"Green: {scores.GreenScore}";

        if (redScoreText != null)
            redScoreText.text = $"Red: {scores.RedScore}";

        if (yellowScoreText != null)
            yellowScoreText.text = $"Yellow: {scores.YellowScore}";
    }
}