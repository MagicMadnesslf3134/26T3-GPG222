using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(TreasureModel))]
[RequireComponent(typeof(TreasurePhysicsService))]
[RequireComponent(typeof(NetworkObject))]
public class NetworkTreasure : NetworkBehaviour
{
    private TreasureModel treasureModel;
    private TreasurePhysicsService physicsService;

    private NetworkPlayer currentCarrier;

    public TreasureModel Model => treasureModel;

    // Retrieves the treasure components required for networked carrying.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
        physicsService = GetComponent<TreasurePhysicsService>();
    }

    // Assigns the treasure to a player and establishes its physical carrying connection.
    public bool TryGrab(NetworkPlayer player)
    {
        if (!IsServer || player == null || !player.IsSpawned)
            return false;

        if (treasureModel.IsCarried || player.IsCarryingTreasure)
            return false;

        PlayerIdentityModel identity =
            player.GetComponent<PlayerIdentityModel>();

        Rigidbody anchor = player.CarryAnchorRigidbody;

        if (identity == null ||
            identity.Team == PlayerTeam.None ||
            anchor == null)
            return false;

        currentCarrier = player;

        physicsService.Attach(anchor, treasureModel.Weight);

        treasureModel.SetCarrier(
            player.OwnerClientId,
            identity.Team
        );

        player.SetCarriedTreasure(this);

        return true;
    }

    // Releases the treasure and clears its carrying information on the server.
    public void Release()
    {
        if (!IsServer || !treasureModel.IsCarried)
            return;

        NetworkPlayer previousCarrier = currentCarrier;

        physicsService.Detach();
        currentCarrier = null;

        treasureModel.ClearCarrier();

        if (previousCarrier != null)
            previousCarrier.ClearCarriedTreasure(this);
    }

    // Releases the treasure if its carrying player disconnects or despawns.
    public override void OnNetworkDespawn()
    {
        if (IsServer && treasureModel.IsCarried)
            Release();
    }
}