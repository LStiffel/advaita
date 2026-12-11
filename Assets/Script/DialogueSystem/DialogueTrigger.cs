using UnityEngine;

public class DialogueTrigger : MonoBehaviour
{
    public DialogueData dialogue;
    public DialogueManager manager;

    private PlayerInteractor playerInteractor;

    private void Awake()
    {
        // Étiquette "E - talk", cachée pendant le dialogue
        var prompt = GetComponent<InteractionPrompt>();
        if (prompt != null)
            prompt.isAvailable = () => manager != null && !manager.IsDialogueRunning();
    }

    private void Start()
    {
        playerInteractor = GameObject.FindWithTag("Player").GetComponent<PlayerInteractor>();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInteractor.SetCurrentTrigger(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInteractor.ClearCurrentTrigger(this);
        }
    }

    public void TryStartDialogue()
    {
        if (!manager.IsDialogueRunning())
        {
            manager.StartDialogue(dialogue, playerInteractor.inputActions);
        }
    }
}
