using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    private PlayerUI playerUI;
    public float maxLife = 250f;
    public float life;
    public int maxPotions = 2;
    private int potionsCount;
    private float potionHeal = 70f;
    public bool invincible = false;
    private bool isDead = false;
    // Invincibilité après un coup (le sprite clignote pendant ce temps)
    private const float HurtInvincibility = 0.3f;

    private Animator animator;
    private Rigidbody2D rb;
    private CharacterController2D characterController;
    private Endurance endurance;

    private void Awake()
    {
        playerUI = GetComponent<PlayerUI>();
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        characterController = GetComponent<CharacterController2D>();
        endurance = GetComponent<Endurance>();
        life = maxLife;
        potionsCount = maxPotions;
    }

    private void Start()
    {
        // Après une mort, la scène est rechargée : on réapparaît au dernier checkpoint
        if (RespawnPoint.TryGet(out Vector3 respawnPosition))
        {
            transform.position = respawnPosition;
            rb.linearVelocity = Vector2.zero;
        }
        playerUI.UpdatePotionsCount(potionsCount);
    }

    public void ApplyDamage(DamageData damage)
    {
        if (invincible) return;
        var blocker = GetComponent<PlayerBlock>();
        characterController.SetCanMove(true);
        HitAnimationManager(blocker);

        if (blocker != null && blocker.isParrying && damage.source.CompareTag("Enemy"))
        {
            if (damage.source.TryGetComponent(out IDamageable damageable))
            {
                damageable.ApplyParry();
            }
            blocker.ResetParryCooldown();
            GameFeel.Parry(gameObject, damage.source);
            return; // bloqué parfaitement, donc aucun dégât
        }
        if (blocker != null) blocker.CancelParryAnimation();
        float finalDamage = CalculateDamageAmount(damage, blocker);

        life -= finalDamage;

        int directionX = (transform.position.x - damage.source.transform.position.x) > 0 ? 1 : -1;
        Vector2 direction = new Vector2(0.75f * directionX, 0.25f);

        rb.linearVelocity = Vector2.zero;
        rb.AddForce(direction * damage.knockback, ForceMode2D.Impulse);

        if (life <= 0)
        {
            StartCoroutine(WaitToDie(damage.source));
        }
        else
        {
            if (blocker != null && blocker.IsBlocking) GameFeel.PlayerBlock(gameObject, damage.source);
            else GameFeel.PlayerHurt(gameObject, damage.source, HurtInvincibility);
            StartCoroutine(Stun(0.25f));
            StartCoroutine(MakeInvincible(HurtInvincibility));
        }

        //Change la barre de vie
        playerUI.UpdateHealth(life, maxLife);
    }

    private float CalculateDamageAmount(DamageData damage, PlayerBlock blocker)
    {
        float finalDamage = damage.amount;
        if (blocker != null && blocker.IsBlocking)
        {
            finalDamage = blocker.ModifyDamage(damage.amount); // On réduit les dégâts si le joueur bloque
            GetComponent<Endurance>().UseEndurance(20);
        }
        finalDamage = finalDamage * (1 - GetDamageReduction(damage.type));

        //Sécurité
        if (finalDamage <= 0f) finalDamage = 0f;

        Debug.Log($"Le joueur à subi {finalDamage} points de dégâts");
        return finalDamage;
    }

    // Part des dégâts d'un type absorbée par l'équipement (0.03 = 3 %), aussi affichée dans le panneau des stats
    public float GetDamageReduction(DamageType type)
    {
        return Mathf.Sqrt(GetTotalResistance(type)) * 0.03f;
    }

    // Somme des résistances des items équipés pour un type de dégâts
    public float GetTotalResistance(DamageType type)
    {
        PlayerInventory playerInventory = GetComponent<PlayerInventory>();
        float resistance = 0f;
        foreach (var kvp in playerInventory.GetEquipped()) // kvp = KeyValuePair<EquipmentSlot, InventoryItem>
        {
            InventoryItem item = kvp.Value;
            if (item != null && item.itemData is EquipmentData equipment)
            {
                switch (type)
                {
                    case DamageType.Physical:
                        resistance += equipment.physicalResistance;
                        break;
                    case DamageType.Fire:
                        resistance += equipment.fireResistance;
                        break;
                    case DamageType.Lightning:
                        resistance += equipment.lightningResistance;
                        break;
                    case DamageType.Ice:
                        resistance += equipment.iceResistance;
                        break;
                }
            }
        }
        return resistance;
    }

    private void HitAnimationManager(PlayerBlock blocker)
    {
        if (blocker != null && blocker.IsBlocking)
        {
            animator.SetTrigger("HitWhileBlocking");
        }
        else if (blocker != null && blocker.isParrying)
        {
            
        }
        else
        {
            animator.SetBool("Hit", true);
            if (blocker != null) blocker.ResetParryCooldownAfterHit();
        }
    }

    private IEnumerator WaitToDie(GameObject killer)
    {
        // Les pics infligent des dégâts même pendant l'invincibilité : une seule mort
        if (isDead) yield break;
        isDead = true;
        GameFeel.PlayerDeath(gameObject, killer);
        animator.SetBool("IsDead", true);
        invincible = true;
        if (characterController != null)
        {
            characterController.enabled = false;
        }
        GetComponent<PlayerAttackController>().enabled = false;
        GetComponent<CharacterController2D>().SetCanMove(false);
        yield return new WaitForSeconds(0.4f);
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
        yield return new WaitForSeconds(0.7f);
        // Fondu au noir en temps réel (le ralenti de la mort ne l'allonge pas), rouvert après le rechargement
        GameFeel.FadeToBlack(GameFeel.Settings.deathFadeOutDuration);
        yield return new WaitForSecondsRealtime(GameFeel.Settings.deathFadeOutDuration);
        // Inventaire, niveau, coffres et portes sont gardés : seuls les ennemis réapparaissent
        SaveGame.Save();
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
    }

    private IEnumerator Stun(float duration)
    {
        characterController.enabled = false;
        yield return new WaitForSeconds(duration);
        characterController.enabled = true;
    }

    private IEnumerator MakeInvincible(float duration)
    {
        invincible = true;
        yield return new WaitForSeconds(duration);
        invincible = false;
    }

    public void UseHealthPotion()
    {
        if (life < maxLife && potionsCount > 0)
        {
            Heal(potionHeal);
            HealEffect.Spawn(this);
            potionsCount--;
            playerUI.UpdatePotionsCount(potionsCount);
        }
    }

    public void Heal(float amount)
    {
        if (life < maxLife)
        {
            life += amount;
            if (life > maxLife)
            {
                life = maxLife;
            }
            playerUI.UpdateHealth(life, maxLife);
        }
    }

    // Repos au checkpoint : PV et potions au max
    public void RestoreToMax()
    {
        life = maxLife;
        potionsCount = maxPotions;
        playerUI.UpdateHealth(life, maxLife);
        playerUI.UpdatePotionsCount(potionsCount);
    }

    public void TakeUndodgeableDamage(float amount)
    {
        if (isDead) return;
        life -= amount;
        playerUI.UpdateHealth(life, maxLife);
        if (life <= 0)
        {
            StartCoroutine(WaitToDie(null));
        }
        else
        {
            GameFeel.PlayerHurt(gameObject, null, HurtInvincibility);
        }
    }
    public void ApplyParry() { }
}
