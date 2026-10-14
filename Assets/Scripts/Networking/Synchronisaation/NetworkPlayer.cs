using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(PlayerModel))]
[RequireComponent(typeof(PlayerMovementService))]
[RequireComponent(typeof(PlayerInputController))]
[RequireComponent(typeof(PlayerView))]
public class NetworkPlayer : NetworkBehaviour
{
    private PlayerInputController inputController;
    private PlayerMovementService movementService;
    private PlayerView playerView;
    private CharacterController characterController;

    private Vector2 serverMovementInput;

    private void Awake()
    {
        inputController = GetComponent<PlayerInputController>();
        movementService = GetComponent<PlayerMovementService>();
        playerView = GetComponent<PlayerView>();
        characterController = GetComponent<CharacterController>();
    }

    public override void OnNetworkSpawn()
    {
        inputController.enabled = IsOwner;
        playerView.SetLocalPlayer(IsOwner);

        // Only the server simulates physical movement.
        characterController.enabled = IsServer;

        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsOwner)
        {
            ProcessLocalInput();
        }

        if (IsServer)
        {
            movementService.Move(
                serverMovementInput,
                Time.deltaTime
            );
        }
    }

    private void ProcessLocalInput()
    {
        Vector2 movement = inputController.MovementInput;
        Vector2 look = inputController.ConsumeLookInput();

        // Vertical camera rotation is local.
        playerView.RotateCamera(look.y);

        // Send movement and horizontal rotation
        // to the authoritative server.
        SubmitInputRpc(
            movement,
            look.x * playerView.MouseSensitivity
        );
    }

    [Rpc(SendTo.Server)]
    private void SubmitInputRpc(
        Vector2 movement,
        float yawDelta,
        RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        serverMovementInput =
            Vector2.ClampMagnitude(movement, 1f);

        // Clamp rotation to limit invalid input.
        float clampedYaw = Mathf.Clamp(
            yawDelta,
            -30f,
            30f
        );

        transform.Rotate(
            Vector3.up * clampedYaw
        );
    }

    public override void OnNetworkDespawn()
    {
        serverMovementInput = Vector2.zero;

        if (IsOwner)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
