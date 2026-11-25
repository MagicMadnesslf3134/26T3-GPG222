using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100)]
public class PlayerInputController : MonoBehaviour
{
    private Vector2 movementInput;
    private Vector2 lookInput;
    private bool boostInput;

    public Vector2 MovementInput => movementInput;

    // Returns accumulated mouse movement and clears the stored value.
    public Vector2 ConsumeLookInput()
    {
        Vector2 result = lookInput;
        lookInput = Vector2.zero;

        return result;
    }

    // Returns the stored boost request and clears it.
    public bool ConsumeBoostInput()
    {
        bool result = boostInput;
        boostInput = false;

        return result;
    }

    // Reads player input only during active and focused gameplay.
    private void Update()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null ||
            !match.IsPlaying ||
            !Application.isFocused)
        {
            ClearInput();
            return;
        }

        ReadMovement();
        ReadLook();
        ReadBoost();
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

    // Accumulates mouse movement for the player's look input.
    private void ReadLook()
    {
        if (Mouse.current == null)
            return;

        lookInput += Mouse.current.delta.ReadValue();
    }

    // Records whether the player has requested a boost.
    private void ReadBoost()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.leftShiftKey.wasPressedThisFrame)
            boostInput = true;
    }

    // Clears all stored movement, look and boost input.
    public void ClearInput()
    {
        movementInput = Vector2.zero;
        lookInput = Vector2.zero;
        boostInput = false;
    }

    // Clears stored input when the component is disabled.
    private void OnDisable()
    {
        ClearInput();
    }
}