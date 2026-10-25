using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputController : MonoBehaviour
{
    private Vector2 movementInput;
    private Vector2 lookInput;

    public Vector2 MovementInput => movementInput;

    // Returns the accumulated mouse movement and clears it.
    public Vector2 ConsumeLookInput()
    {
        Vector2 result = lookInput;
        lookInput = Vector2.zero;
        return result;
    }

    // Reads player input only while the match is active.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null || !match.IsPlaying)
        {
            movementInput = Vector2.zero;
            lookInput = Vector2.zero;
            return;
        }

        ReadMovement();
        ReadLook();
    }

    // Reads WASD movement input from the keyboard.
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

    // Reads mouse movement for the player's camera.
    private void ReadLook()
    {
        if (Mouse.current == null)
            return;

        lookInput += Mouse.current.delta.ReadValue();
    }

    // Clears any stored input when the controller is disabled.
    private void OnDisable()
    {
        movementInput = Vector2.zero;
        lookInput = Vector2.zero;
    }
}