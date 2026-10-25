using System;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
public class MatchManager : NetworkBehaviour
{
    public static MatchManager Instance { get; private set; }

    [Header("Match Settings")]
    [SerializeField] private float matchDuration = 210f;

    [Header("Scene References")]
    [SerializeField] private NetworkPlayerSpawner playerSpawner;

    private readonly NetworkVariable<MatchState> matchState =
        new NetworkVariable<MatchState>(
            MatchState.Waiting,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<int> requiredPlayers =
        new NetworkVariable<int>(
            2,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<int> readyPlayers =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<double> matchEndTime =
        new NetworkVariable<double>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<PlayerTeam> winningTeam =
        new NetworkVariable<PlayerTeam>(
            PlayerTeam.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<bool> isTie =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public MatchState CurrentState => matchState.Value;
    public int RequiredPlayers => requiredPlayers.Value;
    public int ReadyPlayers => readyPlayers.Value;
    public float MatchDuration => matchDuration;
    public PlayerTeam WinningTeam => winningTeam.Value;
    public bool IsTie => isTie.Value;

    public bool IsPlaying =>
        IsSpawned && CurrentState == MatchState.Playing;

    public float TimeRemaining
    {
        get
        {
            if (!IsSpawned || NetworkManager == null ||
                CurrentState != MatchState.Playing)
                return 0f;

            return Mathf.Max(
                0f,
                (float)(matchEndTime.Value -
                NetworkManager.ServerTime.Time)
            );
        }
    }

    public event Action<MatchState> MatchStateChanged;

    // Establishes the singleton and locates the player spawner.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("Multiple MatchManagers exist.");
            enabled = false;
            return;
        }

        Instance = this;

        if (playerSpawner == null)
            playerSpawner =
                FindFirstObjectByType<NetworkPlayerSpawner>();
    }

    // Initialises networked match data.
    public override void OnNetworkSpawn()
    {
        matchState.OnValueChanged += OnMatchStateChanged;

        if (IsServer)
        {
            matchState.Value = MatchState.Waiting;
            matchEndTime.Value = 0;
            readyPlayers.Value = 0;
            winningTeam.Value = PlayerTeam.None;
            isTie.Value = false;
        }

        MatchStateChanged?.Invoke(matchState.Value);
    }

    // Monitors lobby readiness and match expiration.
    private void Update()
    {
        if (!IsSpawned || !IsServer)
            return;

        if (matchState.Value == MatchState.Waiting)
        {
            UpdateLobby();
            return;
        }

        if (matchState.Value == MatchState.Playing &&
            NetworkManager.ServerTime.Time >= matchEndTime.Value)
        {
            FinishMatch();
        }
    }

    // Configures the player count selected by the host.
    public void ConfigureRequiredPlayers(int count)
    {
        if (!IsServer || !IsSpawned ||
            matchState.Value != MatchState.Waiting)
            return;

        requiredPlayers.Value = Mathf.Clamp(count, 2, 4);
    }

    // Updates player readiness and starts a full lobby.
    private void UpdateLobby()
    {
        if (playerSpawner == null)
            return;

        readyPlayers.Value = playerSpawner.ReadyPlayerCount;

        if (readyPlayers.Value == requiredPlayers.Value)
            StartMatch();
    }

    // Starts a new timed match.
    public void StartMatch()
    {
        if (!IsServer || !IsSpawned ||
            matchState.Value != MatchState.Waiting ||
            readyPlayers.Value != requiredPlayers.Value)
            return;

        winningTeam.Value = PlayerTeam.None;
        isTie.Value = false;

        matchEndTime.Value =
            NetworkManager.ServerTime.Time + matchDuration;

        matchState.Value = MatchState.Playing;

        Debug.Log("MATCH STARTED");
    }

    // Finishes gameplay and determines the final results.
    private void FinishMatch()
    {
        if (!IsServer || matchState.Value != MatchState.Playing)
            return;

        matchEndTime.Value = NetworkManager.ServerTime.Time;
        matchState.Value = MatchState.Finished;

        CalculateWinner();
        ReleaseAllTreasure();

        Debug.Log("MATCH FINISHED");
    }

    // Calculates the winner using scores from participating teams.
    private void CalculateWinner()
    {
        TeamScoreManager scores = TeamScoreManager.Instance;

        if (scores == null)
            return;

        int highestScore = int.MinValue;
        int teamsAtHighestScore = 0;
        PlayerTeam highestTeam = PlayerTeam.None;

        PlayerTeam[] teams =
        {
            PlayerTeam.Blue,
            PlayerTeam.Green,
            PlayerTeam.Red,
            PlayerTeam.Yellow
        };

        int participatingTeams =
            Mathf.Clamp(requiredPlayers.Value, 2, 4);

        for (int i = 0; i < participatingTeams; i++)
        {
            int score = scores.GetScore(teams[i]);

            if (score > highestScore)
            {
                highestScore = score;
                highestTeam = teams[i];
                teamsAtHighestScore = 1;
            }
            else if (score == highestScore)
            {
                teamsAtHighestScore++;
            }
        }

        isTie.Value = teamsAtHighestScore > 1;
        winningTeam.Value =
            isTie.Value ? PlayerTeam.None : highestTeam;
    }

    // Disconnects all carrying joints at the end of the match.
    private void ReleaseAllTreasure()
    {
        NetworkTreasure[] treasures =
            FindObjectsByType<NetworkTreasure>(
                FindObjectsSortMode.None
            );

        foreach (NetworkTreasure treasure in treasures)
        {
            if (treasure != null && treasure.IsSpawned)
                treasure.Release();
        }
    }

    
    // Resets gameplay systems before starting a new match.
    public void RestartMatch()
    {
        if (!IsServer || !IsSpawned ||
            matchState.Value != MatchState.Finished)
            return;

        if (playerSpawner == null ||
            playerSpawner.ReadyPlayerCount != requiredPlayers.Value)
            return;

        TeamScoreManager scores = TeamScoreManager.Instance;

        if (scores == null || !scores.IsSpawned)
            return;

        NetworkTreasure[] treasures =
            FindObjectsByType<NetworkTreasure>(
                FindObjectsSortMode.None
            );

        foreach (NetworkTreasure treasure in treasures)
        {
            if (treasure != null && treasure.IsSpawned)
                treasure.ResetTreasure();
        }

        playerSpawner.ResetPlayerPositions();

        PlayerBoostService[] boosts =
            FindObjectsByType<PlayerBoostService>(
                FindObjectsSortMode.None
            );

        foreach (PlayerBoostService boost in boosts)
        {
            if (boost != null && boost.IsSpawned)
                boost.ResetBoost();
        }

        scores.ResetScores();

        winningTeam.Value = PlayerTeam.None;
        isTie.Value = false;

        matchEndTime.Value =
            NetworkManager.ServerTime.Time + matchDuration;

        matchState.Value = MatchState.Playing;

        Debug.Log(
            "MATCH RESTARTED | All gameplay systems reset."
        );
    }

    // Notifies views when the match state changes.
    private void OnMatchStateChanged(
        MatchState previous,
        MatchState current)
    {
        MatchStateChanged?.Invoke(current);
    }

    // Removes network state listeners on despawn.
    public override void OnNetworkDespawn()
    {
        matchState.OnValueChanged -= OnMatchStateChanged;
    }

    // Clears the singleton when destroyed.
    public override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        base.OnDestroy();
    }

    // Prevents invalid match duration settings.
    private void OnValidate()
    {
        matchDuration = Mathf.Max(1f, matchDuration);
    }
}