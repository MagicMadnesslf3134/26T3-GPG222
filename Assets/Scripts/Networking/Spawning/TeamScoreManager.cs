using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class TeamScoreManager : NetworkBehaviour
{
    public static TeamScoreManager Instance { get; private set; }

    private readonly NetworkVariable<int> blueScore = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> greenScore = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> redScore = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    private readonly NetworkVariable<int> yellowScore = new(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
    );

    public int BlueScore => blueScore.Value;
    public int GreenScore => greenScore.Value;
    public int RedScore => redScore.Value;
    public int YellowScore => yellowScore.Value;

    // Establishes the scene's shared scoring manager.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Multiple TeamScoreManagers exist.");
            enabled = false;
            return;
        }

        Instance = this;
    }

    // Resets scores when the server starts a network session.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        blueScore.Value = 0;
        greenScore.Value = 0;
        redScore.Value = 0;
        yellowScore.Value = 0;
    }

    // Returns the current score for the specified team.
    public int GetScore(PlayerTeam team)
    {
        switch (team)
        {
            case PlayerTeam.Blue:
                return BlueScore;

            case PlayerTeam.Green:
                return GreenScore;

            case PlayerTeam.Red:
                return RedScore;

            case PlayerTeam.Yellow:
                return YellowScore;

            default:
                return 0;
        }
    }

    // Transfers a treasure's value from its previous owner to its new owner.
    public bool TransferTreasureScore(
        PlayerTeam previousOwner,
        PlayerTeam newOwner,
        int value)
    {
        if (!IsServer ||
            !IsSpawned ||
            newOwner == PlayerTeam.None ||
            value <= 0 ||
            previousOwner == newOwner)
            return false;

        if (previousOwner != PlayerTeam.None)
            ChangeScore(previousOwner, -value);

        ChangeScore(newOwner, value);

        return true;
    }

    // Adjusts a team's score without allowing negative totals.
    private void ChangeScore(PlayerTeam team, int amount)
    {
        switch (team)
        {
            case PlayerTeam.Blue:
                blueScore.Value = Mathf.Max(0, blueScore.Value + amount);
                break;

            case PlayerTeam.Green:
                greenScore.Value = Mathf.Max(0, greenScore.Value + amount);
                break;

            case PlayerTeam.Red:
                redScore.Value = Mathf.Max(0, redScore.Value + amount);
                break;

            case PlayerTeam.Yellow:
                yellowScore.Value = Mathf.Max(0, yellowScore.Value + amount);
                break;
        }
    }

    // Clears the shared manager reference when the object is destroyed.
    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}