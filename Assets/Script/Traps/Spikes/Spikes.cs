using System.Collections.Generic;
using UnityEngine;

// Joueur : dégâts puis téléportation au respawnPoint.
// Ennemi : dégâts à l'entrée puis toutes les damageInterval secondes tant qu'il reste dedans, sans téléportation.
// S'il meurt dans les pics, son butin apparaît au respawnPoint (sinon il serait inaccessible).
public class Spikes : MonoBehaviour
{
    private PlayerHealth playerHealth;
    public Transform respawnPoint;
    private float damage = 30f;
    [Tooltip("Temps entre deux dégâts pour un ennemi qui reste dans les pics")]
    public float damageInterval = 1f;

    // Ennemis dans les pics → temps avant le prochain dégât (et nombre de colliders dedans)
    private readonly Dictionary<IDamageable, (float timer, int colliders)> enemies = new();
    private readonly List<IDamageable> buffer = new();

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerHealth = other.GetComponent<PlayerHealth>();
            playerHealth.TakeUndodgeableDamage(damage);
            other.gameObject.transform.position = respawnPoint.position;
            return;
        }

        var enemy = other.GetComponentInParent<IDamageable>();
        // Colliders enfants du joueur sans le tag Player : déjà traité par son collider principal
        if (enemy == null || enemy is PlayerHealth) return;

        if (enemies.TryGetValue(enemy, out var entry))
        {
            enemies[enemy] = (entry.timer, entry.colliders + 1);
            return;
        }

        // Le butin doit être posé avant les dégâts : le coup peut être mortel
        SetLootDropPoint(enemy, respawnPoint);
        enemies[enemy] = (damageInterval, 1);
        DamageEnemy(enemy);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) return;

        var enemy = other.GetComponentInParent<IDamageable>();
        if (enemy == null || !enemies.TryGetValue(enemy, out var entry)) return;

        if (entry.colliders > 1)
        {
            enemies[enemy] = (entry.timer, entry.colliders - 1);
            return;
        }

        enemies.Remove(enemy);
        SetLootDropPoint(enemy, null);
    }

    private void Update()
    {
        if (enemies.Count == 0) return;

        buffer.Clear();
        buffer.AddRange(enemies.Keys);
        foreach (var enemy in buffer)
        {
            // Ennemi détruit (mort) entre-temps
            if (enemy is Object obj && obj == null)
            {
                enemies.Remove(enemy);
                continue;
            }

            var entry = enemies[enemy];
            entry.timer -= Time.deltaTime;
            if (entry.timer <= 0f)
            {
                entry.timer += damageInterval;
                enemies[enemy] = entry;
                DamageEnemy(enemy);
            }
            else
            {
                enemies[enemy] = entry;
            }
        }
    }

    private void DamageEnemy(IDamageable enemy)
    {
        enemy.ApplyDamage(new DamageData(amount: damage, type: DamageType.Physical, source: gameObject));
    }

    private static void SetLootDropPoint(IDamageable enemy, Transform point)
    {
        if (enemy is Component component && component.TryGetComponent(out EnemyLoot loot))
            loot.dropPointOverride = point;
    }
}
