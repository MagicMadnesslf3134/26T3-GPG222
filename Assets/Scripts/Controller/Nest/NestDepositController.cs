using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(BoxCollider))]
public class NestDepositController : MonoBehaviour
{
    [Header("Nest References")]
    [SerializeField] private NestModel nestModel;

    private BoxCollider depositZone;

    // Retrieves the nest identity and its deposit trigger.
    private void Awake()
    {
        if (nestModel == null)
            nestModel = GetComponentInParent<NestModel>();

        depositZone = GetComponent<BoxCollider>();

        if (!depositZone.isTrigger)
            Debug.LogError($"{name}: DepositZone must be a trigger.");
    }

    // Detects players and treasure entering the deposit zone.
    private void OnTriggerEnter(Collider other)
    {
        ProcessTriggerObject(other);
    }

    // Continues checking objects while they remain inside the deposit zone.
    private void OnTriggerStay(Collider other)
    {
        ProcessTriggerObject(other);
    }

    // Routes trigger interactions to the appropriate deposit logic.
    private void ProcessTriggerObject(Collider other)
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer ||
            nestModel == null ||
            nestModel.Team == PlayerTeam.None)
            return;

        NetworkPlayer player =
            other.GetComponentInParent<NetworkPlayer>();

        if (player != null)
        {
            ProcessCarrier(player);
            return;
        }

        NetworkTreasure treasure =
            other.GetComponentInParent<NetworkTreasure>();

        if (treasure != null)
            ProcessTreasure(treasure);
    }

    // Disconnects opponents when a player enters their own nest.
    private void ProcessCarrier(NetworkPlayer player)
    {
        if (!player.IsSpawned || !player.IsCarryingTreasure)
            return;

        PlayerIdentityModel identity =
            player.GetComponent<PlayerIdentityModel>();

        if (identity == null || identity.Team != nestModel.Team)
            return;

        NetworkTreasure treasure = player.CarriedTreasure;

        if (treasure == null || !treasure.IsSpawned)
            return;

        if (!treasure.Model.HasCarrier(player.OwnerClientId))
            return;

        treasure.ReleaseOpposingCarriers(nestModel.Team);

        // The player may enter before the treasure collider receives
        // its own trigger callback.
        if (IsTreasureInsideZone(treasure))
            ProcessTreasure(treasure);
    }

    // Begins a deposit when a valid carried treasure enters its team's nest.
    private void ProcessTreasure(NetworkTreasure treasure)
    {
        if (!treasure.IsSpawned || !IsTreasureInsideZone(treasure))
            return;

        TreasureModel model = treasure.Model;

        if (model == null || !model.IsCarried || model.IsContested)
            return;

        if (model.PrimaryCarrierTeam != nestModel.Team)
            return;

        TreasureOwnershipModel ownership = treasure.Ownership;

        if (ownership == null || !ownership.BeginDeposit(nestModel.Team))
            return;

        Debug.Log(
            $"DEPOSIT STARTED | Nest: {nestModel.Team} | " +
            $"Treasure: {treasure.name}"
        );

        treasure.Release();

        Rigidbody body = treasure.GetComponent<Rigidbody>();

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    // Checks whether the treasure's collider overlaps the nest deposit volume.
    private bool IsTreasureInsideZone(NetworkTreasure treasure)
    {
        if (treasure == null || depositZone == null)
            return false;

        Collider treasureCollider = treasure.GetComponent<Collider>();

        if (treasureCollider == null)
            return false;

        Bounds zoneBounds = depositZone.bounds;
        Bounds treasureBounds = treasureCollider.bounds;

        return zoneBounds.Intersects(treasureBounds);
    }
}