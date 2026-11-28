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
        new NetworkVariable<MatchState>(MatchState.Waiting);

    private readonly NetworkVariable<int> requiredPlayers =
        new NetworkVariable<int>(2);

    private readonly NetworkVariable<int> readyPlayers =
        new NetworkVariable<int>(0);

    private readonly NetworkVariable<double> matchEndTime =
        new NetworkVariable<double>(0);

    private readonly NetworkVariable<PlayerTeam> winningTeam =
        new NetworkVariable<PlayerTeam>(PlayerTeam.None);

    private readonly NetworkVariable<bool> isTie =
        new NetworkVariable<bool>(false);

    private readonly NetworkVariable<double> pauseStartTime =
        new NetworkVariable<double>(0);

    private readonly NetworkVariable<double> totalPausedTime =
        new NetworkVariable<double>(0);

    public MatchState CurrentState => matchState.Value;
    public int RequiredPlayers => requiredPlayers.Value;
    public int ReadyPlayers => readyPlayers.Value;
    public float MatchDuration => matchDuration;
    public PlayerTeam WinningTeam => winningTeam.Value;
    public bool IsTie => isTie.Value;

    public bool IsPlaying =>
        IsSpawned && CurrentState == MatchState.Playing;

    public bool IsPaused =>
        IsSpawned && CurrentState == MatchState.Paused;

    public bool CanRestart =>
        IsSpawned &&
        ReadyPlayers >= 2 &&
        (CurrentState == MatchState.Finished || IsPaused);

    public double GameplayTime
    {
        get
        {
            if (!IsSpawned || NetworkManager == null)
                return 0;

            double currentTime = IsPaused
                ? pauseStartTime.Value
                : NetworkManager.ServerTime.Time;

            return currentTime - totalPausedTime.Value;
        }
    }

    public float TimeRemaining
    {
        get
        {
            if (!IsPlaying && !IsPaused)
                return 0f;

            return Mathf.Max(
                0f,
                (float)(matchEndTime.Value - GameplayTime)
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
        {
            playerSpawner =
                FindFirstObjectByType<NetworkPlayerSpawner>();
        }
    }

    // Initialises the networked match state.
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
            pauseStartTime.Value = 0;
            totalPausedTime.Value = 0;
        }

        MatchStateChanged?.Invoke(matchState.Value);
    }

    // Monitors connected players and match expiration.
    private void Update()
    {
        if (!IsSpawned || !IsServer || playerSpawner == null)
            return;

        readyPlayers.Value = playerSpawner.ReadyPlayerCount;

        if (CurrentState == MatchState.Waiting)
        {
            if (ReadyPlayers == RequiredPlayers)
                StartMatch();

            return;
        }

        if (IsPlaying || IsPaused)
        {
            if (ReadyPlayers < 2)
            {
                FinishMatch();
                return;
            }

            if (IsPlaying && TimeRemaining <= 0f)
                FinishMatch();
        }
    }

    // Configures the player count selected by the host.
    public void ConfigureRequiredPlayers(int count)
    {
        if (!IsServer || !IsSpawned ||
            CurrentState != MatchState.Waiting)
            return;

        requiredPlayers.Value = Mathf.Clamp(count, 2, 4);
    }

    // Starts a match once the required players have joined.
    public void StartMatch()
    {
        if (!IsServer || !IsSpawned ||
            CurrentState != MatchState.Waiting ||
            ReadyPlayers != RequiredPlayers)
            return;

        BeginMatch();
    }

    // Initialises the timer and begins active gameplay.
    private void BeginMatch()
    {
        winningTeam.Value = PlayerTeam.None;
        isTie.Value = false;

        pauseStartTime.Value = 0;
        totalPausedTime.Value = 0;

        matchEndTime.Value =
            NetworkManager.ServerTime.Time + matchDuration;

        matchState.Value = MatchState.Playing;

        Debug.Log("MATCH STARTED");
    }

    // Suspends gameplay and records when the pause began.
    public void PauseMatch()
    {
        if (!IsHost || !IsPlaying)
            return;

        pauseStartTime.Value =
            NetworkManager.ServerTime.Time;

        matchState.Value = MatchState.Paused;

        Debug.Log("MATCH PAUSED");
    }

    // Resumes gameplay without consuming the paused duration.
    public void ResumeMatch()
    {
        if (!IsHost || !IsPaused)
            return;

        totalPausedTime.Value +=
            NetworkManager.ServerTime.Time -
            pauseStartTime.Value;

        matchState.Value = MatchState.Playing;

        pauseStartTime.Value = 0;

        Debug.Log("MATCH RESUMED");
    }

    // Ends gameplay and calculates the final match results.
    private void FinishMatch()
    {
        if (!IsServer || (!IsPlaying && !IsPaused))
            return;

        CalculateWinner();

        matchState.Value = MatchState.Finished;
        matchEndTime.Value = 0;

        ReleaseAllTreasure();

        Debug.Log("MATCH FINISHED");
    }

    // Determines the winner using only connected teams.
    private void CalculateWinner()
    {
        TeamScoreManager scores = TeamScoreManager.Instance;

        winningTeam.Value = PlayerTeam.None;
        isTie.Value = false;

        if (scores == null || playerSpawner == null)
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

        foreach (PlayerTeam team in teams)
        {
            if (!playerSpawner.IsTeamActive(team))
                continue;

            int score = scores.GetScore(team);

            if (score > highestScore)
            {
                highestScore = score;
                highestTeam = team;
                teamsAtHighestScore = 1;
            }
            else if (score == highestScore)
            {
                teamsAtHighestScore++;
            }
        }

        isTie.Value = teamsAtHighestScore > 1;

        winningTeam.Value = isTie.Value
            ? PlayerTeam.None
            : highestTeam;
    }

    // Releases every remaining treasure connection.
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

    // Resets gameplay for the remaining connected players.
    public void RestartMatch()
    {
        if (!IsHost || !CanRestart || playerSpawner == null)
            return;

        if (playerSpawner.ReadyPlayerCount < 2)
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

        BeginMatch();

        Debug.Log("MATCH RESTARTED");
    }

    // Notifies presentation systems when the match state changes.
    private void OnMatchStateChanged(
        MatchState previous,
        MatchState current)
    {
        MatchStateChanged?.Invoke(current);
    }

    // Removes network state listeners when despawning.
    public override void OnNetworkDespawn()
    {
        matchState.OnValueChanged -= OnMatchStateChanged;
    }

    // Clears the singleton reference when destroyed.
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