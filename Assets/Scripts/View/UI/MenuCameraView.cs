using UnityEngine;
using Unity.Netcode;

public class MenuCameraView : MonoBehaviour
{
    [SerializeField] private Camera menuCamera;

    private void Update()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (NetworkManager.Singleton.IsConnectedClient)
        {
            menuCamera.enabled = false;
        }
        else
        {
            menuCamera.enabled = true;
        }
    }
}