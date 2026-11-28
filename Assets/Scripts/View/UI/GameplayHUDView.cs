using UnityEngine;

public class GameplayHUDView : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gameplayHUD;

    // Hides the gameplay HUD when the scene first loads.
    private void Awake()
    {
        if (gameplayHUD != null)
            gameplayHUD.SetActive(false);
    }

    // Displays the gameplay HUD only during an active match.
    private void Update()
    {
        if (gameplayHUD == null)
            return;

        MatchManager match = MatchManager.Instance;

        bool shouldBeVisible =
            match != null && match.IsPlaying;

        if (gameplayHUD.activeSelf != shouldBeVisible)
        {
            gameplayHUD.SetActive(shouldBeVisible);
        }
    }
}