using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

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

    // Registers the connection events used to assign players to available nests.
    private void Start()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkManager.Singleton.OnClientConnectedCallback
            += HandleClientConnected;

        NetworkManager.Singleton.OnClientDisconnectCallback
            += HandleClientDisconnected;

        if (NetworkManager.Singleton.IsServer)
        {
            foreach (ulong clientId in
                NetworkManager.Singleton.ConnectedClientsIds)
            {
                HandleClientConnected(clientId);
            }
        }
    }

    // Removes the connection event listeners when the spawning system is destroyed.
    private void OnDestroy()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkManager.Singleton.OnClientConnectedCallback
            -= HandleClientConnected;

        NetworkManager.Singleton.OnClientDisconnectCallback
            -= HandleClientDisconnected;
    }

    // Assigns each connected player an available slot, team and corresponding spawn location.
    private void HandleClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        if (assignedSlots.ContainsKey(clientId))
            return;

        int slot = FindAvailableSlot();

        if (slot == -1)
        {
            Debug.LogWarning("All player slots are occupied.");
            NetworkManager.Singleton.DisconnectClient(clientId);
            return;
        }

        if (!NetworkManager.Singleton.ConnectedClients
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
            return;
        }

        NetworkObject player = client.PlayerObject;

        PlayerIdentityModel identity =
            player.GetComponent<PlayerIdentityModel>();

        if (identity == null)
        {
            Debug.LogError("PlayerIdentityModel is missing.");
            return;
        }

        assignedSlots.Add(clientId, slot);

        identity.AssignIdentity(
            slot + 1,
            teams[slot]
        );

        Transform spawnPoint = spawnPoints[slot];
            Debug.Log($"Player {slot + 1} spawn target: " + 
            $"{spawnPoint.name}, Position: {spawnPoint.position}"
        );

        
        CharacterController characterController =
            player.GetComponent<CharacterController>();

        NetworkTransform networkTransform =
            player.GetComponent<NetworkTransform>();

        bool controllerWasEnabled =
            characterController != null && characterController.enabled;

        if (characterController != null)
            characterController.enabled = false;

        if (networkTransform != null)
        {
            networkTransform.Teleport(
                spawnPoint.position,
                spawnPoint.rotation,
                player.transform.localScale
            );
        }
        else
        {
            player.transform.SetPositionAndRotation(
                spawnPoint.position,
            spawnPoint.rotation
            );
        }

        if (characterController != null)
            characterController.enabled = controllerWasEnabled;

        Debug.Log(
            $"Player {slot + 1} position after teleport: " +
            $"{player.transform.position}"
        );


        Debug.Log(
            $"Client {clientId}: Player {slot + 1}, " +
            $"Team {teams[slot]}"
        );
    }

    // Finds the first player slot that has not been assigned to a connected client.
    private int FindAvailableSlot()
    {
        for (int i = 0; i < teams.Length; i++)
        {
            if (!assignedSlots.ContainsValue(i))
                return i;
        }

        return -1;
    }

    // Releases the assigned player slot when a client disconnects.
    private void HandleClientDisconnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        if (assignedSlots.Remove(clientId))
        {
            Debug.Log(
                $"Client {clientId} disconnected. " +
                "Their player slot is now available."
            );
        }
    }
}