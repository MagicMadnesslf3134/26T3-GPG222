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

    // Retrieves the components responsible for movement, input and player presentation.
    private void Awake()
    {
        inputController = GetComponent<PlayerInputController>();
        movementService = GetComponent<PlayerMovementService>();
        boostService = GetComponent<PlayerBoostService>();
        playerView = GetComponent<PlayerView>();
        characterController = GetComponent<CharacterController>();

        inputController.enabled = false;
    }

    // Configures player ownership, movement authority and camera access when the player spawns.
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

    // Processes input only for the player owned by the local client.
    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        ProcessLocalInput();
    }

    // Simulates server-authoritative movement using the player's current movement speed.
    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;

        if (Time.time - lastInputReceivedTime > inputTimeout)
            serverMovementInput = Vector2.zero;

        movementService.Move(
            serverMovementInput,
            Time.fixedDeltaTime
        );
    }

    // Collects movement and camera input before submitting instructions to the server.
    private void ProcessLocalInput()
    {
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

    // Validates the owner's input before applying movement and horizontal rotation on the server.
    [Rpc(SendTo.Server)]
    private void SubmitInputRpc(
        Vector2 movement,
        float yawDelta,
        RpcParams rpcParams = default)
    {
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

    // Records the carried treasure and applies its weight to the player's movement speed.
    public void SetCarriedTreasure(NetworkTreasure treasure)
    {
        if (!IsServer || treasure == null)
            return;

        carriedTreasure = treasure;

        movementService.SetCarryingWeight(
            treasure.Model.Weight
        );
    }

    // Clears the carried treasure and restores the player's normal movement speed.
    public void ClearCarriedTreasure(NetworkTreasure treasure)
    {
        if (!IsServer || carriedTreasure != treasure)
            return;

        carriedTreasure = null;
        movementService.SetCarryingWeight(0f);
    }


    // Requests the release of only this player's connection to the carried treasure.
    public void ReleaseCarriedTreasure()
    {
        if (!IsServer || carriedTreasure == null)
            return;

        carriedTreasure.Release(OwnerClientId);
    }


    // Releases carried treasure and disables player controls when the player leaves the network.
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

    
    // Requests a movement boost and validates the requesting player on the server.
    [Rpc(SendTo.Server)]
    private void RequestBoostRpc(RpcParams rpcParams = default)
    {
        if (!IsServer ||
            rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        if (boostService == null)
            return;

        boostService.TryActivateBoost();
    }
}