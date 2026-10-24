using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerModel))]
public class PlayerMovementService : MonoBehaviour
{
    [Header("Carrying Movement")]
    [SerializeField] private float speedReductionPerWeight = 0.05f;
    [SerializeField] private float minimumSpeedMultiplier = 0.35f;

    private CharacterController characterController;
    private PlayerModel playerModel;

    private float verticalVelocity;
    private float currentCarryingWeight;
    private float currentBoostMultiplier = 1f;

    // Retrieves the components required for player movement.
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerModel = GetComponent<PlayerModel>();
    }

    // Moves the player while accounting for gravity, treasure weight and movement boosts.
    public void Move(Vector2 input, float deltaTime)
    {
        Vector2 movementInput = Vector2.ClampMagnitude(input, 1f);

        Vector3 direction =
            transform.right * movementInput.x +
            transform.forward * movementInput.y;

        float carryingMultiplier = Mathf.Max(
            minimumSpeedMultiplier,
            1f - currentCarryingWeight * speedReductionPerWeight
        );

        float adjustedMoveSpeed =
            playerModel.CurrentMoveSpeed *
            carryingMultiplier *
            currentBoostMultiplier;

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity += playerModel.Gravity * deltaTime;

        Vector3 velocity = direction * adjustedMoveSpeed;
        velocity.y = verticalVelocity;

        characterController.Move(velocity * deltaTime);
    }

    // Updates the carried treasure's weight to adjust player movement speed.
    public void SetCarryingWeight(float weight)
    {
        currentCarryingWeight = Mathf.Max(0f, weight);
    }

    // Applies or removes the temporary movement speed multiplier.
    public void SetBoostMultiplier(float multiplier)
    {
        currentBoostMultiplier = Mathf.Max(1f, multiplier);
    }
}