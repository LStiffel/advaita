using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerBlock : MonoBehaviour
{
    public bool IsBlocking { get; private set; } = false;

    public bool isParrying = false;
    private bool canParry = true;
    private PlayerInput playerInput;
    private Animator animator;
    private Endurance endurance;
    private InputAction blockAction;
    private InputAction parryAction;
    private System.Action<InputAction.CallbackContext> onBlockPerformed;
    private System.Action<InputAction.CallbackContext> onBlockCanceled;
    private System.Action<InputAction.CallbackContext> onParryPerformed;

    public float parryWindow = 0.1f; // temps en secondes pendant lequel la parade est active
    private float parryCooldown = 1f;
    private Coroutine parryCooldownCoroutine;
    private Coroutine hitResetCoroutine;

    private void Awake()
    {
        playerInput = GetComponent<PlayerInput>();
        animator = GetComponent<Animator>();
        endurance = GetComponent<Endurance>();

        var actionMap = playerInput.actions.FindActionMap("Player");
        blockAction = actionMap["Block"];
        parryAction = actionMap["Parry"];

        onBlockPerformed = ctx => StartBlocking();
        onBlockCanceled = ctx => StopBlocking();

        onParryPerformed = ctx => StartParrying();
    }

    private void OnEnable()
    {
        blockAction.performed += onBlockPerformed;
        blockAction.canceled += onBlockCanceled;
        parryAction.performed += onParryPerformed;
    }

    private void OnDisable()
    {
        blockAction.performed -= onBlockPerformed;
        blockAction.canceled -= onBlockCanceled;
        parryAction.performed -= onParryPerformed;
    }

    private void Update()
    {
        // Garde brisée : plus d'endurance, on force la fin du blocage (il faudra réappuyer pour bloquer)
        if (IsBlocking && endurance.GetCurrentEndurance() <= 0f)
            BreakGuard();
    }

    // Partie blocage
    private void StartBlocking()
    {
        if (endurance.GetCurrentEndurance() <= 0f) return;
        IsBlocking = true;
        animator.SetBool("IsBlocking", true);
    }

    private void StopBlocking()
    {
        IsBlocking = false;
        animator.SetBool("IsBlocking", false);
        animator.ResetTrigger("HitWhileBlocking"); // évite qu'un trigger non consommé se déclenche au prochain blocage
    }

    private void BreakGuard()
    {
        // Pas de ResetTrigger ici : le coup qui a vidé l'endurance joue quand même son animation de blocage,
        // puis l'Animator retourne en Iddle puisque IsBlocking est false
        IsBlocking = false;
        animator.SetBool("IsBlocking", false);
    }

    public float ModifyDamage(float incomingDamage)
    {
        return incomingDamage * (1 - GetDamageReductionFromShield());
    }

    private float GetDamageReductionFromShield()
    {
        var inventory = GetComponent<PlayerInventory>();
        if (inventory.GetEquipped().TryGetValue(EquipmentSlot.Shield, out var shieldItem))
        {
            if (shieldItem.itemData is ShieldData shield)
            {
                return shield.damageReductionPercent;
            }
        }

        return 0f;
    }

    //Partie parade
    public void StartParrying()
    {
        if (isParrying) return;
        if (!canParry) return;
        isParrying = true;
        canParry = false;
        animator.SetBool("IsParrying", true);
        StartCoroutine(ParryWindowCoroutine());
        if (parryCooldownCoroutine != null)
            StopCoroutine(parryCooldownCoroutine);
        parryCooldownCoroutine = StartCoroutine(ParryCoolDownCoroutine());
    }

    private IEnumerator ParryWindowCoroutine()
    {
        yield return new WaitForSeconds(parryWindow);
        isParrying = false;
    }

    private IEnumerator ParryCoolDownCoroutine()
    {
        yield return new WaitForSeconds(parryCooldown);
        canParry = true;
    }

    public void ResetParryCooldown()
    {
        if (parryCooldownCoroutine != null)
            StopCoroutine(parryCooldownCoroutine);

        canParry = true;
    }

    // Coup encaissé : la parade redevient disponible à la fin de l'animation Hit
    // (EndParamBehaviour remet le bool Hit à false en sortie d'état)
    public void ResetParryCooldownAfterHit()
    {
        if (hitResetCoroutine != null)
            StopCoroutine(hitResetCoroutine);
        hitResetCoroutine = StartCoroutine(ResetParryCooldownAfterHitCoroutine());
    }

    private IEnumerator ResetParryCooldownAfterHitCoroutine()
    {
        yield return new WaitWhile(() => animator.GetBool("Hit"));
        hitResetCoroutine = null;
        ResetParryCooldown();
    }

    public void OnParryAnimationEnd()
    {
        animator.SetBool("IsParrying", false);
    }

    // Parade ratée : le coup interrompt l'animation, donc l'event OnParryAnimationEnd ne se déclenche jamais
    public void CancelParryAnimation()
    {
        animator.SetBool("IsParrying", false);
    }
}
