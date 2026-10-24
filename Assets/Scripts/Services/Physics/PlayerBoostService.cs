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

    // Retrieves the movement service responsible for applying the boost.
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

    // Monitors active boosts and ends them when their duration expires.
    private void Update()
    {
        if (!IsSpawned || !IsServer || !isBoosting)
            return;

        if (Time.time >= boostEndTime)
        {
            EndBoost();
        }
    }

    // Activates a temporary movement boost if the cooldown has expired.
    public bool TryActivateBoost()
    {
        if (!IsServer || !IsSpawned)
            return false;

        if (isBoosting || Time.time < nextBoostTime)
            return false;

        isBoosting = true;

        boostEndTime = Time.time + boostDuration;
        nextBoostTime = Time.time + boostCooldown;

        movementService.SetBoostMultiplier(boostSpeedMultiplier);

        return true;
    }

    // Restores normal movement speed when an active boost finishes.
    private void EndBoost()
    {
        isBoosting = false;

        if (movementService != null)
        {
            movementService.SetBoostMultiplier(1f);
        }
    }

    // Removes the boost when the player despawns from the network.
    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            EndBoost();
        }
    }

    // Prevents invalid boost settings from being entered in the Inspector.
    private void OnValidate()
    {
        boostSpeedMultiplier = Mathf.Max(1f, boostSpeedMultiplier);
        boostDuration = Mathf.Max(0.05f, boostDuration);
        boostCooldown = Mathf.Max(boostDuration, boostCooldown);
    }
}