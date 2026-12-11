using UnityEngine;
using UnityEngine.InputSystem;
public class InventoryToggle : MonoBehaviour
{
    public GameObject inventoryPanel; // le panel à activer/désactiver

    public InventoryUIManager uIManager;
    private bool isPaused = false;
    public PlayerInput playerInput;

    void Awake()
    {
    }
    void Update()
    {
        if (Keyboard.current.iKey.wasPressedThisFrame && !SettingsMenu.IsOpen)
        {
            isPaused = !isPaused;
            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
            uIManager.RefreshInventory();

            Time.timeScale = isPaused ? 0f : 1f;

            if (playerInput != null)
            {
                if (isPaused)
                    playerInput.actions.Disable();
                else
                    playerInput.actions.Enable();
            }
            else
            {
                Debug.LogWarning("PlayerInput introuvable, impossible d'activer/désactiver les actions.");
            }
        }
    }
}
