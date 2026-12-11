using UnityEngine;
using System.Collections;

// Ennemi du tutoriel (prefab Basic Soldier), configurable depuis l'Inspector :
// - Mannequin d'attaque : canAttack = false, canBeParried = false
// - Soldat de parade    : canAttack = true,  canBeParried = true
// - Soldat d'arène      : canAttack = true,  canChase = true (+ isImmortal), engagé par une CombatArea
// Animator attendu (Tools → Enemies → Setup Basic Soldier) : triggers Attack, Hit, ApplyParry, Die + bools Stunned, Running
public class TutorialEnemy : MonoBehaviour, IDamageable
{
    [Header("Vie")]
    public float maxHealth = 100f;
    [Tooltip("Prend les coups (popups, animation) mais ne perd jamais de PV")]
    public bool isImmortal = false;
    [Tooltip("Délai avant destruction, pour laisser jouer l'animation de mort")]
    public float deathDelay = 0.8f;

    [Header("Attaque")]
    public bool canAttack = false;
    [Tooltip("Temps entre deux attaques")]
    public float attackInterval = 2.5f;
    [Tooltip("Distance au joueur en dessous de laquelle le soldat attaque")]
    public float aggroDistance = 4f;
    public float baseDamage = 10f;
    public Transform attackCheck;
    public float attackRange = 0.9f;
    public DamageType damageType = DamageType.Physical;

    [Header("Poursuite")]
    [Tooltip("Suit le joueur tant qu'une CombatArea l'a engagé ; reste immobile tant qu'il n'est pas engagé")]
    public bool canChase = false;
    public float moveSpeed = 3f;
    [Tooltip("Distance horizontale au joueur à laquelle le soldat s'arrête de courir")]
    public float stopDistance = 1.5f;
    [Tooltip("Temps sans courir après un coup reçu, pour laisser le knockback le repousser")]
    public float hitStaggerDuration = 0.45f;

    [Header("Parade")]
    public bool canBeParried = false;
    public float stunDuration = 1f;
    public float parriedDamageMultiplier = 10f;

    private static readonly int AttackParam = Animator.StringToHash("Attack");
    private static readonly int HitParam = Animator.StringToHash("Hit");
    private static readonly int ApplyParryParam = Animator.StringToHash("ApplyParry");
    private static readonly int DieParam = Animator.StringToHash("Die");
    private static readonly int StunnedParam = Animator.StringToHash("Stunned");
    private static readonly int RunningParam = Animator.StringToHash("Running");
    private static readonly int AttackState = Animator.StringToHash("Attack");

    private Animator animator;
    private Rigidbody2D rb;
    private EnemyStats stats;
    private Transform player;
    private float currentHealth;
    private float damageTakenMultiplier = 1f;
    private float attackTimer;
    private bool isStunned = false;
    private bool isDead = false;
    private bool engaged;
    private bool isRunning = false;
    private float staggerTimer = 0f;
    private Coroutine stunCoroutine;

    private void Awake()
    {
        currentHealth = maxHealth;
        attackTimer = attackInterval;
        // Sans poursuite, le soldat est toujours actif ; avec, il attend que le joueur entre dans sa CombatArea
        engaged = !canChase;
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<EnemyStats>();
    }

    private void Start()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void Update()
    {
        if (!canAttack && !canChase) return;
        if (!engaged || isDead || isStunned || player == null || IsAttacking())
        {
            SetRunning(false);
            return;
        }

        FacePlayer();

        // Pas de course juste après un coup : sinon FixedUpdate écrase la vitesse horizontale du knockback
        // et il ne reste que la composante verticale (l'ennemi saute sur place au lieu de reculer)
        staggerTimer -= Time.deltaTime;
        SetRunning(canChase && staggerTimer <= 0f && Mathf.Abs(player.position.x - transform.position.x) > stopDistance);

        if (!canAttack) return;

        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f && Vector2.Distance(transform.position, player.position) <= aggroDistance)
        {
            attackTimer = attackInterval;
            SetRunning(false);
            animator.SetTrigger(AttackParam);
        }
    }

    private void FixedUpdate()
    {
        if (!isRunning || rb == null) return;

        float direction = Mathf.Sign(player.position.x - transform.position.x);
        rb.linearVelocity = new Vector2(direction * moveSpeed, rb.linearVelocity.y);
    }

    // Appelé par CombatArea quand le joueur entre dans la zone ou en sort
    public void SetEngaged(bool value)
    {
        engaged = value;
        if (!engaged) SetRunning(false);
    }

    private void SetRunning(bool value)
    {
        if (isRunning == value) return;
        isRunning = value;

        // À l'arrêt, on coupe l'élan horizontal (la gravité garde la main sur l'axe vertical)
        if (!isRunning && rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        if (animator != null) animator.SetBool(RunningParam, isRunning);
    }

    // Le sprite regarde vers la droite par défaut : on retourne l'objet entier pour que attackCheck suive
    private void FacePlayer()
    {
        float direction = player.position.x - transform.position.x;
        if (Mathf.Abs(direction) < 0.05f) return;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * Mathf.Sign(direction);
        transform.localScale = scale;
    }

    private bool IsAttacking()
    {
        return animator != null && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == AttackState;
    }

    // Appelé par un Animation Event sur la frame d'impact de Attack.anim
    public void OnAttackAnimationHit()
    {
        if (!canAttack || isStunned || isDead) return;
        DoAttack();
    }

    private void DoAttack()
    {
        Collider2D[] hitEntitys = Physics2D.OverlapCircleAll(attackCheck.position, attackRange);

        foreach (var entityCollider in hitEntitys)
        {
            if (!entityCollider.CompareTag("Player")) continue;

            if (entityCollider.TryGetComponent(out IDamageable damageable))
                damageable.ApplyDamage(new DamageData(amount: baseDamage, type: damageType, source: gameObject));
        }
    }

    public void ApplyDamage(DamageData damage)
    {
        if (isDead) return;

        // Infliger les dégâts
        float resistance = stats != null ? stats.GetResistance(damage.type) : 0f;
        float finalDamage = damage.amount * (1f - resistance) * damageTakenMultiplier;
        if (!isImmortal) currentHealth -= finalDamage;
        DamagePopup.Spawn(this, finalDamage, damage.type);
        GameFeel.EnemyHurt(this);

        // Appliquer le knockback (après l'arrêt de la course, qui remet la vitesse horizontale à zéro)
        SetRunning(false);
        staggerTimer = hitStaggerDuration;
        if (rb != null && damage.knockback > 0)
        {
            int directionX = (transform.position.x - damage.source.transform.position.x) > 0 ? 1 : -1;
            Vector2 direction = new Vector2(0.75f * directionX, 0.25f);
            rb.AddForce(direction * damage.knockback, ForceMode2D.Impulse);
        }

        Debug.Log($"{gameObject.name} a reçu {finalDamage} dégâts ({damage.type}), il lui reste {currentHealth} PV");

        if (currentHealth <= 0)
        {
            Die();
            return;
        }

        // Coup critique encaissé sans mourir : l'ennemi sort de l'étourdissement
        if (isStunned) EndStun();

        // Pas d'animation de coup pendant une attaque (le joueur doit parer, pas interrompre)
        if (animator != null && !IsAttacking())
            animator.SetTrigger(HitParam);
    }

    public void ApplyParry()
    {
        if (!canBeParried || isStunned || isDead) return;

        damageTakenMultiplier = parriedDamageMultiplier;
        if (animator != null) animator.SetTrigger(ApplyParryParam);
        stunCoroutine = StartCoroutine(StunCoroutine(stunDuration));
    }

    private IEnumerator StunCoroutine(float duration)
    {
        // L'Animator reste sur Parried tant que Stunned est vrai, quelle que soit la durée du clip
        isStunned = true;
        if (animator != null) animator.SetBool(StunnedParam, true);
        yield return new WaitForSeconds(duration);
        stunCoroutine = null;
        EndStun();
    }

    private void EndStun()
    {
        if (stunCoroutine != null)
        {
            StopCoroutine(stunCoroutine);
            stunCoroutine = null;
        }
        isStunned = false;
        if (animator != null) animator.SetBool(StunnedParam, false);
        damageTakenMultiplier = 1f;
        attackTimer = attackInterval;
    }

    private void Die()
    {
        isDead = true;
        SetRunning(false);
        Debug.Log($"{gameObject.name} est mort !");
        // Avant de couper le collider : les effets se placent sur le corps
        GameFeel.EnemyDeath(this, deathDelay);

        if (TryGetComponent(out EnemyLoot enemyLoot))
            enemyLoot.DropLoot();

        // Le corps ne bloque plus le joueur pendant l'animation de mort
        if (TryGetComponent(out Collider2D bodyCollider)) bodyCollider.enabled = false;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        if (animator != null) animator.SetTrigger(DieParam);
        Destroy(gameObject, deathDelay);
    }

    // Debug : zone d'attaque (rouge) et distance d'aggro (jaune)
    private void OnDrawGizmosSelected()
    {
        if (attackCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(attackCheck.position, attackRange);
        }
        if (canAttack)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, aggroDistance);
        }
    }
}
