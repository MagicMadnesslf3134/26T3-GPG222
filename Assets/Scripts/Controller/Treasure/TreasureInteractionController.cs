using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

[RequireComponent(typeof(NetworkPlayer))]
public class TreasureInteractionController : NetworkBehaviour
{
    [Header("Interaction")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactionDistance = 5f;
    [SerializeField] private float interactionCooldown = 0.15f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private NetworkPlayer networkPlayer;
    private float nextInteractionTime;
    private float nextServerInteractionTime;

    // Retrieves the networked player responsible for treasure interaction.
    private void Awake()
    {
        networkPlayer = GetComponent<NetworkPlayer>();
    }

    // Processes local treasure interactions during an active match.
    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return;

        if (!Application.isFocused || Keyboard.current == null)
            return;

        if (Time.time < nextInteractionTime)
            return;

        if (!Keyboard.current.eKey.wasPressedThisFrame)
            return;

        Transform cameraTransform;

        if (playerCamera != null)
        {
            cameraTransform = playerCamera.transform;
        }
        else
        {
            cameraTransform = networkPlayer.PlayerCameraTransform;
        }

        if (cameraTransform == null)
            return;

        nextInteractionTime = Time.time + interactionCooldown;

        RequestInteractionRpc(cameraTransform.forward);
    }

    // Validates and processes treasure interactions on the server.
    [Rpc(SendTo.Server)]
    private void RequestInteractionRpc(
        Vector3 rayDirection,
        RpcParams rpcParams = default)
    {
        if (!IsServer ||
            rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return;

        if (Time.time < nextServerInteractionTime)
            return;

        nextServerInteractionTime =
            Time.time + interactionCooldown;

        if (networkPlayer.IsCarryingTreasure)
        {
            networkPlayer.ReleaseCarriedTreasure();
            return;
        }

        if (!float.IsFinite(rayDirection.x) ||
            !float.IsFinite(rayDirection.y) ||
            !float.IsFinite(rayDirection.z))
            return;

        if (rayDirection.sqrMagnitude < 0.9f ||
            rayDirection.sqrMagnitude > 1.1f)
            return;

        Transform cameraTransform =
            networkPlayer.PlayerCameraTransform;

        if (cameraTransform == null)
            return;

        Vector3 serverEyePosition =
            cameraTransform.position;

        if (!Physics.Raycast(
            serverEyePosition,
            rayDirection.normalized,
            out RaycastHit hit,
            interactionDistance,
            interactionLayers,
            QueryTriggerInteraction.Ignore))
            return;

        NetworkTreasure treasure =
            hit.collider.GetComponentInParent<NetworkTreasure>();

        if (treasure == null)
            return;

        treasure.TryGrab(networkPlayer);
    }

    // Prevents invalid interaction settings in the Inspector.
    private void OnValidate()
    {
        interactionDistance =
            Mathf.Max(0.1f, interactionDistance);

        interactionCooldown =
            Mathf.Max(0f, interactionCooldown);
    }
}