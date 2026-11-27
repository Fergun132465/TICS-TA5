using UnityEngine;

public class ConcreteMixerInteraction : Interactable
{
    [SerializeField] private float mixDuration = 5f;
    [SerializeField] private Transform shovelVisual;
    [SerializeField] private GameObject dryMixVisual;
    [SerializeField] private GameObject wetMixVisual;
    private Vector3 shovelHeldPosition;
    private Quaternion shovelHeldRotation;
    private float progress;
    private bool mixing;

    public override bool RequiresHold => true;
    public override bool IsInteractable => WorkManager.Instance != null && WorkManager.Instance.CanMix;
    public override string GetInteractionPrompt() => "[Mantén clic izquierdo] Mezclar concreto";

    public override void Interact() { }

    public override void BeginHold()
    {
        WorkManager manager = WorkManager.Instance;
        if (manager == null || !manager.CanMix) return;
        if (shovelVisual != null)
        {
            shovelHeldPosition = shovelVisual.localPosition;
            shovelHeldRotation = shovelVisual.localRotation;
        }
        mixing = true;
        progress = 0f;
        FindAnyObjectByType<GameUI>()?.SetMixProgress(0f, true);
    }

    public override void ContinueHold(float deltaTime)
    {
        if (!mixing) return;
        WorkManager manager = WorkManager.Instance;
        if (manager == null || !manager.CanMix) { CancelHold(); return; }
        progress += deltaTime;
        float normalized = Mathf.Clamp01(progress / mixDuration);
        if (shovelVisual != null)
        {
            float swing = Mathf.Sin(Time.time * 14f) * 18f;
            shovelVisual.localRotation = shovelHeldRotation * Quaternion.Euler(swing, 0f, 0f);
        }
        FindAnyObjectByType<GameUI>()?.SetMixProgress(normalized, true);
        if (normalized >= 1f)
        {
            mixing = false;
            RestoreShovel();
            manager.CompleteMix();
            if (dryMixVisual != null) dryMixVisual.SetActive(false);
            if (wetMixVisual != null) wetMixVisual.SetActive(true);
            FindAnyObjectByType<GameUI>()?.SetMixProgress(1f, false);
            FindAnyObjectByType<GameUI>()?.ShowDialogue("¡Concreto preparado!");
        }
    }

    public override void CancelHold()
    {
        if (!mixing && progress <= 0f) return;
        mixing = false;
        progress = 0f;
        RestoreShovel();
        FindAnyObjectByType<GameUI>()?.SetMixProgress(0f, false);
    }

    private void RestoreShovel()
    {
        if (shovelVisual == null) return;
        shovelVisual.localPosition = shovelHeldPosition;
        shovelVisual.localRotation = shovelHeldRotation;
    }
}
