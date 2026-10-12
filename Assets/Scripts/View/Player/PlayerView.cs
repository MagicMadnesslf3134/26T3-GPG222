
using UnityEngine;

public class PlayerView : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Transform cameraHolder;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maximumPitch = 80f;

    private float cameraPitch;

    public void RotateCamera(float mouseY)
    {
        cameraPitch -= mouseY * mouseSensitivity;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            -maximumPitch,
            maximumPitch
        );

        cameraHolder.localRotation =
            Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    public float MouseSensitivity => mouseSensitivity;
}
