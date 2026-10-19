using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(TreasureModel))]
public class TreasureView : MonoBehaviour
{
    [Header("Visual References")]
    [SerializeField] private LineRenderer carryLine;

    [Header("Team Colours")]
    [SerializeField] private Color blueColour =
        new Color(0.05f, 0.1f, 0.7f);

    [SerializeField] private Color greenColour = Color.green;
    [SerializeField] private Color redColour = Color.red;
    [SerializeField] private Color yellowColour = Color.yellow;

    private TreasureModel treasureModel;
    private Transform carrierAnchor;

    // Retrieves the treasure's networked carrying information.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
    }

    // Registers for carrying changes and prepares the line's initial visibility.
    private void OnEnable()
    {
        treasureModel.CarryStateChanged += UpdateCarryVisuals;

        if (carryLine != null)
            carryLine.enabled = false;
    }

    // Removes the carrying state listener when the treasure view is disabled.
    private void OnDisable()
    {
        treasureModel.CarryStateChanged -= UpdateCarryVisuals;
    }

    // Updates the line positions while the treasure is being carried.
    private void LateUpdate()
    {
        if (carryLine == null || !treasureModel.IsCarried)
            return;

        if (carrierAnchor == null)
            FindCarrierAnchor();

        if (carrierAnchor == null)
        {
            carryLine.enabled = false;
            return;
        }

        carryLine.enabled = true;

        carryLine.SetPosition(0, carrierAnchor.position);
        carryLine.SetPosition(1, transform.position);
    }

    // Updates the carrying line when the treasure changes ownership or is released.
    private void UpdateCarryVisuals()
    {
        carrierAnchor = null;

        if (carryLine == null)
            return;

        carryLine.enabled = false;

        if (!treasureModel.IsCarried)
            return;

        carryLine.startColor = GetTeamColour(treasureModel.CarrierTeam);
        carryLine.endColor = GetTeamColour(treasureModel.CarrierTeam);

        FindCarrierAnchor();
    }

    
    // Locates the carrying player's anchor among the network objects spawned on this instance.
    private void FindCarrierAnchor()
    {
        if (NetworkManager.Singleton == null ||
            NetworkManager.Singleton.SpawnManager == null)
            return;

        foreach (NetworkObject networkObject in
            NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (!networkObject.IsPlayerObject ||
                networkObject.OwnerClientId != treasureModel.CarrierClientId)
                continue;

            NetworkPlayer player =
                networkObject.GetComponent<NetworkPlayer>();

            if (player != null)
            {
                carrierAnchor = player.CarryAnchorTransform;
                return;
            }
        }
    }

    // Returns the team colour used to display the carrying connection.
    private Color GetTeamColour(PlayerTeam team)
    {
        switch (team)
        {
            case PlayerTeam.Blue:
                return blueColour;

            case PlayerTeam.Green:
                return greenColour;

            case PlayerTeam.Red:
                return redColour;

            case PlayerTeam.Yellow:
                return yellowColour;

            default:
                return Color.white;
        }
    }
}