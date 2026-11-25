using System;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(PlayerModel))]
[RequireComponent(typeof(PlayerMovementService))]
[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(PlayerView))]
[RequireComponent(typeof(CharacterController))]
public class NetworkPlayer : NetworkBehaviour
{
    [Header("Network Movement")]
    [SerializeField] private float inputTimeout = 0.25f;
    [SerializeField] private float maximumYawPerUpdate = 30f;

    [Header("Treasure Carrying")]
    [SerializeField] private Transform carryAnchor;
    [SerializeField] private Rigidbody carryAnchorRigidbody;

    private PlayerController playerController;
    private PlayerMovementService movementService;
    private PlayerBoostService boostService;
    private PlayerView playerView;
    private CharacterController characterController;

    private Vector2 serverMovementInput;
    private float lastInputReceivedTime;

    private NetworkTreasure carriedTreasure;

    public event Action<bool> LocalPlayerChanged;
    public event Action CameraResetRequested;

    public bool IsCarryingTreasure => carriedTreasure != null;
    public NetworkTreasure CarriedTreasure => carriedTreasure;

    public Transform CarryAnchorTransform => carryAnchor;
    public Rigidbody CarryAnchorRigidbody => carryAnchorRigidbody;

    public Transform PlayerCameraTransform =>
        playerView.PlayerCameraTransform;

    // Retrieves the components responsible for networked player behaviour.
    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
        movementService = GetComponent<PlayerMovementService>();
        boostService = GetComponent<PlayerBoostService>();
        playerView = GetComponent<PlayerView>();
        characterController = GetComponent<CharacterController>();
    }

    // Configures player ownership, movement authority and event subscriptions.
    public override void OnNetworkSpawn()
    {
        characterController.enabled = IsServer;

        serverMovementInput = Vector2.zero;
        lastInputReceivedTime = Time.time;

        if (IsOwner)
        {
            playerController.MovementRequested += HandleMovementRequested;
            playerController.BoostRequested += HandleBoostRequested;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        playerController.SetLocalControl(IsOwner);

        LocalPlayerChanged?.Invoke(IsOwner);
    }

    // Applies server-authoritative movement during active gameplay.
    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
        {
            serverMovementInput = Vector2.zero;
            return;
        }

        if (Time.time - lastInputReceivedTime > inputTimeout)
            serverMovementInput = Vector2.zero;

        movementService.Move(
            serverMovementInput,
            Time.fixedDeltaTime
        );
    }

    // Sends local movement and rotation requests to the server.
    private void HandleMovementRequested(
        Vector2 movement,
        float yawDelta)
    {
        if (!IsSpawned || !IsOwner)
            return;

        SubmitInputRpc(
            movement,
            yawDelta
        );
    }

    // Sends a local boost request to the server.
    private void HandleBoostRequested()
    {
        if (!IsSpawned || !IsOwner)
            return;

        RequestBoostRpc();
    }

    // Validates movement and rotation requests on the server.
    [Rpc(SendTo.Server)]
    private void SubmitInputRpc(
        Vector2 movement,
        float yawDelta,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
        {
            serverMovementInput = Vector2.zero;
            return;
        }

        if (!float.IsFinite(movement.x) ||
            !float.IsFinite(movement.y) ||
            !float.IsFinite(yawDelta))
            return;

        serverMovementInput =
            Vector2.ClampMagnitude(movement, 1f);

        float acceptedYaw = Mathf.Clamp(
            yawDelta,
            -maximumYawPerUpdate,
            maximumYawPerUpdate
        );

        transform.Rotate(Vector3.up * acceptedYaw);

        lastInputReceivedTime = Time.time;
    }

    // Records carried treasure and applies its weight to movement speed.
    public void SetCarriedTreasure(NetworkTreasure treasure)
    {
        if (!IsServer || treasure == null)
            return;

        carriedTreasure = treasure;

        movementService.SetCarryingWeight(
            treasure.Model.Weight
        );
    }

    // Clears carried treasure and restores normal movement speed.
    public void ClearCarriedTreasure(NetworkTreasure treasure)
    {
        if (!IsServer || carriedTreasure != treasure)
            return;

        carriedTreasure = null;

        movementService.SetCarryingWeight(0f);
    }

    // Releases only this player's connection to carried treasure.
    public void ReleaseCarriedTreasure()
    {
        if (!IsServer || carriedTreasure == null)
            return;

        carriedTreasure.Release(OwnerClientId);
    }

    // Validates and activates a movement boost on the server.
    [Rpc(SendTo.Server)]
    private void RequestBoostRpc(RpcParams rpcParams = default)
    {
        if (!IsServer ||
            rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return;

        if (boostService == null)
            return;

        boostService.TryActivateBoost();
    }

    // Requests a camera reset for the owner of this network object.
    public void ResetPlayerCamera()
    {
        if (!IsServer || !IsSpawned)
            return;

        ResetCameraRpc(
            RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp)
        );
    }

    // Publishes a local camera reset event and clears pending input.
    [Rpc(SendTo.SpecifiedInParams)]
    private void ResetCameraRpc(RpcParams rpcParams = default)
    {
        if (!IsOwner)
            return;

        playerController.ResetInput();

        CameraResetRequested?.Invoke();
    }

    // Releases treasure and removes event subscriptions when despawning.
    public override void OnNetworkDespawn()
    {
        if (IsServer)
            ReleaseCarriedTreasure();

        playerController.MovementRequested -= HandleMovementRequested;
        playerController.BoostRequested -= HandleBoostRequested;

        playerController.SetLocalControl(false);

        serverMovementInput = Vector2.zero;

        LocalPlayerChanged?.Invoke(false);

        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // Prevents invalid network movement settings.
    private void OnValidate()
    {
        inputTimeout = Mathf.Max(0.01f, inputTimeout);

        maximumYawPerUpdate =
            Mathf.Clamp(maximumYawPerUpdate, 0f, 180f);
    }
}