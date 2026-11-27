using UnityEngine;

public class BucketPickupInteraction : Interactable
{
    public override bool IsInteractable => WorkManager.Instance != null && WorkManager.Instance.State == WorkState.CollectBucket;
    public override string GetInteractionPrompt() => "[Clic izquierdo] Recoger balde";

    public override void Interact()
    {
        WorkManager manager = WorkManager.Instance;
        EquipmentController equipment = FindAnyObjectByType<EquipmentController>();
        if (manager == null || equipment == null || manager.State != WorkState.CollectBucket) return;
        if (!equipment.EquipBucket()) return;
        equipment.RestShovel();
        manager.TryCollectBucket();
        FindAnyObjectByType<GameUI>()?.ShowDialogue("Balde vacío listo. Llénalo con concreto.");
    }
}
