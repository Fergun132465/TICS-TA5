using UnityEngine;

public class ConcreteFillInteraction : Interactable
{
    private Collider fillCollider;
    private WorkManager subscribedManager;

    public override bool IsInteractable => WorkManager.Instance != null && WorkManager.Instance.State == WorkState.FillBucket;
    public override string GetInteractionPrompt() => "[Clic izquierdo] Llenar balde";

    protected override void Awake()
    {
        base.Awake();
        fillCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        subscribedManager = WorkManager.Instance;
        if (subscribedManager != null) subscribedManager.StateChanged += RefreshCollider;
        RefreshCollider();
    }

    private void OnDisable()
    {
        if (subscribedManager != null) subscribedManager.StateChanged -= RefreshCollider;
        subscribedManager = null;
        if (fillCollider != null) fillCollider.enabled = false;
    }

    public override void Interact()
    {
        WorkManager manager = WorkManager.Instance;
        if (manager == null || manager.State != WorkState.FillBucket) return;
        if (!manager.TryFillBucket()) return;
        FindAnyObjectByType<EquipmentController>()?.SetBucketFull(true);
        FindAnyObjectByType<GameUI>()?.ShowDialogue("Balde lleno. Regresa con el ingeniero.");
    }

    private void RefreshCollider()
    {
        if (fillCollider != null)
            fillCollider.enabled = WorkManager.Instance != null && WorkManager.Instance.State == WorkState.FillBucket;
    }
}
