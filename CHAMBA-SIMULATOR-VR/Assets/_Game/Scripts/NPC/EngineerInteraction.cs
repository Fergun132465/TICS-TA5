
using UnityEngine;

public class EngineerInteraction : Interactable
{
    [SerializeField] private GameObject dryMixVisual;
    [SerializeField] private GameObject wetMixVisual;

    public override string GetInteractionPrompt()
    {
        WorkManager manager = WorkManager.Instance;
        return manager != null && manager.State == WorkState.AwaitingCV
            ? "[Clic izquierdo] Entregar currículum"
            : manager != null && manager.State == WorkState.DeliverConcrete
                ? "[Clic izquierdo] Entregar concreto"
                : "[Clic izquierdo] Hablar con el ingeniero";
    }

    public override void Interact()
    {
        WorkManager manager = WorkManager.Instance;
        GameUI ui = FindAnyObjectByType<GameUI>();
        EquipmentController equipment = FindAnyObjectByType<EquipmentController>();
        if (manager == null || ui == null) return;
        if (manager.State == WorkState.AwaitingCV)
        {
            ui.OpenCV();
            ui.ShowDialogue("¿Buscas trabajo? Primero entrégame tu currículum.");
            return;
        }
        if (manager.State == WorkState.DeliverConcrete && manager.IsBucketFull)
        {
            if (!manager.TryDeliverBucket()) return;
            equipment?.ResetBucketAtSpawn();
            if (dryMixVisual != null) dryMixVisual.SetActive(true);
            if (wetMixVisual != null) wetMixVisual.SetActive(false);
            string[] messages =
            {
                $"¡Buen trabajo, {manager.PlayerName}! Ahora prepara otro balde.",
                "Excelente, chambeador. Todavía queda trabajo.",
                "Una entrega más. ¡A seguir chambeando!",
                "Bien hecho. Aquí no se termina la chamba."
            };
            ui.ShowDialogue(messages[(manager.Deliveries - 1) % messages.Length]);
            return;
        }
        ui.ShowDialogue("Todavía no has preparado el concreto. Regresa a trabajar.");
    }
}
