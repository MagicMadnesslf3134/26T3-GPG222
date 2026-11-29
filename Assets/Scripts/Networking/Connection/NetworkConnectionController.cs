using System;
using System.Collections;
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

    private NetworkManager networkManager;
    private RelayConnectionService relayService;

    private bool sessionStarted;
    private bool isConnecting;
    private bool isReturningToMenu;

    private string currentJoinCode = string.Empty;

    // Retrieves connection services and registers network callbacks.
    private void Start()
    {
        networkManager = NetworkManager.Singleton;
        relayService = GetComponent<RelayConnectionService>();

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

        SetConnectionStatus("Ready to connect.");
        SetConnectionControls(true);
    }

    // Creates a Relay allocation and starts the NGO host.
    public async void StartHost()
    {
        if (!CanStartConnection())
            return;

        BeginConnection("Creating Relay session...");

        try
        {
            int selectedPlayers = playerCountDropdown != null
                ? playerCountDropdown.value + 2
                : 2;

            UnityTransport transport =
                networkManager.GetComponent<UnityTransport>();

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

            MatchManager match = MatchManager.Instance;

            if (match == null || !match.IsSpawned)
            {
                throw new InvalidOperationException(
                    "MatchManager is unavailable."
                );
            }

            match.ConfigureRequiredPlayers(selectedPlayers);

            ShowWaitingPanel(true);

            Debug.Log("RELAY HOST STARTED");
        }
        catch (Exception exception)
        {
            if (this != null)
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

    // Joins a Relay allocation and starts the NGO client.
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

        BeginConnection("Joining Relay session...");

        try
        {
            UnityTransport transport =
                networkManager.GetComponent<UnityTransport>();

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

            if (!isReturningToMenu)
                ShowWaitingPanel(false);

            Debug.Log("RELAY CLIENT STARTED");
        }
        catch (Exception exception)
        {
            if (this != null)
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

    // Disables connection controls while an online request is pending.
    private void BeginConnection(string status)
    {
        isConnecting = true;

        SetConnectionControls(false);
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
            LeaveSession();
            return;
        }

        sessionStarted = false;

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
    }

    // Displays the waiting interface and the host's Relay join code.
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

            LeaveSession();
        }
    }

    // Recovers the connection menu when the local client stops.
    private void HandleClientStopped(bool wasHost)
    {
        if (sessionStarted && !isReturningToMenu)
            LeaveSession();
    }

    // Recovers the connection menu when the local server stops.
    private void HandleServerStopped(bool wasHost)
    {
        if (sessionStarted && !isReturningToMenu)
            LeaveSession();
    }

    // Begins the controlled shutdown of the current network session.
    public void LeaveSession()
    {
        if (isReturningToMenu)
            return;

        isReturningToMenu = true;

        SetConnectionControls(false);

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
}