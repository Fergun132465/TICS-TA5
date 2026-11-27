
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 3f;

    private Interactable currentInteractable;
    private Interactable holdingInteractable;
    private GameUI gameUI;
    private bool canInteract = true;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        gameUI = FindAnyObjectByType<GameUI>();
    }

    private void Update()
    {
        bool cursorLocked = Cursor.lockState == CursorLockMode.Locked;
        if (!canInteract || !cursorLocked || PointerOverUI())
        {
            CancelHold();
            currentInteractable = null;
            gameUI?.SetInteractionPrompt(string.Empty);
            return;
        }

        DetectInteractable();
        gameUI?.SetInteractionPrompt(GetCurrentPrompt());
        if (holdingInteractable != null && holdingInteractable != currentInteractable)
            CancelHold();

        Mouse mouse = Mouse.current;
        if (mouse != null && currentInteractable != null && currentInteractable.IsInteractable)
        {
            if (currentInteractable.RequiresHold)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    CancelHold();
                    holdingInteractable = currentInteractable;
                    holdingInteractable.BeginHold();
                }
                if (mouse.leftButton.isPressed && holdingInteractable != null)
                    holdingInteractable.ContinueHold(Time.deltaTime);
                if (mouse.leftButton.wasReleasedThisFrame)
                    CancelHold();
            }
            else if (mouse.leftButton.wasPressedThisFrame)
            {
                CancelHold();
                TryInteract();
            }
        }
    }

    private void DetectInteractable()
    {
        currentInteractable = null;

        if (playerCamera == null)
        {
            return;
        }

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        Debug.DrawRay(
            ray.origin,
            ray.direction * interactionDistance,
            Color.red
        );

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            interactionDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore))
        {
            currentInteractable =
                hit.collider.GetComponentInParent<Interactable>();
        }
    }

    private void TryInteract()
    {
        if (currentInteractable != null && currentInteractable.IsInteractable && !currentInteractable.RequiresHold)
        {
            currentInteractable.Interact();
        }
    }

    public string GetCurrentPrompt()
    {
        if (currentInteractable == null || !currentInteractable.IsInteractable)
        {
            return string.Empty;
        }

        return currentInteractable.GetInteractionPrompt();
    }

    public void SetInteractionEnabled(bool value)
    {
        canInteract = value;
        if (!value) CancelHold();
    }

    private bool PointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void CancelHold()
    {
        if (holdingInteractable == null) return;
        holdingInteractable.CancelHold();
        holdingInteractable = null;
    }
}
