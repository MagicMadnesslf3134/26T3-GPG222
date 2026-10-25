using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class TeamScoreManager : NetworkBehaviour
{
    public static TeamScoreManager Instance { get; private set; }

    private readonly NetworkVariable<int> blueScore =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<int> greenScore =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<int> redScore =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<int> yellowScore =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int BlueScore => blueScore.Value;
    public int GreenScore => greenScore.Value;
    public int RedScore => redScore.Value;
    public int YellowScore => yellowScore.Value;

    // Establishes the shared scoring manager.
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

    // Resets scores when the server starts the network session.
    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        blueScore.Value = 0;
        greenScore.Value = 0;
        redScore.Value = 0;
        yellowScore.Value = 0;

        Debug.Log("TeamScoreManager spawned and scores reset.");
    }

    // Returns the score belonging to the specified team.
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

    // Transfers treasure points only during an active match.
    public bool TransferTreasureScore(
        PlayerTeam previousOwner,
        PlayerTeam newOwner,
        int value)
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
            return false;

        if (!IsServer ||
            !IsSpawned ||
            newOwner == PlayerTeam.None ||
            value <= 0 ||
            previousOwner == newOwner)
            return false;

        if (previousOwner != PlayerTeam.None)
            ChangeScore(previousOwner, -value);

        ChangeScore(newOwner, value);

        Debug.Log(
            $"SCORE TRANSFERRED | " +
            $"Previous: {previousOwner} | " +
            $"New: {newOwner} | " +
            $"Value: {value}"
        );

        return true;
    }

    // Adjusts the specified team's score without allowing negative values.
    private void ChangeScore(PlayerTeam team, int amount)
    {
        switch (team)
        {
            case PlayerTeam.Blue:
                blueScore.Value =
                    Mathf.Max(0, blueScore.Value + amount);
                break;

            case PlayerTeam.Green:
                greenScore.Value =
                    Mathf.Max(0, greenScore.Value + amount);
                break;

            case PlayerTeam.Red:
                redScore.Value =
                    Mathf.Max(0, redScore.Value + amount);
                break;

            case PlayerTeam.Yellow:
                yellowScore.Value =
                    Mathf.Max(0, yellowScore.Value + amount);
                break;
        }
    }

    // Clears the singleton reference when the manager is destroyed.
    public override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        base.OnDestroy();
    }


    // Resets every team's score before a new match.
    public void ResetScores()
    {
        if (!IsServer || !IsSpawned)
            return;

        blueScore.Value = 0;
        greenScore.Value = 0;
        redScore.Value = 0;
        yellowScore.Value = 0;

        Debug.Log("All team scores reset.");
    }

}