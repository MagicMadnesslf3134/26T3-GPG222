using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerModel))]
public class PlayerMovementService : MonoBehaviour
{
    private CharacterController characterController;
    private PlayerModel playerModel;

    private float verticalVelocity;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        playerModel = GetComponent<PlayerModel>();
    }

    public void Move(Vector2 input, float deltaTime)
    {
        Vector2 movementInput =
            Vector2.ClampMagnitude(input, 1f);

        Vector3 direction =
            transform.right * movementInput.x +
            transform.forward * movementInput.y;

        if (characterController.isGrounded &&
            verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        verticalVelocity +=
            playerModel.Gravity * deltaTime;

        Vector3 velocity =
            direction * playerModel.CurrentMoveSpeed;

        velocity.y = verticalVelocity;

        characterController.Move(velocity * deltaTime);
    }
}
