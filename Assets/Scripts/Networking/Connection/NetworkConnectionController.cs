using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using TMPro;

[RequireComponent(typeof(RelayConnectionService))]
public class NetworkConnectionController : MonoBehaviour
{
    [Header("Connection Panels")]
    [SerializeField] private GameObject networkPanel;
    [SerializeField] private GameObject waitingPanel;

    [Header("Connection Controls")]
    [SerializeField] private TMP_Dropdown playerCountDropdown;
    [SerializeField] private TMP_InputField joinCodeInputField;
    [SerializeField] private TMP_Text connectionStatusText;
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;

    [Header("Relay Join Code")]
    [SerializeField] private GameObject joinCodePanel;
    [SerializeField] private TMP_Text joinCodeText;

    [Header("Connection Settings")]
    [SerializeField] private float connectionTimeout = 20f;

    private NetworkManager networkManager;
    private RelayConnectionService relayService;
    private WaitingLobbyView waitingLobbyView;

    private bool sessionStarted;
    private bool isConnecting;
    private bool isReturningToMenu;

    private string currentJoinCode = string.Empty;

    private static string pendingMenuStatus = string.Empty;

    // Retrieves connection services and begins background preparation.
    private void Start()
    {
        networkManager = NetworkManager.Singleton;
        relayService = GetComponent<RelayConnectionService>();

        if (waitingPanel != null)
        {
            waitingLobbyView =
                waitingPanel.GetComponentInChildren<WaitingLobbyView>(
                    true
                );
        }

        if (networkManager == null)
        {
            Debug.LogError("NetworkManager is missing.");
            SetConnectionStatus("NetworkManager is missing.");
            SetConnectionControls(false);
            return;
        }

        networkManager.OnClientDisconnectCallback +=
            HandleClientDisconnected;

        networkManager.OnClientStopped +=
            HandleClientStopped;

        networkManager.OnServerStopped +=
            HandleServerStopped;

        if (joinCodePanel != null)
            joinCodePanel.SetActive(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (!string.IsNullOrEmpty(pendingMenuStatus))
        {
            SetConnectionStatus(pendingMenuStatus);
            pendingMenuStatus = string.Empty;
        }
        else
        {
            SetConnectionStatus("Ready to connect.");
        }

        SetConnectionControls(true);

        PrepareOnlineServices();
    }

    // Initialises and authenticates online services in the background.
    private async void PrepareOnlineServices()
    {
        try
        {
            await relayService.PrepareServicesAsync();

            if (this == null || isReturningToMenu)
                return;

            Debug.Log("ONLINE SERVICES READY");
        }
        catch (Exception exception)
        {
            if (this == null)
                return;

            Debug.LogWarning(
                "Background services preparation failed. " +
                "Services will be retried on connection. " +
                exception.Message
            );
        }
    }

    // Creates a Relay allocation and starts the NGO host.
    public async void StartHost()
    {
        if (!CanStartConnection())
            return;

        int selectedPlayers = playerCountDropdown != null
            ? playerCountDropdown.value + 2
            : 2;

        double connectionStartTime =
            Time.realtimeSinceStartupAsDouble;

        BeginConnection("Preparing online services...");

        try
        {
            UnityTransport transport =
                networkManager.GetComponent<UnityTransport>();

            await relayService.InitialiseAsync();

            if (this == null || isReturningToMenu)
                return;

            SetConnectionStatus("Creating Relay session...");

            currentJoinCode =
                await relayService.CreateRelayAsync(
                    selectedPlayers,
                    transport
                );

            if (this == null || isReturningToMenu)
                return;

            SetConnectionStatus("Starting host...");

            sessionStarted = true;

            if (!networkManager.StartHost())
            {
                throw new InvalidOperationException(
                    "Unable to start the host."
                );
            }

            if (isReturningToMenu)
                return;

            MatchManager match = MatchManager.Instance;

            if (match == null || !match.IsSpawned)
            {
                throw new InvalidOperationException(
                    "MatchManager is unavailable."
                );
            }

            match.ConfigureRequiredPlayers(selectedPlayers);

            ShowWaitingPanel(true);

            LogConnectionTime(
                "HOST CONNECTION",
                connectionStartTime
            );

            Debug.Log("RELAY HOST STARTED");
        }
        catch (Exception exception)
        {
            if (this != null && !isReturningToMenu)
            {
                HandleConnectionFailure(
                    "Unable to host game.",
                    exception
                );
            }
        }
        finally
        {
            if (this != null)
                FinishConnectionAttempt();
        }
    }

    // Joins a Relay allocation and confirms the NGO client connection.
    public async void StartClient()
    {
        if (!CanStartConnection())
            return;

        string enteredCode = joinCodeInputField != null
            ? joinCodeInputField.text.Trim().ToUpperInvariant()
            : string.Empty;

        if (string.IsNullOrWhiteSpace(enteredCode))
        {
            SetConnectionStatus("Please enter a join code.");
            return;
        }

        double connectionStartTime =
            Time.realtimeSinceStartupAsDouble;

        BeginConnection("Preparing online services...");

        try
        {
            UnityTransport transport =
                networkManager.GetComponent<UnityTransport>();

            await relayService.InitialiseAsync();

            if (this == null || isReturningToMenu)
                return;

            SetConnectionStatus("Joining Relay session...");

            await relayService.JoinRelayAsync(
                enteredCode,
                transport
            );

            if (this == null || isReturningToMenu)
                return;

            currentJoinCode = enteredCode;

            SetConnectionStatus("Connecting to host...");

            sessionStarted = true;

            if (!networkManager.StartClient())
            {
                throw new InvalidOperationException(
                    "Unable to start the client."
                );
            }

            double networkStartTime =
                Time.realtimeSinceStartupAsDouble;

            await WaitForClientConnectionAsync();

            if (this == null || isReturningToMenu)
                return;

            LogConnectionTime(
                "NGO CLIENT CONNECTION",
                networkStartTime
            );

            ShowWaitingPanel(false);

            LogConnectionTime(
                "TOTAL CLIENT CONNECTION",
                connectionStartTime
            );

            Debug.Log("RELAY CLIENT CONNECTED");
        }
        catch (Exception exception)
        {
            if (this != null && !isReturningToMenu)
            {
                HandleConnectionFailure(
                    "Unable to join game. Check your join code.",
                    exception
                );
            }
        }
        finally
        {
            if (this != null)
                FinishConnectionAttempt();
        }
    }

    // Waits until the client connects or the connection attempt fails.
    private async Task WaitForClientConnectionAsync()
    {
        double startTime =
            Time.realtimeSinceStartupAsDouble;

        while (true)
        {
            if (this == null || isReturningToMenu)
                return;

            if (networkManager == null)
            {
                throw new InvalidOperationException(
                    "NetworkManager is unavailable."
                );
            }

            if (networkManager.IsConnectedClient)
                return;

            if (!networkManager.IsListening ||
                networkManager.ShutdownInProgress)
            {
                throw new InvalidOperationException(
                    "The network connection was interrupted."
                );
            }

            if (Time.realtimeSinceStartupAsDouble -
                startTime >= connectionTimeout)
            {
                throw new TimeoutException(
                    "The client connection timed out."
                );
            }

            await Task.Yield();
        }
    }

    // Determines whether a new connection attempt is permitted.
    private bool CanStartConnection()
    {
        return networkManager != null &&
               relayService != null &&
               !networkManager.IsListening &&
               !networkManager.ShutdownInProgress &&
               !sessionStarted &&
               !isConnecting &&
               !isReturningToMenu;
    }

    // Displays the waiting interface immediately after a connection request.
    private void BeginConnection(string status)
    {
        isConnecting = true;

        SetConnectionControls(false);

        if (joinCodePanel != null)
            joinCodePanel.SetActive(false);

        if (waitingLobbyView != null)
            waitingLobbyView.BeginConnecting(status);

        if (waitingPanel != null)
            waitingPanel.SetActive(true);

        if (networkPanel != null)
            networkPanel.SetActive(false);

        SetConnectionStatus(status);
    }

    // Restores connection controls after an unsuccessful request.
    private void FinishConnectionAttempt()
    {
        isConnecting = false;

        if (!sessionStarted && !isReturningToMenu)
            SetConnectionControls(true);
    }

    // Handles service and networking errors during connection attempts.
    private void HandleConnectionFailure(
        string message,
        Exception exception)
    {
        Debug.LogException(exception);

        SetConnectionStatus(message);

        currentJoinCode = string.Empty;

        if (isReturningToMenu)
            return;

        if (sessionStarted ||
            networkManager.IsListening ||
            networkManager.ShutdownInProgress)
        {
            pendingMenuStatus = message;

            BeginSessionShutdown();

            return;
        }

        sessionStarted = false;

        if (waitingLobbyView != null)
            waitingLobbyView.EndConnecting();

        if (joinCodePanel != null)
            joinCodePanel.SetActive(false);

        if (waitingPanel != null)
            waitingPanel.SetActive(false);

        if (networkPanel != null)
            networkPanel.SetActive(true);
    }

    // Updates the availability of the connection menu controls.
    private void SetConnectionControls(bool interactable)
    {
        if (hostButton != null)
            hostButton.interactable = interactable;

        if (joinButton != null)
            joinButton.interactable = interactable;

        if (playerCountDropdown != null)
            playerCountDropdown.interactable = interactable;

        if (joinCodeInputField != null)
            joinCodeInputField.interactable = interactable;
    }

    // Displays feedback about the current connection operation.
    private void SetConnectionStatus(string status)
    {
        if (connectionStatusText != null)
            connectionStatusText.text = status;

        if (isConnecting && waitingLobbyView != null)
            waitingLobbyView.SetConnectingStatus(status);
    }

    // Displays the connected waiting interface and the host's join code.
    private void ShowWaitingPanel(bool isHost)
    {
        if (isReturningToMenu)
            return;

        if (joinCodeText != null)
            joinCodeText.text = currentJoinCode;

        if (joinCodePanel != null)
            joinCodePanel.SetActive(isHost);

        if (networkPanel != null)
            networkPanel.SetActive(false);

        if (waitingPanel != null)
            waitingPanel.SetActive(true);

        if (waitingLobbyView != null)
            waitingLobbyView.EndConnecting();
    }

    // Copies the host's current Relay join code to the clipboard.
    public void CopyJoinCode()
    {
        if (networkManager == null ||
            !networkManager.IsHost ||
            string.IsNullOrWhiteSpace(currentJoinCode))
            return;

        GUIUtility.systemCopyBuffer = currentJoinCode;

        Debug.Log("RELAY JOIN CODE COPIED");
    }

    // Records the elapsed time associated with a connection operation.
    private void LogConnectionTime(
        string operation,
        double startTime)
    {
        double elapsedTime =
            Time.realtimeSinceStartupAsDouble -
            startTime;

        Debug.Log(
            $"{operation} | " +
            $"Duration: {elapsedTime:F3} seconds"
        );
    }

    // Returns the local player to the menu after disconnection.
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
            Debug.Log("LOCAL PLAYER DISCONNECTED");

            pendingMenuStatus = isConnecting
                ? "Unable to establish a connection."
                : "Disconnected from the game.";

            BeginSessionShutdown();
        }
    }

    // Recovers the connection menu when the local client stops.
    private void HandleClientStopped(bool wasHost)
    {
        if (sessionStarted && !isReturningToMenu)
        {
            pendingMenuStatus = "Connection closed.";

            BeginSessionShutdown();
        }
    }

    // Recovers the connection menu when the local server stops.
    private void HandleServerStopped(bool wasHost)
    {
        if (sessionStarted && !isReturningToMenu)
        {
            pendingMenuStatus = "Session closed.";

            BeginSessionShutdown();
        }
    }

    // Handles requests to leave an established network session.
    public void LeaveSession()
    {
        if (isReturningToMenu)
            return;

        if (isConnecting)
        {
            Debug.Log(
                "Please wait for the connection attempt to finish."
            );

            return;
        }

        BeginSessionShutdown();
    }

    // Begins the controlled shutdown of the current network session.
    private void BeginSessionShutdown()
    {
        if (isReturningToMenu)
            return;

        isReturningToMenu = true;

        SetConnectionControls(false);

        if (waitingLobbyView != null &&
            waitingPanel != null &&
            waitingPanel.activeInHierarchy)
        {
            waitingLobbyView.BeginConnecting(
                "Returning to menu..."
            );
        }

        StartCoroutine(ReturnToMenu());
    }

    // Shuts down networking and reloads the original connection scene.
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
        isConnecting = false;

        currentJoinCode = string.Empty;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int sceneIndex =
            SceneManager.GetActiveScene().buildIndex;

        UnsubscribeNetworkCallbacks();

        if (networkManager != null)
            Destroy(networkManager.gameObject);

        yield return null;

        Debug.Log("RETURNING TO CONNECTION MENU");

        SceneManager.LoadScene(
            sceneIndex,
            LoadSceneMode.Single
        );
    }

    // Removes registered networking callbacks.
    private void UnsubscribeNetworkCallbacks()
    {
        if (networkManager == null)
            return;

        networkManager.OnClientDisconnectCallback -=
            HandleClientDisconnected;

        networkManager.OnClientStopped -=
            HandleClientStopped;

        networkManager.OnServerStopped -=
            HandleServerStopped;
    }

    // Cleans up networking callbacks when the controller is destroyed.
    private void OnDestroy()
    {
        UnsubscribeNetworkCallbacks();
    }

    // Prevents invalid connection timeout settings.
    private void OnValidate()
    {
        connectionTimeout =
            Mathf.Max(1f, connectionTimeout);
    }
}