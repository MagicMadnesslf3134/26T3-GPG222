using UnityEngine;

[RequireComponent(typeof(PlayerIdentityModel))]
public class PlayerIdentityView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Renderer playerRenderer;

    [Header("Team Colours")]
    [SerializeField] private Color blueColour =
        new Color(0.05f, 0.1f, 0.7f);

    [SerializeField] private Color greenColour = Color.green;
    [SerializeField] private Color redColour = Color.red;
    [SerializeField] private Color yellowColour = Color.yellow;

    private PlayerIdentityModel identityModel;
    private MaterialPropertyBlock propertyBlock;

    // Retrieves the player's identity and prepares the material properties for visual updates.
    private void Awake()
    {
        identityModel = GetComponent<PlayerIdentityModel>();
        propertyBlock = new MaterialPropertyBlock();
    }

    // Begins listening for identity changes and updates the player's appearance.
    private void OnEnable()
    {
        identityModel.IdentityChanged += UpdateAppearance;
        UpdateAppearance();
    }

    // Stops listening for identity changes when the view is disabled.
    private void OnDisable()
    {
        identityModel.IdentityChanged -= UpdateAppearance;
    }

    // Applies the colour associated with the player's assigned team.
    private void UpdateAppearance()
    {
        if (playerRenderer == null)
            return;

        Color teamColour = GetTeamColour(identityModel.Team);

        playerRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_BaseColor", teamColour);
        playerRenderer.SetPropertyBlock(propertyBlock);
    }

    // Returns the corresponding colour for the player's team.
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