using UnityEngine;
using System.Collections;

public class TestAttackEnemy : MonoBehaviour, IDamageable
{
    private Animator animator;
    public float maxHealth = 10000f;
    private float currentHealth;
    private float damageTakenMultiplier = 1f;
    public float baseDamage = 10f;
    public Transform attackCheck;
    public float attackRange = 0.9f;
    public DamageType damageType = DamageType.Physical;
    private bool isStunned = false;

    private void Awake()
    {
        currentHealth = maxHealth;
        animator = GetComponent<Animator>();
    }

    private void DoAttack()
    {
        // Vous pouvez améliorer avec des layers spécifiques à détecter ici
        Collider2D[] hitEntitys = Physics2D.OverlapCircleAll(attackCheck.position, attackRange);

        foreach (var entityCollider in hitEntitys)
        {
            if (!entityCollider.CompareTag("Player")) continue;

            if (entityCollider.TryGetComponent(out IDamageable damageable))
            {
                var damage = GetDamageData();
                damageable.ApplyDamage(damage);
            }
        }
    }

    private DamageData GetDamageData()
    {
        return new DamageData(
                amount: baseDamage,
                type: damageType,
                source: gameObject
            );
    }
    public void OnAttackAnimationHit()
    {
        if (isStunned) return;
        DoAttack();
    }

    public void ApplyDamage(DamageData damage)
    {
        var stats = GetComponent<EnemyStats>();

        // Infliger les dégâts
        float resistance = stats.GetResistance(damage.type);
        float finalDamage = damage.amount * (1f - resistance);
        currentHealth -= finalDamage * damageTakenMultiplier;
        DamagePopup.Spawn(this, finalDamage * damageTakenMultiplier, damage.type);

        // Appliquer le knockback
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (damage.knockback > 0)
        {
            int directionX = (transform.position.x - damage.source.transform.position.x) > 0 ? 1 : -1;
            Vector2 direction = new Vector2(0.75f * directionX, 0.25f);

            rb.AddForce(direction * damage.knockback, ForceMode2D.Impulse);
        }

        Debug.Log($"{gameObject.name} a reçu {finalDamage * damageTakenMultiplier} dégâts ({damage.type}), il lui reste {currentHealth} PV");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void ApplyParry()
    {
        if (isStunned) return;

        damageTakenMultiplier = 10f;
        animator.SetTrigger("ApplyParry");
        StartCoroutine(StunCoroutine(1f));
    }

    private IEnumerator StunCoroutine(float duration)
    {
        // L'Animator reste sur Parried tant que Stunned est vrai, quelle que soit la durée du clip
        isStunned = true;
        animator.SetBool("Stunned", true);
        yield return new WaitForSeconds(duration);
        isStunned = false;
        animator.SetBool("Stunned", false);
        damageTakenMultiplier = 1f;
        // Réactive les attaques ici
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} est mort !");
        EnemyLoot enemyLoot = GetComponent<EnemyLoot>();
        enemyLoot.DropLoot();

        FindFirstObjectByType<DoorManager>().OpenDoor(0);

        Destroy(gameObject);
    }

    // Debug : affichage de la zone d'attaque
    private void OnDrawGizmosSelected()
    {
        if (attackCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackCheck.position, attackRange);
        }
    }
}
