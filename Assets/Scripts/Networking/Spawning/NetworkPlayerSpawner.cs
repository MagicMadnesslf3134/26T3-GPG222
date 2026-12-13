using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class NetworkPlayerSpawner : MonoBehaviour
{
    [Header("Spawn Points")]
    [SerializeField] private Transform[] spawnPoints =
        new Transform[4];

    private readonly Dictionary<ulong, int> assignedSlots =
        new Dictionary<ulong, int>();

    private readonly PlayerTeam[] teams =
    {
        PlayerTeam.Blue,
        PlayerTeam.Green,
        PlayerTeam.Red,
        PlayerTeam.Yellow
    };

    private NetworkManager networkManager;

    public int ReadyPlayerCount => assignedSlots.Count;

    // Registers connection and disconnection callbacks.
    private void Start()
    {
        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
            return;

        networkManager.OnClientConnectedCallback
            += HandleClientConnected;

        networkManager.OnClientDisconnectCallback
            += HandleClientDisconnected;

        if (networkManager.IsServer)
        {
            foreach (ulong clientId in
                networkManager.ConnectedClientsIds)
            {
                HandleClientConnected(clientId);
            }
        }
    }

    // Removes network connection event listeners.
    private void OnDestroy()
    {
        if (networkManager == null)
            return;

        networkManager.OnClientConnectedCallback
            -= HandleClientConnected;

        networkManager.OnClientDisconnectCallback
            -= HandleClientDisconnected;
    }

    // Assigns connecting players to available lobby slots.
    private void HandleClientConnected(ulong clientId)
    {
        if (!networkManager.IsServer)
            return;

        if (assignedSlots.ContainsKey(clientId))
            return;

        MatchManager match = MatchManager.Instance;

        if (match != null && match.IsSpawned)
        {
            if (match.CurrentState != MatchState.Waiting ||
                assignedSlots.Count >= match.RequiredPlayers)
            {
                RejectClient(clientId);
                return;
            }
        }

        int slot = FindAvailableSlot();

        if (slot == -1)
        {
            RejectClient(clientId);
            return;
        }

        if (!networkManager.ConnectedClients
            .TryGetValue(clientId, out var client))
            return;

        if (client.PlayerObject == null)
            return;

        if (slot >= spawnPoints.Length ||
            spawnPoints[slot] == null)
        {
            Debug.LogError(
                $"Spawn point for Player {slot + 1} is missing."
            );

            RejectClient(clientId);
            return;
        }

        NetworkObject player = client.PlayerObject;

        PlayerIdentityModel identity =
            player.GetComponent<PlayerIdentityModel>();

        if (identity == null)
        {
            Debug.LogError("PlayerIdentityModel is missing.");
            RejectClient(clientId);
            return;
        }

        assignedSlots.Add(clientId, slot);

        identity.AssignIdentity(
            slot + 1,
            teams[slot]
        );

        TeleportPlayer(player, spawnPoints[slot]);

        Debug.Log(
            $"PLAYER CONNECTED | Client: {clientId} | " +
            $"Team: {teams[slot]}"
        );
    }

    // Disconnects clients who cannot join the current lobby.
    private void RejectClient(ulong clientId)
    {
        Debug.LogWarning(
            $"CONNECTION REJECTED | Client: {clientId}"
        );

        if (clientId != NetworkManager.ServerClientId)
        {
            networkManager.DisconnectClient(clientId);
        }
    }

    // Finds the first unoccupied player slot.
    private int FindAvailableSlot()
    {
        for (int i = 0; i < teams.Length; i++)
        {
            if (!assignedSlots.ContainsValue(i))
                return i;
        }

        return -1;
    }

    // Releases treasure connections and removes disconnected player slots.
    private void HandleClientDisconnected(ulong clientId)
    {
        if (networkManager == null)
            return;

        if (clientId == networkManager.LocalClientId)
        {
            assignedSlots.Clear();
            return;
        }

        if (!networkManager.IsServer)
            return;

        if (!assignedSlots.Remove(clientId))
            return;

        NetworkTreasure[] treasures =
            FindObjectsByType<NetworkTreasure>(
                FindObjectsSortMode.None
            );

        foreach (NetworkTreasure treasure in treasures)
        {
            if (treasure != null && treasure.IsSpawned)
            {
                treasure.Release(clientId);
            }
        }

        Debug.Log(
            $"PLAYER DISCONNECTED | Client: {clientId} | " +
            $"Remaining players: {ReadyPlayerCount}"
        );
    }

    // Determines whether the specified team has a connected player.
    public bool IsTeamActive(PlayerTeam team)
    {
        for (int i = 0; i < teams.Length; i++)
        {
            if (teams[i] == team)
                return assignedSlots.ContainsValue(i);
        }

        return false;
    }

    // Returns connected players to their original spawn points.
    public void ResetPlayerPositions()
    {
        if (networkManager == null ||
            !networkManager.IsServer)
            return;

        foreach (var assignment in assignedSlots)
        {
            ulong clientId = assignment.Key;
            int slot = assignment.Value;

            if (slot >= spawnPoints.Length ||
                spawnPoints[slot] == null)
                continue;

            if (!networkManager.ConnectedClients
                .TryGetValue(clientId, out var client))
                continue;

            if (client.PlayerObject == null)
                continue;

            NetworkObject player = client.PlayerObject;

            NetworkPlayer networkPlayer =
                player.GetComponent<NetworkPlayer>();

            if (networkPlayer != null)
                networkPlayer.ReleaseCarriedTreasure();

            TeleportPlayer(player, spawnPoints[slot]);

            Debug.Log(
                $"PLAYER RESET | Client: {clientId} | " +
                $"Team: {teams[slot]}"
            );
        }
    }

    // Teleports a player and resets their local camera orientation.
    private void TeleportPlayer(
        NetworkObject player,
        Transform spawnPoint)
    {
        CharacterController characterController =
            player.GetComponent<CharacterController>();

        CustomNetworkTransform networkTransform =
            player.GetComponent<CustomNetworkTransform>();

        NetworkPlayer networkPlayer =
            player.GetComponent<NetworkPlayer>();

        bool wasEnabled =
            characterController != null &&
            characterController.enabled;

        if (characterController != null)
            characterController.enabled = false;

        if (networkTransform != null)
        {
            networkTransform.Teleport(
                spawnPoint.position,
                spawnPoint.rotation
            );
        }
        else
        {
            Debug.LogWarning(
                "CustomNetworkTransform is missing from the player."
            );

            player.transform.SetPositionAndRotation(
                spawnPoint.position,
                spawnPoint.rotation
            );
        }

        if (characterController != null)
            characterController.enabled = wasEnabled;

        if (networkPlayer != null)
            networkPlayer.ResetPlayerCamera();
    }
}