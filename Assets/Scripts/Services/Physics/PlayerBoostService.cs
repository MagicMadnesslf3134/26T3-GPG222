using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(PlayerMovementService))]
[RequireComponent(typeof(NetworkObject))]
public class PlayerBoostService : NetworkBehaviour
{
    [Header("Movement Boost")]
    [SerializeField] private float boostSpeedMultiplier = 1.6f;
    [SerializeField] private float boostDuration = 0.75f;
    [SerializeField] private float boostCooldown = 4f;

    private PlayerMovementService movementService;

    private double boostEndTime;
    private double nextBoostTime;

    private bool isBoosting;

    public bool IsBoosting => isBoosting;

    // Retrieves the player's movement service.
    private void Awake()
    {
        movementService =
            GetComponent<PlayerMovementService>();
    }

    // Initialises the server-authoritative boost state.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        isBoosting = false;
        boostEndTime = 0;
        nextBoostTime = 0;

        movementService.SetBoostMultiplier(1f);
    }

    // Updates boost expiration while preserving paused boosts.
    private void Update()
    {
        if (!IsSpawned || !IsServer)
            return;

        MatchManager match = MatchManager.Instance;

        if (match != null && match.IsPaused)
            return;

        if (match == null || !match.IsPlaying)
        {
            if (isBoosting)
                EndBoost();

            return;
        }

        if (isBoosting &&
            match.GameplayTime >= boostEndTime)
        {
            EndBoost();
        }
    }

    // Activates a boost when gameplay and cooldown conditions permit.
    public bool TryActivateBoost()
    {
        if (!IsServer || !IsSpawned)
            return false;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return false;

        double currentTime = match.GameplayTime;

        if (isBoosting || currentTime < nextBoostTime)
            return false;

        isBoosting = true;

        boostEndTime = currentTime + boostDuration;
        nextBoostTime = currentTime + boostCooldown;

        movementService.SetBoostMultiplier(
            boostSpeedMultiplier
        );

        return true;
    }

    // Restores the player's normal movement multiplier.
    private void EndBoost()
    {
        isBoosting = false;

        if (movementService != null)
            movementService.SetBoostMultiplier(1f);
    }

    // Clears the active boost when the player despawns.
    public override void OnNetworkDespawn()
    {
        if (IsServer)
            EndBoost();
    }

    // Ensures boost settings remain within valid ranges.
    private void OnValidate()
    {
        boostSpeedMultiplier =
            Mathf.Max(1f, boostSpeedMultiplier);

        boostDuration =
            Mathf.Max(0.05f, boostDuration);

        boostCooldown =
            Mathf.Max(boostDuration, boostCooldown);
    }

    // Resets the boost duration and cooldown for a new match.
    public void ResetBoost()
    {
        if (!IsServer || !IsSpawned)
            return;

        EndBoost();

        boostEndTime = 0;
        nextBoostTime = 0;

        Debug.Log(
            $"BOOST RESET | Player: {OwnerClientId}"
        );
    }
}