using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerModel))]
public class PlayerMovementService : MonoBehaviour
{
    private CharacterController characterController;
    private PlayerModel playerModel;

    private float verticalVelocity;
    private float currentBoostMultiplier = 1f;

    // Retrieves the components required for player movement.
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerModel = GetComponent<PlayerModel>();
    }

    // Moves the player while accounting for gravity, treasure weight and boosts.
    public void Move(Vector2 input, float deltaTime)
    {
        Vector2 movementInput =
            Vector2.ClampMagnitude(input, 1f);

        Vector3 direction =
            transform.right * movementInput.x +
            transform.forward * movementInput.y;

        float carryingMultiplier = Mathf.Max(
            playerModel.MinimumSpeedMultiplier,
            1f - playerModel.CarriedWeight *
            playerModel.SpeedReductionPerWeight
        );

        float adjustedMoveSpeed =
            playerModel.BaseMoveSpeed *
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

    // Updates the player's carried weight through the player model.
    public void SetCarryingWeight(float weight)
    {
        playerModel.SetCarriedWeight(weight);
    }

    // Applies or removes the temporary movement speed multiplier.
    public void SetBoostMultiplier(float multiplier)
    {
        currentBoostMultiplier = Mathf.Max(1f, multiplier);
    }
}