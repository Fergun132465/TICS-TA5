using UnityEngine;

public class ShovelPickupInteraction : Interactable
{
    public override bool IsInteractable => WorkManager.Instance != null && WorkManager.Instance.State == WorkState.CollectShovel;
    public override string GetInteractionPrompt() => "[Clic izquierdo] Recoger pala";

    public override void Interact()
    {
        WorkManager manager = WorkManager.Instance;
        EquipmentController equipment = FindAnyObjectByType<EquipmentController>();
        if (manager == null || equipment == null || manager.State != WorkState.CollectShovel) return;
        if (!equipment.EquipShovel()) return;
        bool firstPickup = manager.TryCollectShovel();
        GameUI ui = FindAnyObjectByType<GameUI>();
        if (firstPickup) ui?.ShowAchievement("¡Felicidades, obtuviste la pala!", "Oficialmente eres un chambeador.");
        ui?.ShowDialogue("Pala equipada. ¡A preparar la mezcla!");
    }
}
