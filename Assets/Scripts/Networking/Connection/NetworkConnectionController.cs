using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

public class NetworkConnectionController : MonoBehaviour
{
    [SerializeField] private GameObject networkPanel;

    [SerializeField] private string serverAddress = "127.0.0.1";
    [SerializeField] private ushort serverPort = 7777;

    public void StartHost()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || manager.IsListening)
            return;

        UnityTransport transport =
            manager.GetComponent<UnityTransport>();

        transport.SetConnectionData(
            serverAddress,
            serverPort,
            "0.0.0.0"
        );

        if (manager.StartHost())
        {
            HideNetworkPanel();
            Debug.Log("Host started successfully.");
        }
    }

    public void StartClient()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || manager.IsListening)
            return;

        UnityTransport transport =
            manager.GetComponent<UnityTransport>();

        transport.SetConnectionData(
            serverAddress,
            serverPort
        );

        if (manager.StartClient())
        {
            HideNetworkPanel();
            Debug.Log("Client connection initiated.");
        }
    }

    private void HideNetworkPanel()
    {
        if (networkPanel != null)
            networkPanel.SetActive(false);
    }
}