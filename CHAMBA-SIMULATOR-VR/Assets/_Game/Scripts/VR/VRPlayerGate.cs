using UnityEngine;

using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Pauses gameplay locomotion and world interactions while a modal UI is open.
/// Head and hand tracking stay active, so XR UI can still be used.
/// </summary>
public sealed class VRPlayerGate : MonoBehaviour
{
    private LocomotionProvider[] locomotionProviders;
    private VRInteractionBridge[] interactionBridges;
    private XRRayInteractor[] rayInteractors;
    private GameUI gameUI;
    private bool movementEnabled = true;
    private bool interactionEnabled = true;

    private void Awake()
    {
        locomotionProviders = GetComponentsInChildren<LocomotionProvider>(true);
        interactionBridges = FindObjectsByType<VRInteractionBridge>();
        rayInteractors = GetComponentsInChildren<XRRayInteractor>(true);
        gameUI = FindAnyObjectByType<GameUI>();
        ApplyMovementState();
        ApplyInteractionState();
    }

    private void Update()
    {
        if (!interactionEnabled || gameUI == null)
        {
            gameUI?.SetInteractionPrompt(string.Empty);
            return;
        }

        string prompt = string.Empty;
        foreach (XRRayInteractor ray in rayInteractors)
        {
            if (ray == null || !ray.isActiveAndEnabled || !ray.TryGetCurrent3DRaycastHit(out RaycastHit hit))
                continue;

            Interactable target = hit.collider.GetComponentInParent<Interactable>();
            if (target != null && target.IsInteractable)
            {
                prompt = target.GetInteractionPrompt();
                break;
            }
        }

        gameUI.SetInteractionPrompt(prompt);
    }

    public Interactable GetRightRayInteractable()
    {
        if (!interactionEnabled || rayInteractors == null) return null;

        XRRayInteractor fallbackRay = null;
        foreach (XRRayInteractor ray in rayInteractors)
        {
            if (ray == null || !ray.isActiveAndEnabled) continue;
            fallbackRay ??= ray;
            if (!ray.gameObject.name.Contains("Right", System.StringComparison.OrdinalIgnoreCase)) continue;
            if (ray.TryGetCurrent3DRaycastHit(out RaycastHit rightHit))
                return rightHit.collider.GetComponentInParent<Interactable>();
            return null;
        }

        return fallbackRay != null && fallbackRay.TryGetCurrent3DRaycastHit(out RaycastHit hit)
            ? hit.collider.GetComponentInParent<Interactable>()
            : null;
    }

    public void SetMovementEnabled(bool value)
    {
        movementEnabled = value;
        ApplyMovementState();
    }

    public void SetInteractionEnabled(bool value)
    {
        interactionEnabled = value;
        ApplyInteractionState();
    }

    private void ApplyMovementState()
    {
        if (locomotionProviders == null) return;
        foreach (LocomotionProvider provider in locomotionProviders)
            if (provider != null) provider.enabled = movementEnabled;
    }

    private void ApplyInteractionState()
    {
        if (interactionBridges == null)
            interactionBridges = FindObjectsByType<VRInteractionBridge>();

        foreach (VRInteractionBridge bridge in interactionBridges)
            if (bridge != null) bridge.SetInteractionEnabled(interactionEnabled);
    }
}
