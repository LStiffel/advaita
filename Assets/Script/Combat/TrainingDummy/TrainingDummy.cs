using UnityEngine;

// Mannequin d'entraînement : encaisse les coups du joueur comme un ennemi (résistances via EnemyStats,
// nombre de dégâts via DamagePopup) mais ne meurt jamais, ne bouge pas et ne bloque pas le joueur.
// Prefab attendu : tag "Enemy" (sinon MeleeAttack l'ignore) + Collider2D en trigger, sans Rigidbody2D.
// L'animation de coup est jouée par code à partir des frames du sprite sheet, pas besoin d'Animator.
[RequireComponent(typeof(SpriteRenderer))]
public class TrainingDummy : MonoBehaviour, IDamageable
{
    [Header("Animation")]
    public Sprite idleSprite;
    public Sprite[] hitFrames;
    public float hitFrameRate = 14f;

    private SpriteRenderer spriteRenderer;
    private EnemyStats stats;
    private float hitTimer = -1f;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        stats = GetComponent<EnemyStats>();
        if (idleSprite != null) spriteRenderer.sprite = idleSprite;
    }

    private void Update()
    {
        if (hitTimer < 0f) return;

        hitTimer += Time.deltaTime;
        int frame = Mathf.FloorToInt(hitTimer * hitFrameRate);
        if (frame >= hitFrames.Length)
        {
            hitTimer = -1f;
            spriteRenderer.sprite = idleSprite;
            return;
        }
        spriteRenderer.sprite = hitFrames[frame];
    }

    public void ApplyDamage(DamageData damage)
    {
        // Même calcul que les ennemis, sans PV ni knockback
        float resistance = stats != null ? stats.GetResistance(damage.type) : 0f;
        float finalDamage = damage.amount * (1f - resistance);
        DamagePopup.Spawn(this, finalDamage, damage.type);
        GameFeel.EnemyHurt(this);

        Debug.Log($"{gameObject.name} a reçu {finalDamage} dégâts ({damage.type})");

        PlayHit();
    }

    // Un mannequin ne se pare pas
    public void ApplyParry() { }

    // L'orientation vient du scale X du mannequin (négatif = tourné vers la gauche), on n'y touche pas
    private void PlayHit()
    {
        if (hitFrames == null || hitFrames.Length == 0) return;

        // Chaque coup relance l'animation depuis le début
        hitTimer = 0f;
        spriteRenderer.sprite = hitFrames[0];
    }
}
