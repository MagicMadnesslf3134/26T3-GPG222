using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(PlayerModel))]
[RequireComponent(typeof(PlayerMovementService))]
[RequireComponent(typeof(PlayerInputController))]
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

    private PlayerInputController inputController;
    private PlayerMovementService movementService;
    private PlayerBoostService boostService;
    private PlayerView playerView;
    private CharacterController characterController;

    private Vector2 serverMovementInput;
    private float lastInputReceivedTime;

    private NetworkTreasure carriedTreasure;

    public bool IsCarryingTreasure => carriedTreasure != null;
    public NetworkTreasure CarriedTreasure => carriedTreasure;
    public Transform CarryAnchorTransform => carryAnchor;
    public Rigidbody CarryAnchorRigidbody => carryAnchorRigidbody;
    public Transform PlayerCameraTransform => playerView.PlayerCameraTransform;

    // Retrieves the components responsible for player input, movement and presentation.
    private void Awake()
    {
        inputController = GetComponent<PlayerInputController>();
        movementService = GetComponent<PlayerMovementService>();
        boostService = GetComponent<PlayerBoostService>();
        playerView = GetComponent<PlayerView>();
        characterController = GetComponent<CharacterController>();

        inputController.enabled = false;
    }

    // Configures ownership, movement authority and camera access on spawn.
    public override void OnNetworkSpawn()
    {
        inputController.enabled = IsOwner;
        playerView.SetLocalPlayer(IsOwner);

        characterController.enabled = IsServer;

        serverMovementInput = Vector2.zero;
        lastInputReceivedTime = Time.time;

        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    // Processes input only for the locally owned player.
    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        ProcessLocalInput();
    }

    // Applies server-authoritative movement only during active gameplay.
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

    // Collects local movement, look and boost input during the match.
    private void ProcessLocalInput()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return;

        Vector2 movement = inputController.MovementInput;
        Vector2 look = inputController.ConsumeLookInput();

        if (Keyboard.current == null || !Application.isFocused)
        {
            movement = Vector2.zero;
            look = Vector2.zero;
        }

        playerView.RotateCamera(look.y);

        SubmitInputRpc(
            movement,
            look.x * playerView.MouseSensitivity
        );

        if (Application.isFocused &&
            Keyboard.current != null &&
            Keyboard.current.leftShiftKey.wasPressedThisFrame)
        {
            RequestBoostRpc();
        }
    }

    // Validates movement and rotation requests on the server.
    [Rpc(SendTo.Server)]
    private void SubmitInputRpc(
        Vector2 movement,
        float yawDelta,
        RpcParams rpcParams = default)
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
        {
            serverMovementInput = Vector2.zero;
            return;
        }

        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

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

    // Releases treasure and restores cursor access when despawning.
    public override void OnNetworkDespawn()
    {
        if (IsServer)
            ReleaseCarriedTreasure();

        serverMovementInput = Vector2.zero;
        inputController.enabled = false;

        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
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
    
    // Requests a camera reset for the player who owns this network object.
    public void ResetPlayerCamera()
    {
        if (!IsServer || !IsSpawned)
            return;

        ResetCameraRpc(
            RpcTarget.Single(OwnerClientId, RpcTargetUse.Temp)
        );
    }

    // Resets the local camera and clears pending look input.
    [Rpc(SendTo.SpecifiedInParams)]
    private void ResetCameraRpc(RpcParams rpcParams = default)
    {
        if (!IsOwner)
            return;

        if (playerView != null)
            playerView.ResetCamera();

        if (inputController != null)
            inputController.ConsumeLookInput();
    }
}