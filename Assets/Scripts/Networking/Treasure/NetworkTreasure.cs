using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(TreasureModel))]
[RequireComponent(typeof(TreasurePhysicsService))]
[RequireComponent(typeof(TreasureOwnershipModel))]
public class NetworkTreasure : NetworkBehaviour
{
    private const int MaximumCarriers = 2;

    [Header("Tug-of-War Settings")]
    [SerializeField] private float breakingDistance = 6f;
    [SerializeField] private float breakingGracePeriod = 0.35f;

    private readonly Dictionary<ulong, NetworkPlayer> carriers =
        new Dictionary<ulong, NetworkPlayer>();

    private readonly Dictionary<ulong, float> connectionStartTimes =
        new Dictionary<ulong, float>();

    private TreasureModel treasureModel;
    private TreasurePhysicsService physicsService;
    private TreasureOwnershipModel ownershipModel;

    public TreasureModel Model => treasureModel;
    public TreasureOwnershipModel Ownership => ownershipModel;

    private Vector3 initialPosition;
    private Quaternion initialRotation;

    // Retrieves the components responsible for carrying, physics and ownership.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
        physicsService = GetComponent<TreasurePhysicsService>();
        ownershipModel = GetComponent<TreasureOwnershipModel>();
    }

    // Checks connection distances on the authoritative server.
    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || carriers.Count == 0)
            return;

        CheckBreakingDistances();
    }

    // Attempts to connect a player to an available carrying slot.
    public bool TryGrab(NetworkPlayer player)
    {
        if (!IsServer || !IsSpawned || player == null ||
            !player.IsSpawned || player.IsCarryingTreasure)
            return false;

        if (carriers.Count >= MaximumCarriers)
            return false;

        ulong clientId = player.OwnerClientId;

        if (carriers.ContainsKey(clientId))
            return false;

        PlayerIdentityModel identity =
            player.GetComponent<PlayerIdentityModel>();

        if (identity == null)
            return false;

        PlayerTeam team = identity.Team;

        if (team == PlayerTeam.None)
            return false;

        if (!ownershipModel.CanBeGrabbedBy(team))
        {
            Debug.Log(
                $"PICKUP BLOCKED | " +
                $"Team: {team} | " +
                $"Securing: {ownershipModel.IsSecuring} | " +
                $"Protected: {ownershipModel.IsProtected} | " +
                $"Time remaining: " +
                $"{ownershipModel.ProtectionTimeRemaining:F2}s"
            );

            return false;
        }

        Rigidbody anchor = player.CarryAnchorRigidbody;

        if (anchor == null)
            return false;

        bool attached = physicsService.Attach(
            clientId,
            anchor,
            treasureModel.Weight
        );

        if (!attached)
            return false;

        if (!treasureModel.AddCarrier(clientId, team))
        {
            physicsService.Detach(clientId);
            return false;
        }

        carriers.Add(clientId, player);
        connectionStartTimes[clientId] = Time.time;

        player.SetCarriedTreasure(this);

        return true;
    }

    // Releases one player's carrying connection without affecting other carriers.
    public void Release(ulong clientId)
    {
        if (!IsServer)
            return;

        if (!carriers.TryGetValue(clientId, out NetworkPlayer player))
            return;

        carriers.Remove(clientId);
        connectionStartTimes.Remove(clientId);

        physicsService.Detach(clientId);
        treasureModel.RemoveCarrier(clientId);

        if (player != null)
            player.ClearCarriedTreasure(this);
    }

    // Releases every player currently connected to the treasure.
    public void Release()
    {
        if (!IsServer)
            return;

        List<ulong> clientIds =
            new List<ulong>(carriers.Keys);

        foreach (ulong clientId in clientIds)
            Release(clientId);
    }

    // Disconnects opponents while preserving carriers belonging to the defending team.
    public void ReleaseOpposingCarriers(PlayerTeam defendingTeam)
    {
        if (!IsServer || defendingTeam == PlayerTeam.None)
            return;

        List<ulong> opposingClients = new List<ulong>();

        foreach (KeyValuePair<ulong, NetworkPlayer> entry in carriers)
        {
            NetworkPlayer player = entry.Value;

            if (player == null)
            {
                opposingClients.Add(entry.Key);
                continue;
            }

            PlayerIdentityModel identity =
                player.GetComponent<PlayerIdentityModel>();

            if (identity == null || identity.Team != defendingTeam)
                opposingClients.Add(entry.Key);
        }

        foreach (ulong clientId in opposingClients)
            Release(clientId);
    }

    // Disconnects carriers whose anchors exceed the permitted distance.
    private void CheckBreakingDistances()
    {
        List<ulong> disconnectedClients = new List<ulong>();

        foreach (KeyValuePair<ulong, NetworkPlayer> entry in carriers)
        {
            ulong clientId = entry.Key;
            NetworkPlayer player = entry.Value;

            if (player == null || !player.IsSpawned ||
                player.CarryAnchorTransform == null)
            {
                disconnectedClients.Add(clientId);
                continue;
            }

            if (connectionStartTimes.TryGetValue(
                clientId,
                out float connectionTime))
            {
                if (Time.time - connectionTime < breakingGracePeriod)
                    continue;
            }

            float distance = Vector3.Distance(
                player.CarryAnchorTransform.position,
                transform.position
            );

            if (distance > breakingDistance)
            {
                Debug.LogWarning(
                    $"TREASURE CONNECTION BROKEN | " +
                    $"Client: {clientId} | " +
                    $"Distance: {distance:F2} | " +
                    $"Limit: {breakingDistance:F2}"
                );

                disconnectedClients.Add(clientId);
            }
        }

        foreach (ulong clientId in disconnectedClients)
            Release(clientId);
    }

    // Clears physical connections and player references when treasure despawns.
    public override void OnNetworkDespawn()
    {
        if (!IsServer)
            return;

        foreach (NetworkPlayer player in carriers.Values)
        {
            if (player != null)
                player.ClearCarriedTreasure(this);
        }

        carriers.Clear();
        connectionStartTimes.Clear();

        physicsService.DetachAll();
    }

    // Prevents invalid connection-breaking settings.
    private void OnValidate()
    {
        breakingDistance = Mathf.Max(0.1f, breakingDistance);
        breakingGracePeriod = Mathf.Max(0f, breakingGracePeriod);
    }

    // Records the treasure's starting transform when it spawns.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }
    
    // Restores the treasure to its initial position and state.
    public void ResetTreasure()
    {
        if (!IsServer || !IsSpawned)
            return;

        Release();

        ownershipModel.ResetOwnership();
        treasureModel.ClearCarriers();

        Rigidbody body = GetComponent<Rigidbody>();

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        Unity.Netcode.Components.NetworkTransform networkTransform =
            GetComponent<Unity.Netcode.Components.NetworkTransform>();

        if (networkTransform != null)
        {
            networkTransform.Teleport(
                initialPosition,
                initialRotation,
                transform.localScale
            );
        }
        else
        {
            transform.SetPositionAndRotation(
                initialPosition,
                initialRotation
            );
        }

        if (body != null)
        {
            body.position = initialPosition;
            body.rotation = initialRotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        Debug.Log(
            $"TREASURE RESET | {gameObject.name}"
        );
    }
    
    // Records the server-assigned starting position for match resets.
    public void SetInitialTransform(
        Vector3 position,
        Quaternion rotation)
    {
        if (!IsServer)
            return;

        initialPosition = position;
        initialRotation = rotation;
    }
}