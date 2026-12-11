using UnityEngine;
using UnityEngine.InputSystem;

public class Chest : MonoBehaviour
{
    public InventoryItem[] contents; // les objets à donner au joueur
    public bool isOpened = false;

    private bool playerNearby = false;
    private PlayerInventory playerInventory;
    public PlayerInput playerInput;
    private InputAction basicAction;

    // État du coffre ouvert dans l'Animator (AC Chest Wooden), pour le montrer ouvert sans rejouer l'ouverture
    private static readonly int OpenedState = Animator.StringToHash("Opened");

    private void Awake()
    {
        // Reste ouvert après une mort (rechargement de scène) ou un Continue
        if (GameProgress.HasFlag(ChestId))
            isOpened = true;

        // Étiquette "E - open", cachée une fois le coffre ouvert
        var prompt = GetComponent<InteractionPrompt>();
        if (prompt != null)
            prompt.isAvailable = () => !isOpened;
    }

    private void Start()
    {
        if (!isOpened) return;
        Animator animator = GetComponent<Animator>();
        if (animator == null) return;
        animator.SetBool("IsOpened", true);
        if (animator.HasState(0, OpenedState))
            animator.Play(OpenedState, 0, 1f);
    }

    private void OnEnable()
    {
        if (playerInput != null)
        {
            basicAction = playerInput.actions["BasicAction"];
            basicAction.performed += OnBasicActionPerformed;
            basicAction.Enable();
        }
    }
    private void OnDisable()
    {
        if (basicAction != null)
        {
            basicAction.performed -= OnBasicActionPerformed;
            basicAction.Disable();
        }
    }

    private void OnBasicActionPerformed(InputAction.CallbackContext context)
    {
        if (playerNearby)
        {
            OpenChest();
        }
    }
    private void OpenChest()
    {
        if (playerInventory == null) return;
        if (isOpened) return;

        foreach (var item in contents)
        {
            // ReceiveItem crée les copies (une par case si l'objet n'est pas empilable)
            playerInventory.ReceiveItem(item.itemData, item.quantity);
        }
        isOpened = true;
        GameProgress.SetFlag(ChestId);
        Animator animator = GetComponent<Animator>();
        animator.SetBool("IsOpened", true);
        GameFeel.ChestOpen(this);
        Debug.Log("Coffre ouvert !");
    }

    private string ChestId => GameProgress.SceneObjectId(this, "chest");

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            playerInventory = other.GetComponent<PlayerInventory>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
            playerInventory = null;
        }
    }
}
