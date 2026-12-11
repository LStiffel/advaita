using UnityEngine;
using System.Collections;
public class Endurance : MonoBehaviour
{
    private PlayerUI playerUI;
    private PlayerAttackController attackController;
    private PlayerBlock playerBlock;
    private int maxEndurance = 100;
    private float currentEndurance;
    private int rechargeSpeed = 20;
    public bool canRegen = true;
    private Coroutine enduranceCooldownCoroutine;
    void Awake()
    {
        playerUI = GetComponent<PlayerUI>();
        attackController = GetComponent<PlayerAttackController>();
        playerBlock = GetComponent<PlayerBlock>();
        currentEndurance = maxEndurance;
    }

    void Update()
    {
        bool isBlocking = playerBlock != null && playerBlock.IsBlocking;
        if (currentEndurance < maxEndurance && canRegen && !isBlocking)
        {
            currentEndurance += rechargeSpeed * Time.deltaTime;
            if (currentEndurance > maxEndurance)
            {
                currentEndurance = maxEndurance;
            }
        }
        playerUI.UpdateStamina(currentEndurance, maxEndurance);
        //Debug.Log(currentEndurance);
    }

    public void UseEndurance(float amount)
    {
        currentEndurance -= amount;
        if (currentEndurance < 0)
        {
            currentEndurance = 0f;
        }
        if (enduranceCooldownCoroutine != null)
                StopCoroutine(enduranceCooldownCoroutine);
            enduranceCooldownCoroutine = StartCoroutine(EnduranceCooldown());
    }

    public void RestoreToMax()
    {
        if (enduranceCooldownCoroutine != null)
        {
            StopCoroutine(enduranceCooldownCoroutine);
            enduranceCooldownCoroutine = null;
        }
        canRegen = true;
        currentEndurance = maxEndurance;
        playerUI.UpdateStamina(currentEndurance, maxEndurance);
    }

    public float GetCurrentEndurance()
    {
        return currentEndurance;
    }
    
    private IEnumerator EnduranceCooldown()
    {
        canRegen = false;
        yield return new WaitForSeconds(1f);
        canRegen = true;
        enduranceCooldownCoroutine = null;
    }
}
