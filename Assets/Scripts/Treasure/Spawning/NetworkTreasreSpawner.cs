using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class NetworkTreasureSpawner : NetworkBehaviour
{
    [Header("Treasure Definitions")]
    [SerializeField] private TreasureDefinition[] treasureDefinitions;

    [Header("Spawn Settings")]
    [SerializeField] private int initialTreasureCount = 10;
    [SerializeField] private Transform spawnCentre;
    [SerializeField] private Vector2 spawnAreaSize =
        new Vector2(5f, 5f);
    [SerializeField] private float spawnHeight = 1f;

    private readonly List<NetworkTreasure> spawnedTreasures =
        new List<NetworkTreasure>();

    // Spawns the initial treasure collection on the server.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        SpawnInitialTreasures();
    }

    // Creates the configured number of treasures.
    private void SpawnInitialTreasures()
    {
        for (int i = 0; i < initialTreasureCount; i++)
            SpawnTreasure();
    }

    // Selects and spawns one treasure using weighted probability.
    private void SpawnTreasure()
    {
        TreasureDefinition definition = SelectTreasureDefinition();

        if (definition == null ||
            definition.TreasurePrefab == null ||
            spawnCentre == null)
            return;

        Vector3 spawnPosition = GetRandomSpawnPosition();

        GameObject treasureObject = Instantiate(
            definition.TreasurePrefab,
            spawnPosition,
            Quaternion.identity
        );

        TreasureModel model =
            treasureObject.GetComponent<TreasureModel>();

        NetworkTreasure treasure =
            treasureObject.GetComponent<NetworkTreasure>();

        NetworkObject networkObject =
            treasureObject.GetComponent<NetworkObject>();

        if (model == null ||
            treasure == null ||
            networkObject == null)
        {
            Debug.LogError(
                "Treasure prefab is missing required components."
            );

            Destroy(treasureObject);
            return;
        }

        networkObject.Spawn();

        model.Configure(
            definition.ScoreValue,
            definition.CarryWeight
        );

        treasure.SetInitialTransform(
            spawnPosition,
            treasureObject.transform.rotation
        );

        spawnedTreasures.Add(treasure);

        Debug.Log(
            $"TREASURE SPAWNED | {definition.TreasureName} | " +
            $"Value: {definition.ScoreValue} | " +
            $"Weight: {definition.CarryWeight}"
        );
    }

    // Selects a treasure definition using weighted random selection.
    private TreasureDefinition SelectTreasureDefinition()
    {
        if (treasureDefinitions == null ||
            treasureDefinitions.Length == 0)
            return null;

        int totalWeight = 0;

        foreach (TreasureDefinition definition in treasureDefinitions)
        {
            if (definition != null &&
                definition.TreasurePrefab != null)
            {
                totalWeight += definition.SpawnWeight;
            }
        }

        if (totalWeight <= 0)
            return null;

        int selection = Random.Range(0, totalWeight);

        foreach (TreasureDefinition definition in treasureDefinitions)
        {
            if (definition == null ||
                definition.TreasurePrefab == null)
                continue;

            selection -= definition.SpawnWeight;

            if (selection < 0)
                return definition;
        }

        return null;
    }

    // Calculates a random position inside the configured spawn area.
    private Vector3 GetRandomSpawnPosition()
    {
        float x = Random.Range(
            -spawnAreaSize.x / 2f,
            spawnAreaSize.x / 2f
        );

        float z = Random.Range(
            -spawnAreaSize.y / 2f,
            spawnAreaSize.y / 2f
        );

        return spawnCentre.position +
            new Vector3(x, spawnHeight, z);
    }

    // Ensures valid spawn settings in the Inspector.
    private void OnValidate()
    {
        initialTreasureCount = Mathf.Max(1, initialTreasureCount);
        spawnAreaSize.x = Mathf.Max(0.1f, spawnAreaSize.x);
        spawnAreaSize.y = Mathf.Max(0.1f, spawnAreaSize.y);
        spawnHeight = Mathf.Max(0f, spawnHeight);
    }
}