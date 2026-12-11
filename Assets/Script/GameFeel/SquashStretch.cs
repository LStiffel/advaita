using UnityEngine;

// Squash and stretch d'un sprite (étiré au saut, écrasé à l'atterrissage), ancré aux pieds.
// Le SpriteRenderer du joueur partage son objet avec l'Animator et les colliders : changer son scale
// déformerait aussi la physique et le ground check. Pendant l'effet, on masque donc le sprite d'origine
// (forceRenderingOff, sans toucher à enabled) et un enfant "SquashSprite" le recopie avec la déformation.
// Ajouté automatiquement par GameFeel.Squash, pas besoin de le mettre sur les prefabs.
[DisallowMultipleComponent]
public class SquashStretch : MonoBehaviour
{
    private SpriteRenderer source;
    private SpriteRenderer proxy;
    private Collider2D body;
    private Vector2 startScale;
    private float duration;
    private float timer = -1f;

    // Copie déformée en cours d'affichage (null hors effet) : HitFlash s'y cale pour flasher la bonne forme
    public Transform ActiveProxy => timer >= 0f && proxy != null ? proxy.transform : null;

    public static SquashStretch Get(SpriteRenderer spriteRenderer)
    {
        if (!spriteRenderer.TryGetComponent(out SquashStretch squash))
        {
            squash = spriteRenderer.gameObject.AddComponent<SquashStretch>();
            squash.Init(spriteRenderer);
        }
        return squash;
    }

    private void Init(SpriteRenderer spriteRenderer)
    {
        source = spriteRenderer;
        foreach (Collider2D col in GetComponents<Collider2D>())
        {
            if (!col.isTrigger)
            {
                body = col;
                break;
            }
        }

        GameObject go = new GameObject("SquashSprite");
        go.transform.SetParent(transform, false);
        proxy = go.AddComponent<SpriteRenderer>();
        proxy.enabled = false;
    }

    // scale = forme de départ (ex. 0.8 x 1.25 pour un étirement), qui revient à 1 avec un léger rebond
    public void Play(Vector2 scale, float squashDuration)
    {
        startScale = scale;
        duration = Mathf.Max(0.01f, squashDuration);
        timer = 0f;
        Apply(scale);
    }

    // Après l'Animator : on recopie le sprite de la frame en cours
    private void LateUpdate()
    {
        if (timer < 0f) return;

        timer += Time.deltaTime;
        float t = timer / duration;
        if (t >= 1f)
        {
            Stop();
            return;
        }
        Apply(Vector2.LerpUnclamped(startScale, Vector2.one, EaseOutBack(t)));
    }

    private void Apply(Vector2 scale)
    {
        // Ancrage aux pieds : bas du collider du corps, sinon bas du sprite
        float feetY = source.sprite != null ? source.sprite.bounds.min.y : 0f;
        if (body != null && Mathf.Abs(transform.lossyScale.y) > 0.0001f)
            feetY = (body.bounds.min.y - transform.position.y) / transform.lossyScale.y;

        Transform t = proxy.transform;
        t.localScale = new Vector3(scale.x, scale.y, 1f);
        t.localPosition = new Vector3(0f, feetY * (1f - scale.y), 0f);

        proxy.sprite = source.sprite;
        proxy.flipX = source.flipX;
        proxy.flipY = source.flipY;
        proxy.color = source.color;
        proxy.sharedMaterial = source.sharedMaterial;
        proxy.sortingLayerID = source.sortingLayerID;
        proxy.sortingOrder = source.sortingOrder;
        proxy.maskInteraction = source.maskInteraction;
        proxy.enabled = source.enabled;
        source.forceRenderingOff = true;
    }

    private void Stop()
    {
        timer = -1f;
        if (proxy != null) proxy.enabled = false;
        if (source != null) source.forceRenderingOff = false;
    }

    private void OnDisable() => Stop();

    // Dépasse un peu la forme normale avant de s'y poser (rebond)
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
