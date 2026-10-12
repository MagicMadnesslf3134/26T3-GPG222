
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovementService))]
[RequireComponent(typeof(PlayerView))]
public class PlayerInputController : MonoBehaviour
{
    private PlayerMovementService movementService;
    private PlayerView playerView;

    private void Awake()
    {
        movementService = GetComponent<PlayerMovementService>();
        playerView = GetComponent<PlayerView>();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleMovement();
        HandleLook();
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null)
            return;

        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed)
            input.y += 1f;

        if (Keyboard.current.sKey.isPressed)
            input.y -= 1f;

        if (Keyboard.current.aKey.isPressed)
            input.x -= 1f;

        if (Keyboard.current.dKey.isPressed)
            input.x += 1f;

        movementService.Move(input);
    }

    private void HandleLook()
    {
        if (Mouse.current == null)
            return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();

        transform.Rotate(
            Vector3.up *
            mouseDelta.x *
            playerView.MouseSensitivity
        );

        playerView.RotateCamera(mouseDelta.y);
    }

    private void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
