using System;
using UnityEngine;

[RequireComponent(typeof(PlayerInputController))]
public class PlayerController : MonoBehaviour
{
    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.15f;

    private PlayerInputController inputController;

    public event Action<Vector2, float> MovementRequested;
    public event Action<float> CameraLookRequested;
    public event Action BoostRequested;

    // Retrieves the component responsible for reading player input.
    private void Awake()
    {
        inputController = GetComponent<PlayerInputController>();
    }

    // Processes local input and publishes gameplay requests.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
        {
            inputController.ClearInput();
            return;
        }

        Vector2 movement = inputController.MovementInput;
        Vector2 look = inputController.ConsumeLookInput();

        float yawDelta = look.x * mouseSensitivity;
        float pitchDelta = look.y * mouseSensitivity;

        CameraLookRequested?.Invoke(pitchDelta);

        MovementRequested?.Invoke(
            movement,
            yawDelta
        );

        if (inputController.ConsumeBoostInput())
            BoostRequested?.Invoke();
    }

    // Enables or disables gameplay input for this player.
    public void SetLocalControl(bool isLocal)
    {
        inputController.enabled = isLocal;
        enabled = isLocal;
    }

    // Clears pending input when the player is reset.
    public void ResetInput()
    {
        inputController.ClearInput();
    }

    // Prevents invalid mouse sensitivity settings.
    private void OnValidate()
    {
        mouseSensitivity = Mathf.Max(0f, mouseSensitivity);
    }
}