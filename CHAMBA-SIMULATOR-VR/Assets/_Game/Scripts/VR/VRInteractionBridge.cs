using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Routes XRI select events into the existing gameplay interaction classes.
/// </summary>
[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class VRInteractionBridge : MonoBehaviour
{
    private XRSimpleInteractable xrInteractable;
    private Interactable gameplayInteractable;
    private bool interactionEnabled = true;
    private bool holding;

    private void Awake()
    {
        xrInteractable = GetComponent<XRSimpleInteractable>();
        gameplayInteractable = GetComponent<Interactable>();
    }

    private void OnEnable()
    {
        if (xrInteractable == null) xrInteractable = GetComponent<XRSimpleInteractable>();
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.AddListener(OnSelectEntered);
            xrInteractable.selectExited.AddListener(OnSelectExited);
        }
    }

    private void OnDisable()
    {
        if (xrInteractable != null)
        {
            xrInteractable.selectEntered.RemoveListener(OnSelectEntered);
            xrInteractable.selectExited.RemoveListener(OnSelectExited);
        }
        CancelHold();
    }

    private void Update()
    {
        if (!holding) return;
        if (!CanInteract())
        {
            CancelHold();
            return;
        }

        gameplayInteractable.ContinueHoldOncePerFrame(Time.deltaTime);
    }

    public void SetInteractionEnabled(bool value)
    {
        interactionEnabled = value;
        if (!value) CancelHold();
    }

    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        if (!CanInteract()) return;
        if (gameplayInteractable.RequiresHold)
        {
            holding = true;
            gameplayInteractable.BeginHoldOnce();
        }
        else
        {
            gameplayInteractable.InteractOnce();
        }
    }

    private void OnSelectExited(SelectExitEventArgs args)
    {
        CancelHold();
    }

    private bool CanInteract()
    {
        return interactionEnabled && gameplayInteractable != null && gameplayInteractable.IsInteractable;
    }

    private void CancelHold()
    {
        if (!holding) return;
        holding = false;
        gameplayInteractable?.CancelHold();
    }
}
