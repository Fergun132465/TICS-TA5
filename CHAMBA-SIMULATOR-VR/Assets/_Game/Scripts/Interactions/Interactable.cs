
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    [SerializeField]
    private string interactionPrompt = "Interactuar";

    private int lastInteractFrame = -1;
    private int lastBeginHoldFrame = -1;
    private int lastContinueHoldFrame = -1;

    protected virtual void Awake() { }

    public virtual string GetInteractionPrompt()
    {
        return interactionPrompt;
    }

    public virtual bool IsInteractable => true;
    public virtual bool RequiresHold => false;
    public abstract void Interact();

    public void InteractOnce()
    {
        if (lastInteractFrame == Time.frameCount) return;
        lastInteractFrame = Time.frameCount;
        Interact();
    }

    public void BeginHoldOnce()
    {
        if (lastBeginHoldFrame == Time.frameCount) return;
        lastBeginHoldFrame = Time.frameCount;
        BeginHold();
    }

    public void ContinueHoldOncePerFrame(float deltaTime)
    {
        if (lastContinueHoldFrame == Time.frameCount) return;
        lastContinueHoldFrame = Time.frameCount;
        ContinueHold(deltaTime);
    }

    public virtual void BeginHold() { }
    public virtual void ContinueHold(float deltaTime) { }
    public virtual void CancelHold() { }
}
