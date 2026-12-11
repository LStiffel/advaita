using UnityEngine;

// Clignotement d'un sprite pendant l'invincibilité après un coup : le joueur voit qu'il ne peut pas être retouché.
// Joue sur l'alpha de la couleur (SquashStretch recopie la couleur, donc le clignotement suit la copie déformée).
// Ajouté automatiquement par GameFeel.Blink, pas besoin de le mettre sur les prefabs.
[DisallowMultipleComponent]
public class Blink : MonoBehaviour
{
    // Alpha du sprite dans la phase "éteinte" (pas 0 : on garde le perso lisible)
    private const float HiddenAlpha = 0.25f;

    private SpriteRenderer source;
    private float duration;
    private float rate;
    private float baseAlpha;
    private float timer = -1f;

    public static Blink Get(SpriteRenderer spriteRenderer)
    {
        if (!spriteRenderer.TryGetComponent(out Blink blink))
        {
            blink = spriteRenderer.gameObject.AddComponent<Blink>();
            blink.source = spriteRenderer;
        }
        return blink;
    }

    // rate = changements d'état par seconde
    public void Play(float blinkDuration, float blinkRate)
    {
        // Relancé pendant un clignotement : on garde l'alpha d'origine, pas celui de la phase éteinte
        if (timer < 0f) baseAlpha = source.color.a;
        duration = blinkDuration;
        rate = Mathf.Max(1f, blinkRate);
        timer = 0f;
    }

    // Temps normal, comme l'invincibilité (WaitForSeconds dans PlayerHealth)
    private void LateUpdate()
    {
        if (timer < 0f) return;

        timer += Time.deltaTime;
        if (timer >= duration)
        {
            Stop();
            return;
        }
        bool visible = (int)(timer * rate) % 2 == 1; // commence éteint : le coup se voit tout de suite
        SetAlpha(visible ? baseAlpha : baseAlpha * HiddenAlpha);
    }

    private void Stop()
    {
        if (timer < 0f) return;
        timer = -1f;
        SetAlpha(baseAlpha);
    }

    private void OnDisable() => Stop();

    private void SetAlpha(float alpha)
    {
        if (source == null) return;
        Color c = source.color;
        c.a = alpha;
        source.color = c;
    }
}
