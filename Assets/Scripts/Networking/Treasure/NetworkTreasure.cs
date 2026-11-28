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

    private readonly Dictionary<ulong, double> connectionStartTimes =
        new Dictionary<ulong, double>();

    private TreasureModel treasureModel;
    private TreasurePhysicsService physicsService;
    private TreasureOwnershipModel ownershipModel;

    private Vector3 initialPosition;
    private Quaternion initialRotation;

    public TreasureModel Model => treasureModel;
    public TreasureOwnershipModel Ownership => ownershipModel;

    // Retrieves the treasure's associated components.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
        physicsService = GetComponent<TreasurePhysicsService>();
        ownershipModel = GetComponent<TreasureOwnershipModel>();
    }

    // Records the treasure's initial server-side transform.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    // Controls physics suspension and carrier distance validation.
    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsSpawned)
            return;

        if (match.IsPaused)
        {
            physicsService.PausePhysics();
            return;
        }

        physicsService.ResumePhysics(match.IsPlaying);

        if (!match.IsPlaying || carriers.Count == 0)
            return;

        CheckBreakingDistances();
    }

    // Attempts to establish a new treasure carrier connection.
    public bool TryGrab(NetworkPlayer player)
    {
        MatchManager match = MatchManager.Instance;

        if (!IsServer ||
            !IsSpawned ||
            match == null ||
            !match.IsPlaying ||
            player == null ||
            !player.IsSpawned ||
            player.IsCarryingTreasure)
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
                $"PICKUP BLOCKED | Team: {team} | " +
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

        connectionStartTimes[clientId] =
            match.GameplayTime;

        player.SetCarriedTreasure(this);

        return true;
    }

    // Releases the specified player's treasure connection.
    public void Release(ulong clientId)
    {
        if (!IsServer)
            return;

        if (!carriers.TryGetValue(
            clientId,
            out NetworkPlayer player))
            return;

        carriers.Remove(clientId);
        connectionStartTimes.Remove(clientId);

        physicsService.Detach(clientId);
        treasureModel.RemoveCarrier(clientId);

        if (player != null)
            player.ClearCarriedTreasure(this);
    }

    // Releases every active treasure carrier.
    public void Release()
    {
        if (!IsServer)
            return;

        List<ulong> clientIds =
            new List<ulong>(carriers.Keys);

        foreach (ulong clientId in clientIds)
        {
            Release(clientId);
        }
    }

    // Releases carriers who do not belong to the defending team.
    public void ReleaseOpposingCarriers(PlayerTeam defendingTeam)
    {
        if (!IsServer || defendingTeam == PlayerTeam.None)
            return;

        List<ulong> opposingClients = new List<ulong>();

        foreach (KeyValuePair<ulong, NetworkPlayer> entry
            in carriers)
        {
            NetworkPlayer player = entry.Value;

            if (player == null)
            {
                opposingClients.Add(entry.Key);
                continue;
            }

            PlayerIdentityModel identity =
                player.GetComponent<PlayerIdentityModel>();

            if (identity == null ||
                identity.Team != defendingTeam)
            {
                opposingClients.Add(entry.Key);
            }
        }

        foreach (ulong clientId in opposingClients)
        {
            Release(clientId);
        }
    }

    // Releases invalid or excessively stretched carrier connections.
    private void CheckBreakingDistances()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return;

        List<ulong> disconnectedClients =
            new List<ulong>();

        foreach (KeyValuePair<ulong, NetworkPlayer> entry
            in carriers)
        {
            ulong clientId = entry.Key;
            NetworkPlayer player = entry.Value;

            if (player == null ||
                !player.IsSpawned ||
                player.CarryAnchorTransform == null)
            {
                disconnectedClients.Add(clientId);
                continue;
            }

            if (connectionStartTimes.TryGetValue(
                clientId,
                out double connectionTime))
            {
                double connectionAge =
                    match.GameplayTime - connectionTime;

                if (connectionAge < breakingGracePeriod)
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
        {
            Release(clientId);
        }
    }

    // Clears carrier connections when the treasure despawns.
    public override void OnNetworkDespawn()
    {
        if (!IsServer)
            return;

        physicsService.ResumePhysics(false);

        foreach (NetworkPlayer player in carriers.Values)
        {
            if (player != null)
                player.ClearCarriedTreasure(this);
        }

        carriers.Clear();
        connectionStartTimes.Clear();

        physicsService.DetachAll();
    }

    // Ensures connection settings remain within valid ranges.
    private void OnValidate()
    {
        breakingDistance =
            Mathf.Max(0.1f, breakingDistance);

        breakingGracePeriod =
            Mathf.Max(0f, breakingGracePeriod);
    }

    // Restores the treasure's initial state for a new match.
    public void ResetTreasure()
    {
        if (!IsServer || !IsSpawned)
            return;

        physicsService.ResumePhysics(false);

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

        Debug.Log($"TREASURE RESET | {gameObject.name}");
    }

    // Records the treasure's assigned initial spawn transform.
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