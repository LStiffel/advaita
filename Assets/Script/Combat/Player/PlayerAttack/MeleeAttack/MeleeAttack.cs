using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Attacks/Melee Attack")]
public class MeleeAttack : PlayerAttack
{
    
    public float baseDamage = 10f;
    public float range = 1f;
    private Transform attackCheck;
    private DamageType baseDamageType = DamageType.Physical;
    private HashSet<Collider2D> alreadyHit = new HashSet<Collider2D>();
    public bool canMove = true;
    public bool doDash = false;
    [Tooltip("Hitbox en boîte du centre du corps jusqu'à la pointe (+ range), haute de 2 x range, au lieu d'un cercle à la pointe. " +
             "Pour les armes longues : touche aussi un ennemi collé au joueur.")]
    public bool hitFromBody = false;
    public override void Execute(GameObject player)
    {
        Animator animator = player.GetComponent<Animator>();
        animator.SetTrigger(attackName);

        //Gère le dash si l'attaque est une attaque à dash
        if (doDash)
        {
            player.GetComponent<CharacterController2D>().Dash();
        }
        player.GetComponent<CharacterController2D>().SetCanMove(canMove);
    }

    public override void FinishAttack(GameObject player)
    {
        ClearAlreadyHit();
        if (!canMove)
        {
            player.GetComponent<CharacterController2D>().SetCanMove(true);
        }
    }

    public override void DoAttack(GameObject player)
    {
        foreach (Transform child in player.transform)
        {
            if (child.name == $"{attackName}Check")
            {
                attackCheck = child;
                break;
            }
        }
        if (attackCheck == null)
        {
            Debug.LogWarning("AttackCheck not found on player.");
            return;
        }
        Collider2D[] hitEnemies;
        if (hitFromBody)
        {
            GetBodyToTipBox(player, attackCheck.position, range, out Vector2 boxCenter, out Vector2 boxSize);
            hitEnemies = Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f);
#if UNITY_EDITOR
            DebugDrawBox(boxCenter, boxSize, Color.red, 0.5f);
#endif
        }
        else
        {
            hitEnemies = Physics2D.OverlapCircleAll(attackCheck.position, range);
#if UNITY_EDITOR
            DebugDrawCircle(attackCheck.position, range, Color.red, 0.5f);
#endif
        }

        foreach (var enemyCollider in hitEnemies)
        {
            if (!enemyCollider.CompareTag("Enemy") || alreadyHit.Contains(enemyCollider)) continue;

            if (enemyCollider.TryGetComponent(out IDamageable damageable))
            {
                var damage = GetDamageData(player);
                damageable.ApplyDamage(damage);
                alreadyHit.Add(enemyCollider);

                // Gel, tremblement, étincelles et son d'impact sur le bord de l'ennemi le plus proche de la lame
                Vector2 hitPoint = enemyCollider.ClosestPoint(attackCheck.position);
                Vector2 hitDirection = new Vector2(Mathf.Sign(enemyCollider.bounds.center.x - player.transform.position.x), 0f);
                GameFeel.PlayerHit(hitPoint, hitDirection);
            }
        }
    }

    // Boîte allant du centre du corps du joueur jusqu'à la pointe (prolongée de range), centrée verticalement sur la pointe.
    // Public et statique pour que PlayerAttackController dessine le même gizmo.
    public static void GetBodyToTipBox(GameObject player, Vector2 tip, float range, out Vector2 center, out Vector2 size)
    {
        float bodyX = player.transform.position.x;
        foreach (Collider2D col in player.GetComponents<Collider2D>())
        {
            if (!col.isTrigger)
            {
                bodyX = col.bounds.center.x;
                break;
            }
        }

        float dir = Mathf.Sign(tip.x - bodyX);
        float farX = tip.x + dir * range;
        center = new Vector2((bodyX + farX) * 0.5f, tip.y);
        size = new Vector2(Mathf.Abs(farX - bodyX), range * 2f);
    }

    private DamageData GetDamageData(GameObject player)
    {
        var inventory = player.GetComponent<PlayerInventory>();
        if (inventory != null &&
            inventory.GetEquipped().TryGetValue(equipmentUsed, out InventoryItem item) &&
            item.itemData is WeaponData weapon)
        {
            Debug.Log("Attaque avec arme");
            return new DamageData(
                amount: GetDamageValue(baseDamage + weapon.baseDamage, player),
                type: weapon.damageType,
                source: player,
                knockback: GetKnockbackValue(weapon.knockback, player)
            );
        }

        // Arme non équipée → renvoie un dégât de base
        return new DamageData(
            amount: GetDamageValue(baseDamage, player),
            type: baseDamageType,
            source: player,
            knockback: GetKnockbackValue(0f, player)
        );
    }

    private float GetDamageValue(float weaponDamage, GameObject player)
    {
        var playerStats = player.GetComponent<PlayerStats>();
        float damage = weaponDamage + weaponDamage * playerStats.Strength * 0.05f;
        return damage;
    }
    private float GetKnockbackValue(float weaponKnockback, GameObject player)
    {
        var playerStats = player.GetComponent<PlayerStats>();
        float knockback = playerStats.forcedKnockback >= 0f ? playerStats.forcedKnockback : weaponKnockback;
        return knockback;
    }

    private void ClearAlreadyHit()
    {
        alreadyHit.Clear();
    }
    
    #if UNITY_EDITOR
    private void DebugDrawCircle(Vector3 center, float radius, Color color, float duration = 0.1f, int segments = 32)
    {
        float angle = 0f;
        Vector3 lastPoint = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

        for (int i = 1; i <= segments; i++)
        {
            angle += 2 * Mathf.PI / segments;
            Vector3 nextPoint = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Debug.DrawLine(lastPoint, nextPoint, color, duration);
            lastPoint = nextPoint;
        }
    }

    private void DebugDrawBox(Vector2 center, Vector2 size, Color color, float duration = 0.1f)
    {
        Vector2 half = size * 0.5f;
        Vector3 bl = center + new Vector2(-half.x, -half.y);
        Vector3 br = center + new Vector2(half.x, -half.y);
        Vector3 tr = center + new Vector2(half.x, half.y);
        Vector3 tl = center + new Vector2(-half.x, half.y);
        Debug.DrawLine(bl, br, color, duration);
        Debug.DrawLine(br, tr, color, duration);
        Debug.DrawLine(tr, tl, color, duration);
        Debug.DrawLine(tl, bl, color, duration);
    }
#endif
}
