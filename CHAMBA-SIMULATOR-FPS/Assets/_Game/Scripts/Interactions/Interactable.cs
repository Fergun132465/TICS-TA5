
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    [SerializeField]
    private string interactionPrompt = "Interactuar";

    protected virtual void Awake() { }

    public virtual string GetInteractionPrompt()
    {
        return interactionPrompt;
    }

    public virtual bool IsInteractable => true;
    public virtual bool RequiresHold => false;
    public abstract void Interact();

    public virtual void BeginHold() { }
    public virtual void ContinueHold(float deltaTime) { }
    public virtual void CancelHold() { }
}
