using System;
using UnityEngine;
using Unity.Netcode;

public class TreasureModel : NetworkBehaviour
{
    public const ulong NoCarrier = ulong.MaxValue;

    [Header("Treasure Properties")]
    [SerializeField] private int treasureValue = 10;
    [SerializeField] private float treasureWeight = 1f;

    private readonly NetworkVariable<ulong> primaryCarrierClientId =
        new NetworkVariable<ulong>(
            NoCarrier,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<PlayerTeam> primaryCarrierTeam =
        new NetworkVariable<PlayerTeam>(
            PlayerTeam.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<ulong> secondaryCarrierClientId =
        new NetworkVariable<ulong>(
            NoCarrier,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<PlayerTeam> secondaryCarrierTeam =
        new NetworkVariable<PlayerTeam>(
            PlayerTeam.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int Value => treasureValue;
    public float Weight => treasureWeight;

    public ulong CarrierClientId => primaryCarrierClientId.Value;
    public PlayerTeam CarrierTeam => primaryCarrierTeam.Value;

    public ulong PrimaryCarrierClientId => primaryCarrierClientId.Value;
    public PlayerTeam PrimaryCarrierTeam => primaryCarrierTeam.Value;

    public ulong SecondaryCarrierClientId => secondaryCarrierClientId.Value;
    public PlayerTeam SecondaryCarrierTeam => secondaryCarrierTeam.Value;

    public bool IsCarried =>
        primaryCarrierClientId.Value != NoCarrier ||
        secondaryCarrierClientId.Value != NoCarrier;

    public bool IsContested =>
        primaryCarrierClientId.Value != NoCarrier &&
        secondaryCarrierClientId.Value != NoCarrier;

    public event Action CarryStateChanged;

    // Validates the treasure's configurable value and weight.
    private void OnValidate()
    {
        treasureValue = Mathf.Max(0, treasureValue);
        treasureWeight = Mathf.Max(0.1f, treasureWeight);
    }

    // Registers listeners for changes to either carrying connection.
    public override void OnNetworkSpawn()
    {
        primaryCarrierClientId.OnValueChanged += OnClientIdChanged;
        secondaryCarrierClientId.OnValueChanged += OnClientIdChanged;

        primaryCarrierTeam.OnValueChanged += OnTeamChanged;
        secondaryCarrierTeam.OnValueChanged += OnTeamChanged;

        CarryStateChanged?.Invoke();
    }

    // Removes carrying state listeners when the treasure despawns.
    public override void OnNetworkDespawn()
    {
        primaryCarrierClientId.OnValueChanged -= OnClientIdChanged;
        secondaryCarrierClientId.OnValueChanged -= OnClientIdChanged;

        primaryCarrierTeam.OnValueChanged -= OnTeamChanged;
        secondaryCarrierTeam.OnValueChanged -= OnTeamChanged;
    }

    // Checks whether a client is already connected to this treasure.
    public bool HasCarrier(ulong clientId)
    {
        return primaryCarrierClientId.Value == clientId ||
               secondaryCarrierClientId.Value == clientId;
    }

    // Adds a player to the first available carrying position.
    public bool AddCarrier(ulong clientId, PlayerTeam team)
    {
        if (!IsServer ||
            clientId == NoCarrier ||
            team == PlayerTeam.None ||
            HasCarrier(clientId))
            return false;

        if (primaryCarrierClientId.Value == NoCarrier)
        {
            primaryCarrierTeam.Value = team;
            primaryCarrierClientId.Value = clientId;

            return true;
        }

        if (secondaryCarrierClientId.Value == NoCarrier)
        {
            secondaryCarrierTeam.Value = team;
            secondaryCarrierClientId.Value = clientId;

            return true;
        }

        return false;
    }

    // Removes a carrier and promotes the secondary carrier when the primary leaves.
    public bool RemoveCarrier(ulong clientId)
    {
        if (!IsServer || clientId == NoCarrier)
            return false;

        if (primaryCarrierClientId.Value == clientId)
        {
            if (secondaryCarrierClientId.Value != NoCarrier)
            {
                ulong remainingClientId =
                    secondaryCarrierClientId.Value;

                PlayerTeam remainingTeam =
                    secondaryCarrierTeam.Value;

                primaryCarrierTeam.Value = remainingTeam;
                primaryCarrierClientId.Value = remainingClientId;

                secondaryCarrierClientId.Value = NoCarrier;
                secondaryCarrierTeam.Value = PlayerTeam.None;
            }
            else
            {
                primaryCarrierClientId.Value = NoCarrier;
                primaryCarrierTeam.Value = PlayerTeam.None;
            }

            return true;
        }

        if (secondaryCarrierClientId.Value == clientId)
        {
            secondaryCarrierClientId.Value = NoCarrier;
            secondaryCarrierTeam.Value = PlayerTeam.None;

            return true;
        }

        return false;
    }

    // Clears both carrying connections when the treasure is reset.
    public void ClearCarriers()
    {
        if (!IsServer)
            return;

        primaryCarrierClientId.Value = NoCarrier;
        secondaryCarrierClientId.Value = NoCarrier;

        primaryCarrierTeam.Value = PlayerTeam.None;
        secondaryCarrierTeam.Value = PlayerTeam.None;
    }

    // Notifies visual systems when either connected player's identity changes.
    private void OnClientIdChanged(ulong previous, ulong current)
    {
        CarryStateChanged?.Invoke();
    }

    // Notifies visual systems when either connected player's team changes.
    private void OnTeamChanged(PlayerTeam previous, PlayerTeam current)
    {
        CarryStateChanged?.Invoke();
    }
}