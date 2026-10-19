using System;
using UnityEngine;
using Unity.Netcode;

public class TreasureModel : NetworkBehaviour
{
    public const ulong NoCarrier = ulong.MaxValue;

    [Header("Treasure Properties")]
    [SerializeField] private int treasureValue = 10;
    [SerializeField] private float treasureWeight = 1f;

    private readonly NetworkVariable<ulong> carrierClientId =
        new NetworkVariable<ulong>(
            NoCarrier,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<PlayerTeam> carrierTeam =
        new NetworkVariable<PlayerTeam>(
            PlayerTeam.None,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public int Value => treasureValue;
    public float Weight => treasureWeight;
    public ulong CarrierClientId => carrierClientId.Value;
    public PlayerTeam CarrierTeam => carrierTeam.Value;
    public bool IsCarried => carrierClientId.Value != NoCarrier;

    public event Action CarryStateChanged;

    // Validates the treasure's configurable value and weight.
    private void OnValidate()
    {
        treasureValue = Mathf.Max(0, treasureValue);
        treasureWeight = Mathf.Max(0.1f, treasureWeight);
    }

    // Registers listeners for changes to the treasure's networked carrying state.
    public override void OnNetworkSpawn()
    {
        carrierClientId.OnValueChanged += OnCarrierChanged;
        carrierTeam.OnValueChanged += OnTeamChanged;

        CarryStateChanged?.Invoke();
    }

    // Removes the carrying state listeners when the treasure leaves the network.
    public override void OnNetworkDespawn()
    {
        carrierClientId.OnValueChanged -= OnCarrierChanged;
        carrierTeam.OnValueChanged -= OnTeamChanged;
    }

    // Assigns the player and team currently carrying the treasure.
    public void SetCarrier(ulong clientId, PlayerTeam team)
    {
        if (!IsServer)
            return;

        carrierClientId.Value = clientId;
        carrierTeam.Value = team;
    }

    // Clears the carrying information when the treasure is released.
    public void ClearCarrier()
    {
        if (!IsServer)
            return;

        carrierClientId.Value = NoCarrier;
        carrierTeam.Value = PlayerTeam.None;
    }

    // Notifies the visual systems when the treasure's carrier changes.
    private void OnCarrierChanged(ulong previous, ulong current)
    {
        CarryStateChanged?.Invoke();
    }

    // Notifies the visual systems when the carrying player's team changes.
    private void OnTeamChanged(PlayerTeam previous, PlayerTeam current)
    {
        CarryStateChanged?.Invoke();
    }
}