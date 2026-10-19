using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerModel))]
public class PlayerMovementService : MonoBehaviour
{
    [Header("Carrying Movement")]
    [SerializeField] private float speedReductionPerWeight = 0.05f;
    [SerializeField] private float minimumSpeedMultiplier = 0.35f;

    private float currentCarryingWeight;

    private CharacterController characterController;
    private PlayerModel playerModel;

    private float verticalVelocity;

    // Retrieves the components required to manage player movement and gravity.
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerModel = GetComponent<PlayerModel>();
    }

    // Moves the player while accounting for gravity and the weight of any carried treasure.
    public void Move(Vector2 input, float deltaTime)
    {
        Vector2 movementInput =
            Vector2.ClampMagnitude(input, 1f);

        Vector3 direction =
            transform.right * movementInput.x +
            transform.forward * movementInput.y;

        float carryingMultiplier = Mathf.Max(
            minimumSpeedMultiplier,
            1f - currentCarryingWeight * speedReductionPerWeight
        );

        float adjustedMoveSpeed =
            playerModel.CurrentMoveSpeed * carryingMultiplier;

        if (characterController.isGrounded &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity +=
            playerModel.Gravity * deltaTime;

        Vector3 velocity =
            direction * adjustedMoveSpeed;

        velocity.y = verticalVelocity;

        characterController.Move(velocity * deltaTime);
    }

    // Updates the carried weight used to calculate the player's movement speed.
    public void SetCarryingWeight(float weight)
    {
        currentCarryingWeight = Mathf.Max(0f, weight);
    }
}