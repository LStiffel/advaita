using UnityEngine;

public class Door : MonoBehaviour
{
    private Animator animator;
    private bool isOpen = false;

    // États de l'Animator (Door.controller), pour montrer la porte ouverte sans rejouer l'animation
    private static readonly int OpenedState = Animator.StringToHash("OpenedDoor");

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    // Une porte ouverte le reste après une mort (rechargement de scène) ou un Continue
    private void Start()
    {
        if (!GameProgress.HasFlag(DoorId)) return;

        isOpen = true;
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = false;
        if (animator != null && animator.HasState(0, OpenedState))
            animator.Play(OpenedState, 0, 1f);
    }

    private string DoorId => GameProgress.SceneObjectId(this, "door");

    // Méthode appelée par un autre script quand l'événement est déclenché
    public void OpenDoor()
    {
        if (isOpen) return;

        isOpen = true;
        GameProgress.SetFlag(DoorId);
        animator.SetTrigger("Open"); // Suppose que tu as un trigger "Open" dans ton Animator
        // Optionnel : désactiver un collider si besoin
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = false;
    }

    public void CloseDoor()
    {
        if (!isOpen) return;

        isOpen = false;
        GameProgress.ClearFlag(DoorId);
        animator.SetTrigger("Close"); // Suppose que tu as un trigger "Open" dans ton Animator
        // Optionnel : désactiver un collider si besoin
        Collider2D col = GetComponent<Collider2D>();
        if (col != null)
            col.enabled = true;
    }
}
