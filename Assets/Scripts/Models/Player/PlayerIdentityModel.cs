using System;
using Unity.Netcode;

public class PlayerIdentityModel : NetworkBehaviour
{
    private readonly NetworkVariable<int> playerNumber =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<PlayerTeam> playerTeam =
        new NetworkVariable<PlayerTeam>(
            PlayerTeam.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int PlayerNumber => playerNumber.Value;
    public PlayerTeam Team => playerTeam.Value;

    public event Action IdentityChanged;

    // Registers identity change listeners when the player spawns on the network.
    public override void OnNetworkSpawn()
    {
        playerNumber.OnValueChanged += OnNumberChanged;
        playerTeam.OnValueChanged += OnTeamChanged;

        IdentityChanged?.Invoke();
    }

    // Removes identity change listeners when the player leaves the network.
    public override void OnNetworkDespawn()
    {
        playerNumber.OnValueChanged -= OnNumberChanged;
        playerTeam.OnValueChanged -= OnTeamChanged;
    }

    // Assigns the player's number and team using server authority.
    public void AssignIdentity(int number, PlayerTeam team)
    {
        if (!IsServer)
            return;

        playerNumber.Value = number;
        playerTeam.Value = team;
    }

    // Notifies the visual systems when the player's number changes.
    private void OnNumberChanged(int previous, int current)
    {
        IdentityChanged?.Invoke();
    }

    // Notifies the visual systems when the player's team changes.
    private void OnTeamChanged(PlayerTeam previous, PlayerTeam current)
    {
        IdentityChanged?.Invoke();
    }
}