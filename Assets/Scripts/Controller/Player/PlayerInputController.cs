using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputController : MonoBehaviour
{
    private Vector2 movementInput;
    private Vector2 lookInput;

    public Vector2 MovementInput => movementInput;

    public Vector2 ConsumeLookInput()
    {
        Vector2 result = lookInput;
        lookInput = Vector2.zero;
        return result;
    }

    private void Update()
    {
        ReadMovement();
        ReadLook();
    }

    private void ReadMovement()
    {
        movementInput = Vector2.zero;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.wKey.isPressed)
            movementInput.y += 1f;

        if (Keyboard.current.sKey.isPressed)
            movementInput.y -= 1f;

        if (Keyboard.current.aKey.isPressed)
            movementInput.x -= 1f;

        if (Keyboard.current.dKey.isPressed)
            movementInput.x += 1f;

        movementInput =
            Vector2.ClampMagnitude(movementInput, 1f);
    }

    private void ReadLook()
    {
        if (Mouse.current == null)
            return;

        lookInput += Mouse.current.delta.ReadValue();
    }

    private void OnDisable()
    {
        movementInput = Vector2.zero;
        lookInput = Vector2.zero;
    }
}