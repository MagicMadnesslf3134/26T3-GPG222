using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(TreasureModel))]
public class TreasureView : MonoBehaviour
{
    [Header("Visual References")]
    [SerializeField] private LineRenderer carryLine;
    [SerializeField] private LineRenderer secondaryCarryLine;

    [Header("Team Colours")]
    [SerializeField] private Color blueColour =
        new Color(0.05f, 0.1f, 0.7f);

    [SerializeField] private Color greenColour = Color.green;
    [SerializeField] private Color redColour = Color.red;
    [SerializeField] private Color yellowColour = Color.yellow;

    private TreasureModel treasureModel;

    private Transform primaryCarrierAnchor;
    private Transform secondaryCarrierAnchor;

    // Retrieves the treasure's networked carrying information.
    private void Awake()
    {
        treasureModel = GetComponent<TreasureModel>();
    }

    // Registers for carrying changes and prepares both lines for display.
    private void OnEnable()
    {
        treasureModel.CarryStateChanged += UpdateCarryVisuals;

        ConfigureLine(carryLine);
        ConfigureLine(secondaryCarryLine);

        UpdateCarryVisuals();
    }

    // Removes the carrying state listener when the treasure view is disabled.
    private void OnDisable()
    {
        treasureModel.CarryStateChanged -= UpdateCarryVisuals;
    }

    // Updates both carrying lines to follow their respective players.
    private void LateUpdate()
    {
        UpdateLinePosition(
            carryLine,
            treasureModel.PrimaryCarrierClientId,
            ref primaryCarrierAnchor
        );

        UpdateLinePosition(
            secondaryCarryLine,
            treasureModel.SecondaryCarrierClientId,
            ref secondaryCarrierAnchor
        );
    }

    
    // Configures the carrying line's width, positions and visibility.
    private void ConfigureLine(LineRenderer line)
    {
        if (line == null)
            return;

        line.positionCount = 2;
        line.useWorldSpace = true;
        line.widthMultiplier = 0.05f;
        line.enabled = false;
    }


    // Refreshes the carrying lines when either player's connection changes.
    private void UpdateCarryVisuals()
    {
        primaryCarrierAnchor = null;
        secondaryCarrierAnchor = null;

        UpdateLineColour(
            carryLine,
            treasureModel.PrimaryCarrierTeam
        );

        UpdateLineColour(
            secondaryCarryLine,
            treasureModel.SecondaryCarrierTeam
        );

        if (carryLine != null)
            carryLine.enabled = false;

        if (secondaryCarryLine != null)
            secondaryCarryLine.enabled = false;
    }

    // Applies the connected player's team colour to the specified line.
    private void UpdateLineColour(LineRenderer line, PlayerTeam team)
    {
        if (line == null)
            return;

        Color colour = GetTeamColour(team);

        line.startColor = colour;
        line.endColor = colour;
    }

    // Positions a carrying line between its player anchor and the treasure.
    private void UpdateLinePosition(
        LineRenderer line,
        ulong clientId,
        ref Transform carrierAnchor)
    {
        if (line == null)
            return;

        if (clientId == TreasureModel.NoCarrier)
        {
            carrierAnchor = null;
            line.enabled = false;
            return;
        }

        if (carrierAnchor == null)
            carrierAnchor = FindCarrierAnchor(clientId);

        if (carrierAnchor == null)
        {
            line.enabled = false;
            return;
        }

        line.SetPosition(0, carrierAnchor.position);
        line.SetPosition(1, transform.position);

        line.enabled = true;
    }

    // Locates a specified player's carrying anchor among spawned network objects.
    private Transform FindCarrierAnchor(ulong clientId)
    {
        if (NetworkManager.Singleton == null ||
            NetworkManager.Singleton.SpawnManager == null)
            return null;

        foreach (NetworkObject networkObject in
            NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            if (!networkObject.IsPlayerObject ||
                networkObject.OwnerClientId != clientId)
                continue;

            NetworkPlayer player =
                networkObject.GetComponent<NetworkPlayer>();

            if (player != null)
                return player.CarryAnchorTransform;
        }

        return null;
    }

    // Returns the colour associated with the connected player's team.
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