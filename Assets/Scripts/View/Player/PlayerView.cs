using UnityEngine;

public class PlayerView : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private AudioListener audioListener;

    [Header("Visuals")]
    [SerializeField] private GameObject visualRoot;

    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maximumPitch = 80f;

    private float cameraPitch;

    public float MouseSensitivity => mouseSensitivity;

    public void SetLocalPlayer(bool isLocal)
    {
        if (playerCamera != null)
            playerCamera.enabled = isLocal;

        if (audioListener != null)
            audioListener.enabled = isLocal;

        // Hide the local capsule so it doesn't obstruct
        // the first-person camera.
        if (visualRoot != null)
            visualRoot.SetActive(!isLocal);
    }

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