using UnityEngine;

[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(NetworkPlayer))]
public class PlayerView : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener audioListener;

    [Header("Player Appearance")]
    [SerializeField] private Renderer[] playerRenderers;

    [Header("Look Settings")]
    [SerializeField] private float maximumPitch = 80f;

    private PlayerController playerController;
    private NetworkPlayer networkPlayer;

    private float cameraPitch;

    public Transform PlayerCameraTransform =>
        playerCamera != null ? playerCamera.transform : null;

    // Retrieves the components responsible for publishing player events.
    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        networkPlayer = GetComponent<NetworkPlayer>();
    }

    // Subscribes to player input and network presentation events.
    private void OnEnable()
    {
        playerController.CameraLookRequested += RotateCamera;

        networkPlayer.LocalPlayerChanged += SetLocalPlayer;
        networkPlayer.CameraResetRequested += ResetCamera;

        SetLocalPlayer(
            networkPlayer.IsSpawned && networkPlayer.IsOwner
        );
    }

    // Removes event subscriptions when the view is disabled.
    private void OnDisable()
    {
        playerController.CameraLookRequested -= RotateCamera;

        networkPlayer.LocalPlayerChanged -= SetLocalPlayer;
        networkPlayer.CameraResetRequested -= ResetCamera;
    }

    // Configures camera access and visibility according to ownership.
    private void SetLocalPlayer(bool isLocal)
    {
        if (playerCamera != null)
            playerCamera.enabled = isLocal;

        if (audioListener != null)
            audioListener.enabled = isLocal;

        if (playerRenderers != null)
        {
            foreach (Renderer renderer in playerRenderers)
            {
                if (renderer != null)
                    renderer.enabled = !isLocal;
            }
        }
    }

    // Rotates the camera vertically within the permitted viewing range.
    private void RotateCamera(float pitchDelta)
    {
        cameraPitch -= pitchDelta;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            -maximumPitch,
            maximumPitch
        );

        if (cameraHolder != null)
        {
            cameraHolder.localRotation =
                Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    // Restores the camera to its default forward-facing angle.
    private void ResetCamera()
    {
        cameraPitch = 0f;

        if (cameraHolder != null)
            cameraHolder.localRotation = Quaternion.identity;
    }

    // Restricts the maximum camera pitch to a valid viewing range.
    private void OnValidate()
    {
        maximumPitch = Mathf.Clamp(maximumPitch, 0f, 90f);
    }
}