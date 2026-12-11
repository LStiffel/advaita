using UnityEngine;

public class PassiveTutorialEnemy : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    private float currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public void ApplyDamage(DamageData damage)
    {
        var stats = GetComponent<EnemyStats>();

        // Infliger les dégâts
        float resistance = stats.GetResistance(damage.type);
        float finalDamage = damage.amount * (1f - resistance);
        currentHealth -= finalDamage;
        DamagePopup.Spawn(this, finalDamage, damage.type);

        // Appliquer le knockback
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (damage.knockback > 0)
        {
            int directionX = (transform.position.x - damage.source.transform.position.x) > 0 ? 1 : -1;
            Vector2 direction = new Vector2(0.75f * directionX, 0.25f);

            rb.AddForce(direction * damage.knockback, ForceMode2D.Impulse);
        }

        Debug.Log($"{gameObject.name} a reçu {finalDamage} dégâts ({damage.type}), il lui reste {currentHealth} PV");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} est mort !");
        EnemyLoot enemyLoot = GetComponent<EnemyLoot>();
        enemyLoot.DropLoot();

        Destroy(gameObject);
    }
    
    public void ApplyParry(){}
}
