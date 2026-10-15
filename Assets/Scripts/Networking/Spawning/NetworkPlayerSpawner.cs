using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public class NetworkPlayerSpawner : MonoBehaviour
{
    [SerializeField] private Vector3[] spawnPositions =
    {
        new Vector3(0f, 1f, -12f),
        new Vector3(-12f, 1f, 0f),
        new Vector3(0f, 1f, 12f),
        new Vector3(12f, 1f, 0f)
    };

    private int nextSpawnIndex = 0;

    private void Start()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback
                += HandleClientConnected;
        }
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback
                -= HandleClientConnected;
        }
    }

    private void HandleClientConnected(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        if (!NetworkManager.Singleton.ConnectedClients
            .TryGetValue(clientId, out var client))
            return;

        if (client.PlayerObject == null)
            return;

        Vector3 spawnPosition =
            spawnPositions[nextSpawnIndex % spawnPositions.Length];

        nextSpawnIndex++;

        NetworkTransform networkTransform =
            client.PlayerObject.GetComponent<NetworkTransform>();

        if (networkTransform != null)
        {
            networkTransform.Teleport(
                spawnPosition,
                client.PlayerObject.transform.rotation,
                client.PlayerObject.transform.localScale
            );
        }
        else
        {
            client.PlayerObject.transform.position = spawnPosition;
        }

        Debug.Log(
            $"Spawned Client {clientId} at {spawnPosition}"
        );
    }
}