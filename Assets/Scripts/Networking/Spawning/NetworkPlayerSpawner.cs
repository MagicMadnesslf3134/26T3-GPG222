using UnityEngine;
using Unity.Netcode;

public class NetworkPlayerSpawner : MonoBehaviour
{
    [SerializeField] private Vector3[] spawnPositions =
    {
        new Vector3(0f, 2f, -15f),
        new Vector3(-15f, 2f, 0f),
        new Vector3(0f, 2f, 15f),
        new Vector3(15f, 2f, 0f)
    };

    private void OnEnable()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback
                += HandleClientConnected;
        }
    }

    private void OnDisable()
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

        int index = (int)(clientId % (ulong)spawnPositions.Length);

        client.PlayerObject.transform.position =
            spawnPositions[index];
    }
}