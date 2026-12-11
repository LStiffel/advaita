using UnityEngine;
using UnityEngine.InputSystem;

public class InGameItemsManager : MonoBehaviour
{
    private PlayerHealth playerHealth;
    private PlayerInput playerInput;
    private InputAction useHealthPotion;

    void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerInput = GetComponent<PlayerInput>();
        var actionMap = playerInput.actions.FindActionMap("Player");
        useHealthPotion = actionMap["UseHealthPotion"];
    }

    private void OnEnable()
    {
        useHealthPotion.performed += OnHealthPotionUsed;
    }

    private void OnDisable()
    {
        useHealthPotion.performed -= OnHealthPotionUsed;
    }


    public void OnHealthPotionUsed(InputAction.CallbackContext context)
    {
        playerHealth.UseHealthPotion();
    }
}
