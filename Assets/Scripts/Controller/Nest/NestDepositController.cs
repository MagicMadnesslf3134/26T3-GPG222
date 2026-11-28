using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(BoxCollider))]
public class NestDepositController : MonoBehaviour
{
    [Header("Nest References")]
    [SerializeField] private NestModel nestModel;

    private BoxCollider depositZone;

    // Retrieves and validates the nest's deposit trigger.
    private void Awake()
    {
        depositZone = GetComponent<BoxCollider>();

        if (nestModel == null)
            nestModel = GetComponentInParent<NestModel>();

        if (!depositZone.isTrigger)
        {
            Debug.LogWarning(
                "Nest deposit collider must be a trigger."
            );
        }
    }

    // Processes objects entering the deposit zone.
    private void OnTriggerEnter(Collider other)
    {
        ProcessTriggerObject(other);
    }

    // Processes objects remaining inside the deposit zone.
    private void OnTriggerStay(Collider other)
    {
        ProcessTriggerObject(other);
    }

    // Validates gameplay state before processing a deposit.
    private void ProcessTriggerObject(Collider other)
    {
        NetworkManager networkManager =
            NetworkManager.Singleton;

        MatchManager match = MatchManager.Instance;

        if (networkManager == null ||
            !networkManager.IsServer ||
            match == null ||
            !match.IsPlaying ||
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

    // Breaks opposing connections when a carrier enters their own nest.
    private void ProcessCarrier(NetworkPlayer player)
    {
        if (!player.IsSpawned ||
            !player.IsCarryingTreasure)
            return;

        PlayerIdentityModel identity =
            player.GetComponent<PlayerIdentityModel>();

        if (identity == null ||
            identity.Team != nestModel.Team)
            return;

        NetworkTreasure treasure =
            player.CarriedTreasure;

        if (treasure == null || !treasure.IsSpawned)
            return;

        if (!treasure.Model.HasCarrier(player.OwnerClientId))
            return;

        treasure.ReleaseOpposingCarriers(nestModel.Team);

        if (IsTreasureInsideZone(treasure))
            ProcessTreasure(treasure);
    }

    // Releases eligible treasures inside their team's deposit zone.
    private void ProcessTreasure(NetworkTreasure treasure)
    {
        if (!treasure.IsSpawned ||
            !IsTreasureInsideZone(treasure))
            return;

        TreasureModel model = treasure.Model;

        if (!model.IsCarried || model.IsContested)
            return;

        if (model.CarrierTeam != nestModel.Team)
            return;

        if (!treasure.Ownership.BeginDeposit(nestModel.Team))
            return;

        Debug.Log(
            $"TREASURE DEPOSIT STARTED | " +
            $"Team: {nestModel.Team} | " +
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

    // Determines whether the treasure overlaps the deposit zone.
    private bool IsTreasureInsideZone(NetworkTreasure treasure)
    {
        Collider treasureCollider =
            treasure.GetComponent<Collider>();

        if (treasureCollider == null || depositZone == null)
            return false;

        return depositZone.bounds.Intersects(
            treasureCollider.bounds
        );
    }
}