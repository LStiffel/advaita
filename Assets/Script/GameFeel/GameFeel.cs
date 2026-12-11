using UnityEngine;

// Game feel ("juice") : hitstop, ralenti, tremblement de caméra, flash, étincelles, poussière et sons, au même endroit.
// Réglages : Resources/GameFeel/GameFeelSettings.asset (valeurs par défaut si l'asset manque).
// Rien à placer dans la scène : GameFeelRunner et HitFlash s'ajoutent tout seuls.
//
// Préréglages : GameFeel.PlayerHit(point, direction)   coup du joueur qui touche (MeleeAttack)
//               GameFeel.EnemyHurt(this)               flash de l'ennemi qui encaisse (dans son ApplyDamage)
//               GameFeel.Parry(player, attacker)        parade réussie (PlayerHealth)
//               GameFeel.Jump / DoubleJump / WallJump / Land / Dash   (CharacterController2D)
//               GameFeel.EnemyDeath(this, deathDelay)  mort d'un ennemi (TutorialEnemy) ; LootPop(drop) (EnemyLoot)
//               GameFeel.PlayerHurt / PlayerBlock / PlayerDeath, FadeToBlack   (PlayerHealth)
//               GameFeel.ChestOpen(this)               ouverture d'un coffre (Chest)
//               GameFeel.CheckpointCharge / CheckpointActivate / CheckpointRest   (Checkpoint)
//               GameFeel.LootCollect(this, player)     butin ramassé (LootPickup)
//               GameFeel.LevelUp(player, level)        montée de niveau + bandeau LEVEL UP! (PlayerStats)
// Briques :     HitStop, SlowMotion, Shake, Flash, Sparks, Glints, Squash, Dust, Blink, Vignette, PlaySfx, Chime
public static class GameFeel
{
    private static GameFeelSettings settings;
    private static Material flashMaterial;

    public static GameFeelSettings Settings
    {
        get
        {
            if (settings == null)
            {
                settings = Resources.Load<GameFeelSettings>("GameFeel/GameFeelSettings");
                if (settings == null) settings = ScriptableObject.CreateInstance<GameFeelSettings>();
            }
            return settings;
        }
    }

    // Matériau non éclairé qui dessine la silhouette d'un sprite dans la couleur du SpriteRenderer
    public static Material FlashMaterial
    {
        get
        {
            if (flashMaterial == null)
            {
                Shader shader = Resources.Load<Shader>("GameFeel/SpriteFlash");
                if (shader == null)
                {
                    // Sans le shader, on garde au moins une teinte (pas une vraie silhouette blanche)
                    Debug.LogWarning("GameFeel : shader Resources/GameFeel/SpriteFlash introuvable");
                    shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                }
                flashMaterial = new Material(shader) { name = "GameFeel Flash", hideFlags = HideFlags.DontSave };
            }
            return flashMaterial;
        }
    }

    // ---------- Préréglages ----------

    // Le coup du joueur touche un ennemi. direction = du joueur vers l'ennemi.
    // Appelé une fois par ennemi touché : gel, tremblement et son ne se cumulent pas.
    public static void PlayerHit(Vector2 point, Vector2 direction)
    {
        GameFeelSettings s = Settings;
        HitStop(s.hitStop);
        Shake(s.hitShakePixels, s.hitShakeDuration);
        Sparks(point, direction, 70f, s.hitSparkCount, 5f, s.hitSparkColor);
        PlaySfx(s.hitClip, s.hitVolume);
    }

    // Un ennemi encaisse des dégâts, quelle qu'en soit la source
    public static void EnemyHurt(Component enemy)
    {
        Flash(enemy, Settings.hitFlashColor, Settings.hitFlashDuration);
    }

    // Parade réussie : plus fort qu'un coup normal, c'est le moment à récompenser
    public static void Parry(GameObject player, GameObject attacker)
    {
        GameFeelSettings s = Settings;
        Vector2 playerCenter = Center(player);
        Vector2 attackerCenter = attacker != null ? Center(attacker) : playerCenter;
        Vector2 toAttacker = new Vector2(Mathf.Sign(attackerCenter.x - playerCenter.x), 0f);
        // Point de choc : devant le joueur, à hauteur de poitrine
        Vector2 point = playerCenter + toAttacker * 0.4f;

        HitStop(s.parryStop);
        Shake(s.parryShakePixels, s.parryShakeDuration);
        Flash(player, s.parryPlayerFlashColor, s.parryFlashDuration);
        if (attacker != null) Flash(attacker, s.parryEnemyFlashColor, s.parryFlashDuration);
        Sparks(point, Vector2.up, 360f, s.parryRingCount, 4f, s.parrySparkColor);
        Sparks(point, toAttacker, 50f, s.parrySparkCount, 8f, s.parrySparkColor);
        PlaySfx(s.parryClip, s.parryVolume, s.parryPitch);
    }

    // Départ d'un saut au sol : étirement, poussière des deux côtés des pieds
    public static void Jump(Component character)
    {
        GameFeelSettings s = Settings;
        Squash(character, s.jumpStretch, s.squashDuration);
        Dust(character, s.jumpDustCount, 0f, 2.5f);
        PlaySfx(s.jumpClip, s.jumpVolume);
    }

    // Double saut en l'air : étirement plus léger, petite bouffée sous les pieds
    public static void DoubleJump(Component character)
    {
        GameFeelSettings s = Settings;
        Squash(character, s.doubleJumpStretch, s.squashDuration);
        Dust(character, Mathf.Max(1, s.jumpDustCount / 2), 0f, 1.5f);
        PlaySfx(s.jumpClip, s.jumpVolume * 0.8f, 1.15f);
    }

    // Saut depuis un mur : wallSide = côté du mur (1 = droite), la poussière part du mur vers l'extérieur
    public static void WallJump(Component character, float wallSide)
    {
        GameFeelSettings s = Settings;
        Squash(character, s.jumpStretch, s.squashDuration);
        if (Body(character, out Collider2D body))
        {
            Bounds b = body.bounds;
            Vector2 wallPoint = new Vector2(wallSide > 0f ? b.max.x : b.min.x, b.center.y);
            Dust(character, wallPoint, s.jumpDustCount, -Mathf.Sign(wallSide), 2.5f);
        }
        PlaySfx(s.jumpClip, s.jumpVolume);
    }

    // Atterrissage : plus la chute est rapide, plus le perso s'écrase et plus il y a de poussière
    public static void Land(Component character, float fallSpeed)
    {
        GameFeelSettings s = Settings;
        if (fallSpeed < s.landMinSpeed) return;

        float strength = Mathf.InverseLerp(s.landMinSpeed, s.landMaxSpeed, fallSpeed);
        float squash = Mathf.Lerp(s.landSquashMin, s.landSquashMax, strength);
        Squash(character, new Vector2(1f + squash, 1f - squash), s.squashDuration);
        Dust(character, Mathf.RoundToInt(Mathf.Lerp(s.landDustMin, s.landDustMax, strength)), 0f, Mathf.Lerp(2f, 4.5f, strength));
        if (strength >= s.landShakeThreshold) Shake(1f, 0.1f);
        PlaySfx(s.landClip, s.landVolume * Mathf.Lerp(0.6f, 1f, strength));
    }

    // Mort d'un ennemi : gel plus long, éclat d'étincelles, puis le corps clignote et part en poussière.
    // lifetime = délai avant son Destroy (0 = pas de disparition en poussière). À appeler avant de couper son collider.
    public static void EnemyDeath(Component enemy, float lifetime)
    {
        if (enemy == null) return;
        GameFeelSettings s = Settings;
        Vector2 center = Center(enemy.gameObject);

        HitStop(s.enemyDeathStop);
        Shake(s.enemyDeathShakePixels, s.enemyDeathShakeDuration);
        Flash(enemy, s.hitFlashColor, s.enemyDeathFlashDuration);
        Sparks(center, Vector2.up, 360f, s.enemyDeathSparkCount / 2, 5f, s.enemyDeathSparkColor);
        Sparks(center, Vector2.up, 140f, s.enemyDeathSparkCount - s.enemyDeathSparkCount / 2, 8f, s.enemyDeathSparkColor);
        Dust(enemy, s.landDustMax, 0f, 3.5f);
        PlaySfx(s.enemyDeathClip, s.enemyDeathVolume, s.enemyDeathPitch);

        SpriteRenderer spriteRenderer = enemy.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null && lifetime > 0f) DeathVanish.Play(spriteRenderer, lifetime, s.enemyVanishBlink);
    }

    // Butin qui tombe d'un ennemi : il jaillit (étiré) avec quelques étincelles dorées
    public static void LootPop(GameObject loot)
    {
        if (loot == null) return;
        GameFeelSettings s = Settings;
        Squash(loot.transform, s.lootPopStretch, s.squashDuration * 1.5f);
        SpriteRenderer spriteRenderer = loot.GetComponentInChildren<SpriteRenderer>();
        Vector2 center = spriteRenderer != null ? (Vector2)spriteRenderer.bounds.center : (Vector2)loot.transform.position;
        Sparks(center, Vector2.up, 360f, 8, 3f, s.lootSparkColor);
    }

    // Le joueur encaisse un coup (source = l'attaquant, null pour un piège) : flash rouge, vignette, clignotement
    public static void PlayerHurt(GameObject player, GameObject source, float invincibility)
    {
        if (player == null) return;
        GameFeelSettings s = Settings;
        HitStop(s.hurtStop);
        Shake(s.hurtShakePixels, s.hurtShakeDuration);
        Flash(player, s.hurtFlashColor, s.hurtFlashDuration);
        HurtSparks(player, source, s.hurtSparkCount);
        Vignette(s.hurtVignetteColor, s.hurtVignetteDuration);
        Blink(player.transform, invincibility);
        PlaySfx(s.hurtClip, s.hurtVolume, s.hurtPitch);
    }

    // Coup encaissé en garde (sans parade) : choc sec et étincelles vers l'attaquant, pas de rouge
    public static void PlayerBlock(GameObject player, GameObject attacker)
    {
        if (player == null) return;
        GameFeelSettings s = Settings;
        Vector2 playerCenter = Center(player);
        Vector2 toAttacker = attacker != null ? new Vector2(Mathf.Sign(Center(attacker).x - playerCenter.x), 0f) : Vector2.up;

        HitStop(s.blockStop);
        Shake(s.blockShakePixels, s.blockShakeDuration);
        Sparks(playerCenter + toAttacker * 0.4f, toAttacker, 60f, s.blockSparkCount, 6f, s.blockSparkColor);
        PlaySfx(s.hitClip, s.blockVolume, s.blockPitch);
    }

    // Coup fatal sur le joueur : gros gel, ralenti, vignette longue. Le fondu au noir se lance avec FadeToBlack.
    public static void PlayerDeath(GameObject player, GameObject killer)
    {
        if (player == null) return;
        GameFeelSettings s = Settings;
        HitStop(s.playerDeathStop);
        SlowMotion(s.playerDeathSlowScale, s.playerDeathSlowDuration);
        Shake(s.playerDeathShakePixels, s.playerDeathShakeDuration);
        Flash(player, s.hurtFlashColor, s.hurtFlashDuration * 2f);
        HurtSparks(player, killer, s.hurtSparkCount * 2);
        Vignette(s.hurtVignetteColor, s.playerDeathVignetteDuration);
        PlaySfx(s.hurtClip, s.hurtVolume, s.playerDeathPitch);
    }

    // Départ d'un dash : étirement à l'horizontale, images fantômes, poussière si au sol.
    // direction = 1 vers la droite, -1 vers la gauche ; duration = durée du dash
    public static void Dash(Component character, float direction, float duration, bool grounded)
    {
        if (character == null) return;
        GameFeelSettings s = Settings;
        Squash(character, s.dashStretch, s.squashDuration);
        SpriteRenderer spriteRenderer = character.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null)
            Afterimage.Get(spriteRenderer).Play(duration, s.dashGhostInterval, s.dashGhostLifetime, s.dashGhostColor);
        if (grounded) Dust(character, s.dashDustCount, -Mathf.Sign(direction), 3f);
        PlaySfx(s.dashClip, s.dashVolume);
    }

    // Ouverture d'un coffre : son de bois tout de suite, puis quand le couvercle saute (chestLidDelay) :
    // petit gel, flash doré, gerbe d'étincelles, paillettes qui montent et son de récompense.
    // Pas de squash : l'animation Cainos du coffre a déjà le sien.
    public static void ChestOpen(Component chest)
    {
        if (chest == null) return;
        GameFeelSettings s = Settings;
        PlaySfx(s.chestOpenClip, s.chestOpenVolume, s.chestOpenPitch);

        GameFeelRunner.Instance.After(s.chestLidDelay, () =>
        {
            if (chest == null) return;
            SpriteRenderer spriteRenderer = chest.GetComponentInChildren<SpriteRenderer>();
            Bounds b = spriteRenderer != null ? spriteRenderer.bounds : new Bounds(chest.transform.position, Vector3.one);
            // Ouverture du coffre : haut de la caisse, sous le couvercle
            Vector2 mouth = new Vector2(b.center.x, b.center.y + b.extents.y * 0.3f);

            HitStop(s.chestStop);
            Shake(s.chestShakePixels, s.chestShakeDuration);
            Flash(chest, s.chestFlashColor, s.chestFlashDuration);
            Sparks(mouth, Vector2.up, 120f, s.chestSparkCount, 7f, s.chestSparkColor);
            Glints(mouth + Vector2.up * 0.2f, new Vector2(b.size.x * 0.7f, 0.3f), s.chestGlintCount, 1.2f, s.chestGlintLifetime, s.chestSparkColor);
            PlaySfx(s.chestRewardClip, s.chestRewardVolume, s.chestRewardPitch);
        });
    }

    // Début de l'activation d'un checkpoint, pendant que les flammes se rassemblent : souffle grave
    public static void CheckpointCharge(Component checkpoint)
    {
        if (checkpoint == null) return;
        GameFeelSettings s = Settings;
        PlaySfx(s.checkpointChargeClip, s.checkpointChargeVolume, s.checkpointChargePitch);
    }

    // Les flammes du checkpoint explosent et passent au bleu (burstPoint = centre de l'explosion) :
    // gel, secousse, flash bleu du checkpoint et du joueur, anneau d'étincelles, paillettes qui montent,
    // bords de l'écran bleutés, coup sourd et carillon montant
    public static void CheckpointActivate(Component checkpoint, Vector2 burstPoint, GameObject player)
    {
        if (checkpoint == null) return;
        GameFeelSettings s = Settings;
        SpriteRenderer spriteRenderer = checkpoint.GetComponentInChildren<SpriteRenderer>();
        Bounds b = spriteRenderer != null ? spriteRenderer.bounds : new Bounds(checkpoint.transform.position, Vector3.one);

        HitStop(s.checkpointStop);
        Shake(s.checkpointShakePixels, s.checkpointShakeDuration);
        Flash(checkpoint, s.checkpointFlashColor, s.checkpointFlashDuration);
        Flash(player, s.checkpointFlashColor, s.checkpointFlashDuration);
        Sparks(burstPoint, Vector2.up, 360f, s.checkpointSparkCount / 2, 4f, s.checkpointColor);
        Sparks(burstPoint, Vector2.up, 120f, s.checkpointSparkCount - s.checkpointSparkCount / 2, 7f, s.checkpointColor);
        Glints(b.center, new Vector2(b.size.x * 1.5f, b.size.y * 0.8f), s.checkpointGlintCount, 1f, s.checkpointGlintLifetime, s.checkpointColor);
        Vignette(s.checkpointVignetteColor, s.checkpointVignetteDuration);
        PlaySfx(s.checkpointBurstClip, s.checkpointBurstVolume, s.checkpointBurstPitch);
        Chime(s.checkpointChimeClip, s.checkpointChimeVolume, s.checkpointChimePitches, s.checkpointChimeInterval);
    }

    // Repos au checkpoint : le jeu se met en pause juste après, donc seulement ce qui vit en temps réel
    // (flash bleu du joueur et une note douce)
    public static void CheckpointRest(GameObject player)
    {
        GameFeelSettings s = Settings;
        Flash(player, s.checkpointFlashColor, s.checkpointRestFlashDuration);
        PlaySfx(s.checkpointChimeClip, s.checkpointChimeVolume, s.checkpointRestPitch);
    }

    // Butin ramassé : petite gerbe dorée et une note sur place, puis une copie du sprite file vers le joueur ;
    // à l'arrivée, flash doré du joueur, paillettes et une note plus aiguë
    public static void LootCollect(Component loot, GameObject player)
    {
        if (loot == null) return;
        GameFeelSettings s = Settings;
        SpriteRenderer spriteRenderer = loot.GetComponentInChildren<SpriteRenderer>();
        Vector2 center = spriteRenderer != null ? (Vector2)spriteRenderer.bounds.center : (Vector2)loot.transform.position;

        Sparks(center, Vector2.up, 360f, s.pickupSparkCount, 3f, s.lootSparkColor);
        PlaySfx(s.pickupClip, s.pickupVolume, s.pickupPitch);
        if (spriteRenderer == null || player == null) return;

        Vector3 toCenter = (Vector3)Center(player) - player.transform.position;
        CollectFly.Spawn(spriteRenderer, player.transform, toCenter, s.pickupFlyDuration, () =>
        {
            if (player == null) return;
            Flash(player, s.pickupFlashColor, s.pickupFlashDuration);
            Glints(Center(player), new Vector2(0.6f, 0.8f), s.pickupGlintCount, 1f, 0.7f, s.lootSparkColor);
            PlaySfx(s.pickupClip, s.pickupVolume, s.pickupArrivePitch);
        });
    }

    // Montée de niveau : gel, secousse, flash doré du joueur, anneau et gerbe d'étincelles, colonne de paillettes,
    // bords de l'écran dorés, coup sourd et fanfare montante ; le bandeau "LEVEL UP!" tombe du haut de l'écran
    public static void LevelUp(GameObject player, int level)
    {
        GameFeelSettings s = Settings;
        if (player != null)
        {
            Vector2 center = Center(player);
            Flash(player, s.levelUpFlashColor, s.levelUpFlashDuration);
            Sparks(center, Vector2.up, 360f, s.levelUpSparkCount / 2, 5f, s.levelUpColor);
            Sparks(center, Vector2.up, 70f, s.levelUpSparkCount - s.levelUpSparkCount / 2, 9f, s.levelUpColor);
            Glints(center, new Vector2(0.9f, 1.2f), s.levelUpGlintCount, 1.4f, s.levelUpGlintLifetime, s.levelUpColor);
        }
        HitStop(s.levelUpStop);
        Shake(s.levelUpShakePixels, s.levelUpShakeDuration);
        Vignette(s.levelUpVignetteColor, s.levelUpVignetteDuration);
        PlaySfx(s.levelUpBurstClip, s.levelUpBurstVolume, s.levelUpBurstPitch);
        Chime(s.levelUpChimeClip, s.levelUpChimeVolume, s.levelUpChimePitches, s.levelUpChimeInterval);
        LevelUpBanner.Show(level);
    }

    // ---------- Briques ----------

    // Paillettes qui montent en scintillant depuis une zone (area = largeur, hauteur)
    public static void Glints(Vector2 position, Vector2 area, int count, float riseSpeed, float lifetime, Color color)
        => global::Glints.Spawn(position, area, count, riseSpeed, lifetime, color);

    // Ralenti à scale, qui revient progressivement à la normale en duration secondes réelles
    public static void SlowMotion(float scale, float duration) => GameFeelRunner.Instance.SlowMotion(scale, duration);

    // Bords de l'écran teintés de color (alpha = intensité), qui s'effacent en duration secondes réelles
    public static void Vignette(Color color, float duration) => GameFeelRunner.Instance.Overlay.Vignette(color, duration);

    // Fondu au noir en secondes réelles. Après un rechargement de scène, l'écran se rouvre tout seul.
    public static void FadeToBlack(float duration) => GameFeelRunner.Instance.Overlay.Fade(1f, duration);

    // Clignotement du sprite de la cible (invincibilité), en temps normal
    public static void Blink(Component target, float duration)
    {
        if (target == null || duration <= 0f) return;
        SpriteRenderer spriteRenderer = target.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null) return;
        global::Blink.Get(spriteRenderer).Play(duration, Settings.hurtBlinkRate);
    }

    // Déforme le sprite de la cible (x = largeur, y = hauteur) puis le ramène à sa forme, ancré aux pieds
    public static void Squash(Component target, Vector2 scale, float duration)
    {
        if (target == null) return;
        SpriteRenderer spriteRenderer = target.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null) return;
        SquashStretch.Get(spriteRenderer).Play(scale, duration);
    }

    // Poussière aux pieds de la cible, devant son sprite
    public static void Dust(Component character, int count, float side, float speed)
    {
        if (character == null) return;
        Vector2 feet = Body(character, out Collider2D body)
            ? new Vector2(body.bounds.center.x, body.bounds.min.y)
            : (Vector2)character.transform.position;
        Dust(character, feet, count, side, speed);
    }

    private static void Dust(Component character, Vector2 position, int count, float side, float speed)
    {
        SpriteRenderer spriteRenderer = character.GetComponentInChildren<SpriteRenderer>();
        int layer = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
        int order = spriteRenderer != null ? spriteRenderer.sortingOrder + 1 : 0;
        DustPuff.Spawn(position, count, side, speed, layer, order);
    }

    // Gèle le jeu quelques centièmes de seconde (rien pendant une pause)
    public static void HitStop(float duration) => GameFeelRunner.Instance.HitStop(duration);

    // Secoue la caméra de quelques pixels de jeu, en diminuant sur la durée
    public static void Shake(float pixels, float duration) => GameFeelRunner.Instance.Shake(pixels, duration);

    // Silhouette colorée sur le premier SpriteRenderer de la cible (elle-même ou ses enfants)
    public static void Flash(Component target, Color color, float duration)
    {
        if (target == null) return;
        SpriteRenderer spriteRenderer = target.GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer == null) return;
        HitFlash.Get(spriteRenderer).Play(color, duration);
    }

    public static void Flash(GameObject target, Color color, float duration)
    {
        if (target != null) Flash(target.transform, color, duration);
    }

    public static void Sparks(Vector2 point, Vector2 direction, float spreadDegrees, int count, float speed, Color color)
        => SparkBurst.Spawn(point, direction, spreadDegrees, count, speed, color);

    // Son d'effet, au volume du canal Effects du menu Sound
    public static void PlaySfx(AudioClip clip, float volume = 1f, float pitch = 1f)
        => GameFeelRunner.Instance.PlaySfx(clip, volume, pitch);

    // Suite de notes du même son, une par pitch, espacées de interval secondes réelles (pas freinées par un hitstop)
    public static void Chime(AudioClip clip, float volume, float[] pitches, float interval)
    {
        if (clip == null || pitches == null) return;
        for (int i = 0; i < pitches.Length; i++)
        {
            float pitch = pitches[i];
            GameFeelRunner.Instance.AfterRealtime(interval * i, () => PlaySfx(clip, volume, pitch));
        }
    }

    // Gerbe rouge qui part du côté de l'attaquant, dans le sens du recul (vers le haut sans attaquant)
    private static void HurtSparks(GameObject player, GameObject source, int count)
    {
        Vector2 center = Center(player);
        Vector2 away = source != null ? new Vector2(Mathf.Sign(center.x - Center(source).x), 0f) : Vector2.up;
        Sparks(center - away * 0.25f, away, 80f, count, 5f, Settings.hurtSparkColor);
    }

    // Centre du corps (collider solide si possible, sinon le pivot)
    private static Vector2 Center(GameObject go)
    {
        return Body(go.transform, out Collider2D body) ? (Vector2)body.bounds.center : (Vector2)go.transform.position;
    }

    // Premier collider solide (pas trigger) de l'objet
    private static bool Body(Component target, out Collider2D body)
    {
        foreach (Collider2D col in target.GetComponents<Collider2D>())
        {
            if (!col.isTrigger)
            {
                body = col;
                return true;
            }
        }
        body = null;
        return false;
    }
}
