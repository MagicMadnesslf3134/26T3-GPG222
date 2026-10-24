using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Collider))]
public class NestDepositController : MonoBehaviour
{
    [Header("Nest References")]
    [SerializeField] private NestModel nestModel;

    // Retrieves the nest identity and checks the deposit trigger.
    private void Awake()
    {
        if (nestModel == null)
            nestModel = GetComponentInParent<NestModel>();

        Collider zone = GetComponent<Collider>();

        if (zone != null && !zone.isTrigger)
            Debug.LogError($"{name}: DepositZone must be a trigger.");
    }

    // Processes carriers and treasure inside the deposit zone on the server.
    private void OnTriggerStay(Collider other)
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

    // Disconnects opponents when a carrier enters their own team's nest.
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
    }

    // Releases carried treasure once it enters the correct team's deposit zone.
    private void ProcessTreasure(NetworkTreasure treasure)
    {
        if (!treasure.IsSpawned)
            return;

        TreasureModel model = treasure.Model;

        if (model == null || !model.IsCarried)
            return;

        PlayerTeam depositingTeam = PlayerTeam.None;

        if (!model.IsContested)
        {
            depositingTeam = model.PrimaryCarrierTeam;
        }
        else
        {
            return;
        }

        if (depositingTeam != nestModel.Team)
            return;

        TreasureOwnershipModel ownership =
            treasure.GetComponent<TreasureOwnershipModel>();

        if (ownership == null || !ownership.BeginDeposit(nestModel.Team))
            return;

        treasure.Release();

        Rigidbody body = treasure.GetComponent<Rigidbody>();

        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}