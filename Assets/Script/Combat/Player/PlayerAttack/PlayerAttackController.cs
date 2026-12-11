using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;

public class PlayerAttackController : MonoBehaviour
{
    private Animator animator;
    public List<PlayerAttack> availableAttacks;
    private PlayerAttack currentAttack;
    public InputActionAsset actions;
    private Dictionary<PlayerAttack, float> cooldownTimers = new();
    private HashSet<GameObject> alreadyHit = new HashSet<GameObject>();
    private Endurance endurance;


    void Awake()
    {
        animator = GetComponent<Animator>();
        endurance = GetComponent<Endurance>();
    }
    // On garde les délégués pour pouvoir se désabonner (un nouveau lambda dans OnDisable ne retirerait rien,
    // et l'ancien joueur détruit continuerait de recevoir les inputs de l'InputActionAsset partagé)
    private readonly Dictionary<InputAction, System.Action<InputAction.CallbackContext>> subscriptions = new();

    private void OnEnable()
    {
        foreach (var attack in availableAttacks)
        {
            var action = actions.FindActionMap("Player")[attack.attackName];
            attack.inputAction = action;

            System.Action<InputAction.CallbackContext> handler = ctx => TryExecuteAttack(attack);
            subscriptions[action] = handler;

            action.Enable();
            action.performed += handler;

            cooldownTimers[attack] = -Mathf.Infinity;
        }
    }

    private void OnDisable()
    {
        foreach (var kvp in subscriptions)
        {
            kvp.Key.performed -= kvp.Value;
            kvp.Key.Disable();
        }
        subscriptions.Clear();
    }

    private void TryExecuteAttack(PlayerAttack attack)
    {
        PlayerInventory inventory = GetComponent<PlayerInventory>();
        if (!inventory.GetEquipped().TryGetValue(attack.equipmentUsed, out InventoryItem item)) return; // Ne permet pas l'attaque si on a pas l'équipement nécéssaire

        float weightMultiplier = GetWeightCooldownModifier(attack); // 1f = normal, >1f = plus lent
        float lastUsed = cooldownTimers[attack];
        float cooldown = attack.cooldown * weightMultiplier;

        if (Time.time >= lastUsed + cooldown && endurance.GetCurrentEndurance() >= attack.enduranceUsed)
        {
            animator.SetBool("IsAttacking", true);
            currentAttack = attack;
            attack.Execute(gameObject);
            endurance.UseEndurance(attack.enduranceUsed);
            cooldownTimers[attack] = Time.time;
        }
    }

    private float GetWeightCooldownModifier(PlayerAttack attack)
    {
        var inventory = GetComponent<PlayerInventory>();
        var equipped = inventory.GetEquipped();

        if (equipped.TryGetValue(attack.equipmentUsed, out var weapon))
        {
            if (weapon.itemData is WeaponData weaponData)
            {
                // Exemple : si poids = 5 --> cooldown * 1
                return Mathf.Clamp(1f + (weaponData.weight - 5) * 0.1f, 0.5f, 2f);
            }
        }

        return 1f; // par défaut
    }

    public void OnAttackAnimationHit()
    {
        currentAttack.DoAttack(gameObject);
    }

    public void OnAttackAnimationEnd()
    {
        animator.SetBool("IsAttacking", false);
        currentAttack.FinishAttack(gameObject);
        currentAttack = null;
    }

#if UNITY_EDITOR
    // Affiche la hitbox de chaque attaque de mêlée quand le joueur est sélectionné
    private void OnDrawGizmosSelected()
    {
        if (availableAttacks == null) return;

        Gizmos.color = Color.red;
        foreach (var attack in availableAttacks)
        {
            if (attack is not MeleeAttack melee) continue;

            Transform attackCheck = transform.Find($"{melee.attackName}Check");
            if (attackCheck == null) continue;

            if (melee.hitFromBody)
            {
                MeleeAttack.GetBodyToTipBox(gameObject, attackCheck.position, melee.range, out Vector2 center, out Vector2 size);
                Gizmos.DrawWireCube(center, size);
            }
            else
            {
                Gizmos.DrawWireSphere(attackCheck.position, melee.range);
            }
        }
    }
#endif
}
