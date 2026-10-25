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

    private float boostEndTime;
    private float nextBoostTime;
    private bool isBoosting;

    public bool IsBoosting => isBoosting;

    // Retrieves the movement service responsible for applying boosts.
    private void Awake()
    {
        movementService = GetComponent<PlayerMovementService>();
    }

    // Resets the boost state when the player spawns on the server.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        isBoosting = false;
        boostEndTime = 0f;
        nextBoostTime = 0f;

        movementService.SetBoostMultiplier(1f);
    }

    // Ends boosts when their duration expires or gameplay stops.
    private void Update()
    {
        if (!IsSpawned || !IsServer)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
        {
            if (isBoosting)
                EndBoost();

            return;
        }

        if (isBoosting && Time.time >= boostEndTime)
            EndBoost();
    }

    // Activates a boost only during an active match.
    public bool TryActivateBoost()
    {
        if (!IsServer || !IsSpawned)
            return false;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return false;

        if (isBoosting || Time.time < nextBoostTime)
            return false;

        isBoosting = true;

        boostEndTime = Time.time + boostDuration;
        nextBoostTime = Time.time + boostCooldown;

        movementService.SetBoostMultiplier(boostSpeedMultiplier);

        return true;
    }

    // Restores the player's normal movement speed.
    private void EndBoost()
    {
        isBoosting = false;

        if (movementService != null)
            movementService.SetBoostMultiplier(1f);
    }

    // Removes active boosts when the player despawns.
    public override void OnNetworkDespawn()
    {
        if (IsServer)
            EndBoost();
    }

    // Prevents invalid boost settings in the Inspector.
    private void OnValidate()
    {
        boostSpeedMultiplier = Mathf.Max(1f, boostSpeedMultiplier);
        boostDuration = Mathf.Max(0.05f, boostDuration);
        boostCooldown = Mathf.Max(boostDuration, boostCooldown);
    }
    
    // Clears the boost and cooldown for a fresh match.
    public void ResetBoost()
    {
        if (!IsServer || !IsSpawned)
            return;

        EndBoost();

        boostEndTime = 0f;
        nextBoostTime = 0f;

        Debug.Log(
            $"BOOST RESET | Player: {OwnerClientId}"
        );
    }
}