using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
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

    private NetworkManager networkManager;
    private bool sessionStarted;
    private bool isReturningToMenu;

    // Registers network shutdown and disconnection listeners.
    private void Start()
    {
        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
        {
            Debug.LogError("NetworkManager is missing.");
            return;
        }

        networkManager.OnClientDisconnectCallback
            += HandleClientDisconnected;

        networkManager.OnClientStopped
            += HandleClientStopped;

        networkManager.OnServerStopped
            += HandleServerStopped;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Starts a host using the selected player count.
    public void StartHost()
    {
        if (networkManager == null ||
            networkManager.IsListening ||
            isReturningToMenu)
            return;

        int selectedPlayers = 2;

        if (playerCountDropdown != null)
            selectedPlayers = playerCountDropdown.value + 2;

        UnityTransport transport =
            networkManager.GetComponent<UnityTransport>();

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

        sessionStarted = true;

        if (!networkManager.StartHost())
        {
            sessionStarted = false;
            Debug.LogError("Failed to start host.");
            return;
        }

        MatchManager match = MatchManager.Instance;

        if (match != null && match.IsSpawned)
        {
            match.ConfigureRequiredPlayers(selectedPlayers);
        }
        else
        {
            Debug.LogError("MatchManager is not available.");
        }

        ShowWaitingPanel();

        Debug.Log(
            $"HOST STARTED | Required players: {selectedPlayers}"
        );
    }

    // Connects a client to the configured host address.
    public void StartClient()
    {
        if (networkManager == null ||
            networkManager.IsListening ||
            isReturningToMenu)
            return;

        UnityTransport transport =
            networkManager.GetComponent<UnityTransport>();

        if (transport == null)
        {
            Debug.LogError("UnityTransport is missing.");
            return;
        }

        transport.SetConnectionData(
            serverAddress,
            serverPort
        );

        sessionStarted = true;

        if (!networkManager.StartClient())
        {
            sessionStarted = false;
            Debug.LogError("Failed to start client.");
            return;
        }

        ShowWaitingPanel();

        Debug.Log("CLIENT CONNECTION STARTED");
    }

    // Displays the waiting interface during connection.
    private void ShowWaitingPanel()
    {
        if (networkPanel != null)
            networkPanel.SetActive(false);

        if (waitingPanel != null)
            waitingPanel.SetActive(true);
    }

    // Detects when the local player loses their connection.
    private void HandleClientDisconnected(ulong clientId)
    {
        if (networkManager == null ||
            !sessionStarted ||
            isReturningToMenu)
            return;

        if (networkManager.IsHost &&
            clientId != networkManager.LocalClientId)
            return;

        if (clientId == networkManager.LocalClientId ||
            clientId == NetworkManager.ServerClientId)
        {
            Debug.LogWarning("LOCAL PLAYER DISCONNECTED");

            LeaveSession();
        }
    }

    // Recovers the menu when the local client stops.
    private void HandleClientStopped(bool wasHost)
    {
        if (sessionStarted && !isReturningToMenu)
            LeaveSession();
    }

    // Recovers the menu when the local server stops.
    private void HandleServerStopped(bool wasHost)
    {
        if (sessionStarted && !isReturningToMenu)
            LeaveSession();
    }

    // Begins leaving the current multiplayer session.
    public void LeaveSession()
    {
        if (isReturningToMenu)
            return;

        isReturningToMenu = true;

        StartCoroutine(ReturnToMenu());
    }

    // Waits for network shutdown before reloading the scene.
    private IEnumerator ReturnToMenu()
    {
        yield return null;

        if (networkManager != null)
        {
            if (networkManager.IsListening &&
                !networkManager.ShutdownInProgress)
            {
                networkManager.Shutdown();
            }

            while (networkManager != null &&
                   (networkManager.IsListening ||
                    networkManager.ShutdownInProgress))
            {
                yield return null;
            }
        }

        sessionStarted = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int sceneIndex =
            SceneManager.GetActiveScene().buildIndex;

        if (networkManager != null)
        {
            UnsubscribeNetworkCallbacks();

            Destroy(networkManager.gameObject);

            yield return null;
        }

        Debug.Log("RETURNING TO CONNECTION MENU");

        SceneManager.LoadScene(
            sceneIndex,
            LoadSceneMode.Single
        );
    }

    // Removes registered network event listeners.
    private void UnsubscribeNetworkCallbacks()
    {
        if (networkManager == null)
            return;

        networkManager.OnClientDisconnectCallback
            -= HandleClientDisconnected;

        networkManager.OnClientStopped
            -= HandleClientStopped;

        networkManager.OnServerStopped
            -= HandleServerStopped;
    }

    // Cleans up network listeners when the controller is destroyed.
    private void OnDestroy()
    {
        UnsubscribeNetworkCallbacks();
    }
}