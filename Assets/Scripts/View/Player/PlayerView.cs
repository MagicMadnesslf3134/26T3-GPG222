using UnityEngine;

public class PlayerView : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener audioListener;

    [Header("Player Appearance")]
    [SerializeField] private Renderer[] playerRenderers;

    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maximumPitch = 80f;

    private float cameraPitch;

    public float MouseSensitivity => mouseSensitivity;

    public Transform PlayerCameraTransform =>
    playerCamera != null ? playerCamera.transform : null;

    // Configures camera access and character visibility according to local player ownership.
    public void SetLocalPlayer(bool isLocal)
    {
        if (playerCamera != null)
            playerCamera.enabled = isLocal;

        if (audioListener != null)
            audioListener.enabled = isLocal;

        foreach (Renderer renderer in playerRenderers)
        {
            if (renderer != null)
                renderer.enabled = !isLocal;
        }
    }

    // Rotates the first-person camera vertically within the permitted viewing range.
    public void RotateCamera(float mouseY)
    {
        cameraPitch -= mouseY * mouseSensitivity;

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
}