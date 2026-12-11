using UnityEngine;

// Flash d'une couleur unie par-dessus un SpriteRenderer (silhouette blanche quand un ennemi est touché).
// Un enfant "HitFlash" recopie le sprite à chaque frame avec le matériau GameFeel.FlashMaterial :
// le sprite d'origine, son matériau et son éclairage 2D ne sont jamais modifiés.
// Ajouté automatiquement par GameFeel.Flash, pas besoin de le mettre sur les prefabs.
[DisallowMultipleComponent]
public class HitFlash : MonoBehaviour
{
    // Part de la durée où le flash reste plein avant de s'effacer
    private const float HoldRatio = 0.5f;

    private SpriteRenderer source;
    private SpriteRenderer overlay;
    private Color color;
    private float duration;
    private float timer;

    public static HitFlash Get(SpriteRenderer spriteRenderer)
    {
        if (!spriteRenderer.TryGetComponent(out HitFlash flash))
        {
            flash = spriteRenderer.gameObject.AddComponent<HitFlash>();
            flash.Init(spriteRenderer);
        }
        return flash;
    }

    private void Init(SpriteRenderer spriteRenderer)
    {
        source = spriteRenderer;
        GameObject go = new GameObject("HitFlash");
        go.transform.SetParent(transform, false);
        overlay = go.AddComponent<SpriteRenderer>();
        overlay.sharedMaterial = GameFeel.FlashMaterial;
        overlay.enabled = false;
    }

    public void Play(Color flashColor, float flashDuration)
    {
        color = flashColor;
        duration = Mathf.Max(0.01f, flashDuration);
        timer = 0f;
        overlay.enabled = true;
        Sync();
    }

    // Temps réel : le flash reste visible pendant le hitstop, c'est là qu'il compte le plus
    private void LateUpdate()
    {
        if (!overlay.enabled) return;

        timer += Time.unscaledDeltaTime;
        if (timer >= duration || source == null || !source.enabled)
        {
            overlay.enabled = false;
            return;
        }
        Sync();
    }

    private void Sync()
    {
        overlay.sprite = source.sprite;
        overlay.flipX = source.flipX;
        overlay.flipY = source.flipY;
        overlay.sortingLayerID = source.sortingLayerID;
        overlay.sortingOrder = source.sortingOrder + 1;

        // Pendant un squash and stretch, le sprite visible est la copie déformée : on prend sa forme
        Transform shape = source.TryGetComponent(out SquashStretch squash) ? squash.ActiveProxy : null;
        overlay.transform.localPosition = shape != null ? shape.localPosition : Vector3.zero;
        overlay.transform.localScale = shape != null ? shape.localScale : Vector3.one;

        float t = timer / duration;
        Color c = color;
        c.a *= t < HoldRatio ? 1f : 1f - (t - HoldRatio) / (1f - HoldRatio);
        overlay.color = c;
    }
}
