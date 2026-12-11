using UnityEngine;
using UnityEngine.InputSystem;

public class Checkpoint : MonoBehaviour
{
    public GameObject combinedInventoryUI;
    public GameObject inventoryManager;
    public BoxInventory boxInventory;
    public PlayerInventory playerInventory;
    public PlayerInput playerInput;

    // Le joueur doit d'abord activer le checkpoint (animation des flammes) avant de pouvoir s'y reposer.
    [SerializeField] private bool activated = false;
    [SerializeField] private string activateVerb = "activate";
    [SerializeField] private string restVerb = "rest";
    // Où le joueur réapparaît ; à défaut, la position du checkpoint
    [SerializeField] private Transform spawnPoint;

    private CheckpointFlames flames;
    private InteractionPrompt prompt;

    private bool isPaused = false;
    private bool playerInRange = false;
    private GameObject player;
    private int lastToggleFrame = -1;

    private InputAction basicAction;

    private void Awake()
    {
        flames = GetComponent<CheckpointFlames>();
        // Reste allumé après une mort (rechargement de scène)
        if (RespawnPoint.IsActivated(CheckpointId))
            activated = true;
        if (activated && flames != null)
            flames.LightInstantly();

        // Étiquette "E - activate" puis "E - rest", cachée pendant l'animation d'activation
        prompt = GetComponent<InteractionPrompt>();
        if (prompt != null)
        {
            prompt.verb = activated ? restVerb : activateVerb;
            prompt.isAvailable = () => flames == null || !flames.IsIgniting;
        }
    }

    private void OnEnable()
    {
        SetupBasicAction();
    }

    private void OnDisable()
    {
        if (basicAction != null)
        {
            basicAction.performed -= OnBasicActionPerformed;
            basicAction.Disable();
        }
    }

    private void SetupBasicAction()
    {
        if (playerInput != null)
        {
            if (basicAction != null)
            {
                basicAction.performed -= OnBasicActionPerformed;
                basicAction.Disable();
            }

            basicAction = playerInput.currentActionMap["BasicAction"];
            if (basicAction != null)
            {
                basicAction.performed += OnBasicActionPerformed;
                basicAction.Enable();
            }
            else
            {
                Debug.LogWarning("BasicAction introuvable dans l'action map actuelle.");
            }
        }
    }

    private void OnBasicActionPerformed(InputAction.CallbackContext context)
    {
        if (!playerInRange) return;

        // Le changement d'action map se fait pendant l'appui sur E : la première fois que la map UI est activée,
        // son BasicAction (aussi sur E) se déclenche sur ce même appui et refermerait aussitôt le coffre.
        // Un seul basculement par frame.
        if (Time.frameCount == lastToggleFrame) return;
        lastToggleFrame = Time.frameCount;

        if (!activated)
        {
            Activate();
            return;
        }

        isPaused = !isPaused;
        if (isPaused)
            Rest();
        Time.timeScale = isPaused ? 0f : 1f;
        combinedInventoryUI.SetActive(!combinedInventoryUI.activeSelf);
        inventoryManager.SetActive(!inventoryManager.activeSelf);
        combinedInventoryUI.GetComponent<CombinedInventoryUI>().Open(playerInventory, boxInventory);

        if (playerInput != null)
        {
            if (isPaused)
                playerInput.SwitchCurrentActionMap("UI");
            else
                playerInput.SwitchCurrentActionMap("Player");
            SetupBasicAction();
        }
        else
        {
            Debug.LogWarning("PlayerInput introuvable, impossible de changer d'action map.");
        }
    }

    private void Activate()
    {
        if (flames == null)
        {
            GameFeel.CheckpointActivate(this, transform.position, player);
            OnActivated();
            return;
        }

        // Ignite ignore les appuis pendant l'animation
        if (flames.IsIgniting) return;
        GameFeel.CheckpointCharge(this);
        flames.Ignite(() => GameFeel.CheckpointActivate(this, flames.BurstOrigin, player), OnActivated);
    }

    private void OnActivated()
    {
        activated = true;
        RespawnPoint.MarkActivated(CheckpointId);
        SetAsSpawnPoint();
        if (prompt != null)
            prompt.verb = restVerb;
    }

    // Se reposer remet PV, endurance et potions au max, et fait de ce checkpoint le point de réapparition
    private void Rest()
    {
        SetAsSpawnPoint();
        if (player == null) return;

        GameFeel.CheckpointRest(player);
        PlayerHealth playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth != null) playerHealth.RestoreToMax();

        Endurance endurance = player.GetComponent<Endurance>();
        if (endurance != null) endurance.RestoreToMax();
    }

    // Activer un checkpoint ou s'y reposer sauvegarde la partie (Continue du menu principal)
    private void SetAsSpawnPoint()
    {
        RespawnPoint.Set(spawnPoint != null ? spawnPoint.position : transform.position);
        SaveGame.Save();
    }

    // Identifiant stable entre deux chargements de la scène
    private string CheckpointId => $"{gameObject.scene.name}/{transform.position}";

    void OnTriggerEnter2D(Collider2D col)
    {
        if (col.CompareTag("Player"))
        {
            playerInRange = true;
            player = col.gameObject;
        }
    }

    void OnTriggerExit2D(Collider2D col)
    {
        if (col.CompareTag("Player")) playerInRange = false;
    }
}
