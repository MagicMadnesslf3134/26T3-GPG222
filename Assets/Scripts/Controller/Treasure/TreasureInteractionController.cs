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

    // Processes local treasure interactions only during an active match.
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

        nextInteractionTime = Time.time + interactionCooldown;

        if (playerCamera == null)
        {
            if (networkPlayer.PlayerCameraTransform == null)
                return;

            RequestInteractionRpc(
                networkPlayer.PlayerCameraTransform.position,
                networkPlayer.PlayerCameraTransform.forward
            );

            return;
        }

        RequestInteractionRpc(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );
    }

    // Validates treasure interaction requests on the authoritative server.
    [Rpc(SendTo.Server)]
    private void RequestInteractionRpc(
        Vector3 rayOrigin,
        Vector3 rayDirection,
        RpcParams rpcParams = default)
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return;

        if (rpcParams.Receive.SenderClientId != OwnerClientId)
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

        if (!float.IsFinite(rayOrigin.x) ||
            !float.IsFinite(rayOrigin.y) ||
            !float.IsFinite(rayOrigin.z) ||
            !float.IsFinite(rayDirection.x) ||
            !float.IsFinite(rayDirection.y) ||
            !float.IsFinite(rayDirection.z))
            return;

        if (rayDirection.sqrMagnitude < 0.9f ||
            rayDirection.sqrMagnitude > 1.1f)
            return;

        if (networkPlayer.CarryAnchorTransform == null ||
            networkPlayer.PlayerCameraTransform == null)
            return;

        Vector3 serverEyePosition =
            networkPlayer.PlayerCameraTransform.position;

        if (Vector3.Distance(
            rayOrigin,
            serverEyePosition) > 1.5f)
            return;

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
}