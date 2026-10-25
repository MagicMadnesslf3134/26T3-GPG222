using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Collider))]
public class NestLandingSurface : MonoBehaviour
{
    [Header("Nest References")]
    [SerializeField] private NestModel nestModel;

    // Retrieves the team identity of the nest containing this surface.
    private void Awake()
    {
        if (nestModel == null)
            nestModel = GetComponentInParent<NestModel>();
    }

    // Completes a deposit when the treasure contacts its intended nest floor.
    private void OnCollisionStay(Collision collision)
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer ||
            nestModel == null)
            return;

        NetworkTreasure treasure =
            collision.collider.GetComponentInParent<NetworkTreasure>();

        if (treasure == null || !treasure.IsSpawned)
            return;

        TreasureOwnershipModel ownership =
        treasure.GetComponent<TreasureOwnershipModel>();

        if (ownership == null)
            {
                Debug.LogWarning("TreasureOwnershipModel is missing.");
                return;
            }

        Debug.Log(
        $"Landing check | Nest: {nestModel.Team} | " +
        $"Securing: {ownership.IsSecuring} | " +
        $"Pending team: {ownership.PendingDepositTeam} | " +
        $"Current owner: {ownership.OwningTeam}"
        );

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
            $"{nestModel.Team} secured treasure worth " +
            $"{ownership.ScoreValue} points."
        );
    }
}