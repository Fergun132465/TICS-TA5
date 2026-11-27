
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
    private VRPlayerGate vrPlayerGate;
    private bool canInteract = true;

    private void Awake()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
        gameUI = FindAnyObjectByType<GameUI>();
        vrPlayerGate = FindAnyObjectByType<VRPlayerGate>();
    }

    private void Update()
    {
        if (!canInteract || (vrPlayerGate == null && PointerOverUI()))
        {
            CancelHold();
            currentInteractable = null;
            if (vrPlayerGate == null) gameUI?.SetInteractionPrompt(string.Empty);
            return;
        }

        if (vrPlayerGate != null)
            currentInteractable = vrPlayerGate.GetRightRayInteractable();
        else
            DetectInteractable();

        if (vrPlayerGate == null)
            gameUI?.SetInteractionPrompt(GetCurrentPrompt());
        if (holdingInteractable != null && holdingInteractable != currentInteractable)
            CancelHold();

        Mouse mouse = Mouse.current;
        bool interactPressed = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool interactHeld = mouse != null && mouse.leftButton.isPressed;
        bool interactReleased = mouse != null && mouse.leftButton.wasReleasedThisFrame;

        if (currentInteractable != null && currentInteractable.IsInteractable)
        {
            if (currentInteractable.RequiresHold)
            {
                if (interactPressed)
                {
                    CancelHold();
                    holdingInteractable = currentInteractable;
                    holdingInteractable.BeginHoldOnce();
                }
                if (interactHeld && holdingInteractable != null)
                    holdingInteractable.ContinueHoldOncePerFrame(Time.deltaTime);
                if (interactReleased)
                    CancelHold();
            }
            else if (interactPressed)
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
            currentInteractable.InteractOnce();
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
