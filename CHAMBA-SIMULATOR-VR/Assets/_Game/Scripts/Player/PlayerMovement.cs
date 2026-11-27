
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 3.5f;
    [SerializeField] private float runSpeed = 5.5f;

    [Header("Jump and Gravity")]
    [SerializeField] private float jumpHeight = 0.8f;
    [SerializeField] private float gravity = -9.81f;

    private CharacterController controller;
    private float verticalVelocity;

    private bool canMove = true;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Update()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        Keyboard keyboard = Keyboard.current;

        bool inputEnabled =
            canMove &&
            keyboard != null &&
            Cursor.lockState == CursorLockMode.Locked;

        Vector3 movement = Vector3.zero;
        float speed = walkSpeed;

        // Detectar contacto con el suelo
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        if (inputEnabled)
        {
            float horizontal = 0f;
            float vertical = 0f;

            // Movimiento WASD
            if (keyboard.wKey.isPressed) vertical += 1f;
            if (keyboard.sKey.isPressed) vertical -= 1f;
            if (keyboard.dKey.isPressed) horizontal += 1f;
            if (keyboard.aKey.isPressed) horizontal -= 1f;

            movement =
                transform.right * horizontal +
                transform.forward * vertical;

            movement = Vector3.ClampMagnitude(movement, 1f);

            // Correr con Shift
            if (keyboard.leftShiftKey.isPressed)
            {
                speed = runSpeed;
            }

            // Saltar con Espacio
            if (keyboard.spaceKey.wasPressedThisFrame &&
                controller.isGrounded)
            {
                verticalVelocity =
                    Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }

        // Aplicar gravedad
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = movement * speed;
        velocity.y = verticalVelocity;

        // Desplazar al jugador
        CollisionFlags collisions =
            controller.Move(velocity * Time.deltaTime);

        if ((collisions & CollisionFlags.Above) != 0 &&
            verticalVelocity > 0f)
        {
            verticalVelocity = 0f;
        }
    }

    public void SetMovementEnabled(bool value)
    {
        canMove = value;
    }
}
