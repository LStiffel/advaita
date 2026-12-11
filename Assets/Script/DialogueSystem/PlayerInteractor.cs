using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    public InputActionAsset inputActions;
    private InputAction interactAction;
    private DialogueTrigger currentTrigger;
    
    private void OnEnable()
    {
        var map = inputActions.FindActionMap("Player");
        interactAction = map["BasicAction"];
        interactAction.Enable();
        interactAction.performed += OnInteract;
    }

    private void OnDisable()
    {
        interactAction.performed -= OnInteract;
        interactAction.Disable();
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        if (currentTrigger != null)
        {
            currentTrigger.TryStartDialogue();
        }
    }

    public void SetCurrentTrigger(DialogueTrigger trigger)
    {
        currentTrigger = trigger;
    }

    public void ClearCurrentTrigger(DialogueTrigger trigger)
    {
        if (currentTrigger == trigger)
        {
            currentTrigger = null;
        }
    }
}
