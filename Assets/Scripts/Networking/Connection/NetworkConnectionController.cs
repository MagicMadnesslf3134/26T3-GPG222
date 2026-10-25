using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using TMPro;

public class NetworkConnectionController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject networkPanel;
    [SerializeField] private GameObject waitingPanel;
    [SerializeField] private TMP_Dropdown playerCountDropdown;

    [Header("Connection Settings")]
    [SerializeField] private string serverAddress = "127.0.0.1";
    [SerializeField] private ushort serverPort = 7777;

    // Starts a host with the selected number of players.
    public void StartHost()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || manager.IsListening)
            return;

        int selectedPlayers = 2;

        if (playerCountDropdown != null)
            selectedPlayers = playerCountDropdown.value + 2;

        UnityTransport transport =
            manager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            Debug.LogError("UnityTransport is missing.");
            return;
        }

        transport.SetConnectionData(
            serverAddress,
            serverPort,
            "0.0.0.0"
        );

        if (manager.StartHost())
        {
            MatchManager match = MatchManager.Instance;

            if (match != null && match.IsSpawned)
                match.ConfigureRequiredPlayers(selectedPlayers);
            else
                Debug.LogError(
                    "MatchManager is missing or not network-spawned."
                );

            ShowWaitingPanel();

            Debug.Log(
                $"Host started successfully. " +
                $"Waiting for {selectedPlayers} players."
            );
        }
    }

    // Connects a client to the host's existing lobby.
    public void StartClient()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || manager.IsListening)
            return;

        UnityTransport transport =
            manager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            Debug.LogError("UnityTransport is missing.");
            return;
        }

        transport.SetConnectionData(
            serverAddress,
            serverPort
        );

        if (manager.StartClient())
        {
            ShowWaitingPanel();
            Debug.Log("Client connection initiated.");
        }
    }

    // Hides the connection menu and displays the waiting screen.
    private void ShowWaitingPanel()
    {
        if (networkPanel != null)
            networkPanel.SetActive(false);

        if (waitingPanel != null)
            waitingPanel.SetActive(true);
    }
}