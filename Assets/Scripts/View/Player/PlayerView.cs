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
    private float desiredCameraYaw;

    private bool isLocalPlayer;
    private bool cameraYawInitialised;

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

    // Maintains local camera orientation as authoritative rotation changes.
    private void LateUpdate()
    {
        if (!isLocalPlayer || !networkPlayer.IsSpawned)
            return;

        MatchManager match = MatchManager.Instance;

        if (!cameraYawInitialised)
        {
            if (match == null || !match.IsPlaying)
                return;

            InitialiseCameraYaw();
        }

        ApplyCameraRotation();
    }

    // Configures camera access and visibility according to ownership.
    private void SetLocalPlayer(bool isLocal)
    {
        isLocalPlayer = isLocal;
        cameraYawInitialised = false;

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

        cameraPitch = 0f;

        if (cameraHolder != null)
            cameraHolder.localRotation = Quaternion.identity;
    }

    // Initialises the desired camera yaw from the current player rotation.
    private void InitialiseCameraYaw()
    {
        desiredCameraYaw = transform.eulerAngles.y;
        cameraYawInitialised = true;
    }

    // Processes horizontal and vertical camera input locally.
    private void RotateCamera(
        float yawDelta,
        float pitchDelta)
    {
        if (!isLocalPlayer)
            return;

        if (!cameraYawInitialised)
            InitialiseCameraYaw();

        desiredCameraYaw = Mathf.Repeat(
            desiredCameraYaw + yawDelta,
            360f
        );

        cameraPitch -= pitchDelta;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            -maximumPitch,
            maximumPitch
        );

        ApplyCameraRotation();
    }

    // Compensates for authoritative body rotation to maintain camera direction.
    private void ApplyCameraRotation()
    {
        if (cameraHolder == null)
            return;

        float parentYaw = transform.eulerAngles.y;

        float localYawOffset = Mathf.DeltaAngle(
            parentYaw,
            desiredCameraYaw
        );

        cameraHolder.localRotation =
            Quaternion.Euler(
                cameraPitch,
                localYawOffset,
                0f
            );
    }

    // Restores camera orientation using the authoritative player yaw.
    private void ResetCamera(float authoritativeYaw)
    {
        cameraPitch = 0f;

        desiredCameraYaw = Mathf.Repeat(
            authoritativeYaw,
            360f
        );

        cameraYawInitialised = true;

        ApplyCameraRotation();
    }

    // Restricts the maximum camera pitch to a valid viewing range.
    private void OnValidate()
    {
        maximumPitch = Mathf.Clamp(maximumPitch, 0f, 90f);
    }
}