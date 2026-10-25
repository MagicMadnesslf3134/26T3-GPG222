using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(TreasureModel))]
public class TreasureOwnershipModel : NetworkBehaviour
{
    [Header("Deposit Protection")]
    [SerializeField] private float protectionDuration = 5f;

    private readonly NetworkVariable<PlayerTeam> owningTeam =
        new NetworkVariable<PlayerTeam>(
            PlayerTeam.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<double> protectionEndTime =
        new NetworkVariable<double>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private TreasureModel treasureModel;

    private bool isSecuring;
    private PlayerTeam pendingDepositTeam = PlayerTeam.None;
    private int lastDisplayedSecond = -1;

    public int ScoreValue => treasureModel != null
        ? treasureModel.Value
        : 0;

    public PlayerTeam OwningTeam => owningTeam.Value;

    public bool IsSecuring => isSecuring;

    public PlayerTeam PendingDepositTeam => pendingDepositTeam;

    public bool IsProtected =>
        IsSpawned &&
        NetworkManager != null &&
        NetworkManager.ServerTime.Time < protectionEndTime.Value;

    public float ProtectionTimeRemaining =>
    !IsSpawned || NetworkManager == null
        ? 0f
        : Mathf.Max(
            0f,
            (float)(protectionEndTime.Value -
            NetworkManager.ServerTime.Time)
        );

    // Retrieves the treasure model containing the treasure's score value.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
    }

    // Resets ownership and protection when the treasure spawns on the server.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        owningTeam.Value = PlayerTeam.None;
        protectionEndTime.Value = 0;

        isSecuring = false;
        pendingDepositTeam = PlayerTeam.None;
    }

    // Marks the treasure as being secured while it falls into a nest.
    public bool BeginDeposit(PlayerTeam team)
    {
        if (!IsServer ||
            !IsSpawned ||
            isSecuring ||
            team == PlayerTeam.None)
            return false;

        isSecuring = true;
        pendingDepositTeam = team;

        return true;
    }

    // Finalises treasure ownership and starts protection after landing.
    public void CompleteDeposit()
    {
        if (!IsServer ||
            !IsSpawned ||
            !isSecuring ||
            pendingDepositTeam == PlayerTeam.None)
            return;

        owningTeam.Value = pendingDepositTeam;

        protectionEndTime.Value =
            NetworkManager.ServerTime.Time + protectionDuration;

        Debug.Log(
            $"PROTECTION STARTED | " +
            $"Owner: {owningTeam.Value} | " +
            $"Protected: {IsProtected} | " +
            $"Duration: {protectionDuration} seconds"
        );

        isSecuring = false;
        pendingDepositTeam = PlayerTeam.None;
    }

    // Determines whether a player is allowed to grab this treasure.
    public bool CanBeGrabbedBy(PlayerTeam team)
    {
        if (team == PlayerTeam.None)
            return false;

        if (isSecuring || IsProtected)
            return false;

        return true;
    }

    // Ensures the protection duration cannot be negative.
    private void OnValidate()
    {
        protectionDuration = Mathf.Max(0f, protectionDuration);
    }

    // Displays the remaining protection time once per second on the server.
    private void Update()
    {
        if (!IsSpawned || !IsServer)
            return;

        if (!IsProtected)
        {
            lastDisplayedSecond = -1;
        return;
        }

        int remainingSeconds =
            Mathf.CeilToInt(ProtectionTimeRemaining);

        if (remainingSeconds == lastDisplayedSecond)
            return;

        lastDisplayedSecond = remainingSeconds;

        Debug.Log(
            $"PROTECTION COUNTDOWN | " +
            $"Treasure: {name} | " +
            $"Remaining: {ProtectionTimeRemaining:F2}s"
        );
    }
    
    // Clears treasure ownership, pending deposits and protection.
    public void ResetOwnership()
    {
        if (!IsServer || !IsSpawned)
            return;

        owningTeam.Value = PlayerTeam.None;
        protectionEndTime.Value = 0;

        isSecuring = false;
        pendingDepositTeam = PlayerTeam.None;

        Debug.Log(
            $"TREASURE OWNERSHIP RESET | {gameObject.name}"
        );
    }

}