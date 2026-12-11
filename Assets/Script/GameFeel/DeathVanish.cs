using UnityEngine;

// Fin d'un ennemi mort : le corps clignote, puis disparaît dans un nuage de poussière juste avant d'être détruit
// (au lieu de disparaître d'un coup à la fin de l'animation de mort).
// Ajouté automatiquement par GameFeel.EnemyDeath, pas besoin de le mettre sur les prefabs.
public class DeathVanish : MonoBehaviour
{
    // Disparaît un peu avant le Destroy, pour que la poussière parte à coup sûr
    private const float Margin = 0.05f;
    private const float BlinkRate = 20f;

    private SpriteRenderer source;
    private float lifetime;
    private float blinkDuration;
    private float timer;
    private bool done;

    // lifetime = délai avant le Destroy de l'ennemi ; blink = durée du clignotement à la fin
    public static void Play(SpriteRenderer spriteRenderer, float lifetime, float blink)
    {
        DeathVanish vanish = spriteRenderer.gameObject.AddComponent<DeathVanish>();
        vanish.source = spriteRenderer;
        vanish.lifetime = lifetime;
        vanish.blinkDuration = blink;
    }

    // Temps normal, comme le Destroy(gameObject, deathDelay) de l'ennemi
    private void Update()
    {
        if (done || source == null) return;

        timer += Time.deltaTime;
        float remaining = lifetime - timer;
        if (remaining <= Margin)
        {
            done = true;
            Puff();
            source.enabled = false;
            return;
        }
        if (remaining <= blinkDuration)
            source.forceRenderingOff = (int)(timer * BlinkRate) % 2 == 1;
    }

    private void Puff()
    {
        GameFeelSettings s = GameFeel.Settings;
        Bounds b = source.bounds;
        GameFeel.Sparks(b.center, Vector2.up, 360f, 10, 3f, s.dustColor);
        DustPuff.Spawn(b.center, 10, 0f, 3f, source.sortingLayerID, source.sortingOrder + 1);
    }
}
