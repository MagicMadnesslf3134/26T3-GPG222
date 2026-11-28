using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Collider))]
public class NestLandingSurface : MonoBehaviour
{
    [Header("Nest References")]
    [SerializeField] private NestModel nestModel;

    // Retrieves the associated nest model.
    private void Awake()
    {
        if (nestModel == null)
            nestModel = GetComponentInParent<NestModel>();
    }

    // Completes eligible treasure deposits during active gameplay.
    private void OnCollisionStay(Collision collision)
    {
        NetworkManager networkManager =
            NetworkManager.Singleton;

        MatchManager match = MatchManager.Instance;

        if (networkManager == null ||
            !networkManager.IsServer ||
            match == null ||
            !match.IsPlaying ||
            nestModel == null)
            return;

        NetworkTreasure treasure =
            collision.collider
                .GetComponentInParent<NetworkTreasure>();

        if (treasure == null || !treasure.IsSpawned)
            return;

        TreasureOwnershipModel ownership =
            treasure.GetComponent<TreasureOwnershipModel>();

        if (ownership == null)
        {
            Debug.LogWarning(
                "TreasureOwnershipModel is missing."
            );

            return;
        }

        if (!ownership.IsSecuring ||
            ownership.PendingDepositTeam != nestModel.Team)
            return;

        TeamScoreManager scores = TeamScoreManager.Instance;

        if (scores == null || !scores.IsSpawned)
            return;

        PlayerTeam previousOwner = ownership.OwningTeam;

        if (previousOwner != nestModel.Team)
        {
            bool transferred = scores.TransferTreasureScore(
                previousOwner,
                nestModel.Team,
                ownership.ScoreValue
            );

            if (!transferred)
                return;
        }

        ownership.CompleteDeposit();

        Debug.Log(
            $"TREASURE DEPOSIT COMPLETED | " +
            $"Team: {nestModel.Team} | " +
            $"Value: {ownership.ScoreValue}"
        );
    }
}