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

    public int ScoreValue =>
        treasureModel != null ? treasureModel.Value : 0;

    public PlayerTeam OwningTeam => owningTeam.Value;

    public bool IsSecuring => isSecuring;

    public PlayerTeam PendingDepositTeam =>
        pendingDepositTeam;

    public bool IsProtected =>
        ProtectionTimeRemaining > 0f;

    public float ProtectionTimeRemaining
    {
        get
        {
            MatchManager match = MatchManager.Instance;

            if (!IsSpawned ||
                match == null ||
                !match.IsSpawned ||
                protectionEndTime.Value <= 0)
                return 0f;

            return Mathf.Max(
                0f,
                (float)(
                    protectionEndTime.Value -
                    match.GameplayTime
                )
            );
        }
    }

    // Retrieves the associated treasure model.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
    }

    // Initialises server-authoritative ownership information.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        owningTeam.Value = PlayerTeam.None;
        protectionEndTime.Value = 0;

        isSecuring = false;
        pendingDepositTeam = PlayerTeam.None;
        lastDisplayedSecond = -1;
    }

    // Begins securing a treasure for the depositing team.
    public bool BeginDeposit(PlayerTeam team)
    {
        MatchManager match = MatchManager.Instance;

        if (!IsServer ||
            !IsSpawned ||
            match == null ||
            !match.IsPlaying ||
            isSecuring ||
            team == PlayerTeam.None)
            return false;

        isSecuring = true;
        pendingDepositTeam = team;

        return true;
    }

    // Completes ownership transfer and starts deposit protection.
    public void CompleteDeposit()
    {
        MatchManager match = MatchManager.Instance;

        if (!IsServer ||
            !IsSpawned ||
            match == null ||
            !match.IsPlaying ||
            !isSecuring ||
            pendingDepositTeam == PlayerTeam.None)
            return;

        owningTeam.Value = pendingDepositTeam;

        protectionEndTime.Value =
            match.GameplayTime + protectionDuration;

        Debug.Log(
            $"PROTECTION STARTED | " +
            $"Owner: {owningTeam.Value} | " +
            $"Protected: {IsProtected} | " +
            $"Duration: {protectionDuration} seconds"
        );

        isSecuring = false;
        pendingDepositTeam = PlayerTeam.None;
        lastDisplayedSecond = -1;
    }

    // Determines whether the specified team can collect the treasure.
    public bool CanBeGrabbedBy(PlayerTeam team)
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return false;

        if (team == PlayerTeam.None)
            return false;

        if (isSecuring || IsProtected)
            return false;

        return true;
    }

    // Ensures the protection duration cannot be negative.
    private void OnValidate()
    {
        protectionDuration =
            Mathf.Max(0f, protectionDuration);
    }

    // Reports protection countdown changes during active gameplay.
    private void Update()
    {
        if (!IsSpawned || !IsServer)
            return;

        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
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

    // Clears ownership and protection for a new match.
    public void ResetOwnership()
    {
        if (!IsServer || !IsSpawned)
            return;

        owningTeam.Value = PlayerTeam.None;
        protectionEndTime.Value = 0;

        isSecuring = false;
        pendingDepositTeam = PlayerTeam.None;
        lastDisplayedSecond = -1;

        Debug.Log(
            $"TREASURE OWNERSHIP RESET | {gameObject.name}"
        );
    }
}