using TMPro;
using UnityEngine;

// Affiche les dégâts reçus par un ennemi : un nombre qui saute, monte et s'efface,
// accompagné d'une petite gerbe de particules, colorés selon le type de dégâts. Tout est créé à l'exécution (pas de prefab).
// Usage : DamagePopup.Spawn(this, finalDamage, damage.type);
public class DamagePopup : MonoBehaviour
{
    // Couleur du texte par type de dégâts ; les particules et le contour en sont des versions plus sombres
    private static Color GetColor(DamageType type)
    {
        switch (type)
        {
            case DamageType.Fire:      return new Color(1f, 0.55f, 0.1f);
            case DamageType.Lightning: return new Color(1f, 0.92f, 0.25f);
            case DamageType.Ice:       return new Color(0.45f, 0.85f, 1f);
            default:                   return new Color(1f, 0.2f, 0.2f); // Physical
        }
    }

    private const float Lifetime = 0.8f;
    private const float RiseDistance = 0.9f;
    private const int ParticleCount = 7;
    private const float ParticleSize = 0.08f;
    private const float Gravity = 9f;

    private static Sprite pixelSprite;

    // Carré blanc 1x1 partagé, aussi utilisé par HealEffect
    public static Sprite PixelSprite
    {
        get
        {
            if (pixelSprite == null) pixelSprite = CreatePixelSprite();
            return pixelSprite;
        }
    }

    private TextMeshPro text;
    private Transform[] particles;
    private SpriteRenderer[] particleRenderers;
    private Vector2[] particleVelocities;
    private Vector3 startPosition;
    private float timer;

    public static void Spawn(Component target, float amount, DamageType type = DamageType.Physical)
    {
        // Au-dessus de la tête de l'ennemi si on a son collider, sinon un peu au-dessus de son pivot
        Vector3 position = target.transform.position + Vector3.up;
        if (target.TryGetComponent(out Collider2D col))
            position = new Vector3(col.bounds.center.x, col.bounds.max.y, 0f);

        Spawn(position, amount, type);
    }

    public static void Spawn(Vector3 position, float amount, DamageType type = DamageType.Physical)
    {
        // Léger décalage aléatoire pour que les coups rapprochés ne se superposent pas
        position += new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0f, 0.15f), 0f);

        GameObject go = new GameObject("DamagePopup");
        go.transform.position = position;
        go.AddComponent<DamagePopup>().Init(Mathf.RoundToInt(amount), GetColor(type));
    }

    private void Init(int amount, Color color)
    {
        startPosition = transform.position;

        // Le nombre
        GameObject label = new GameObject("Text");
        label.transform.SetParent(transform, false);
        text = label.AddComponent<TextMeshPro>();
        text.text = amount.ToString();
        text.fontSize = 4f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = color;
        text.outlineWidth = 0.2f;
        text.outlineColor = color * 0.2f + Color.black;
        text.rectTransform.sizeDelta = new Vector2(3f, 1f);
        text.GetComponent<MeshRenderer>().sortingOrder = 201;

        // Les particules : de petits carrés colorés projetés vers le haut, qui retombent
        if (pixelSprite == null) pixelSprite = CreatePixelSprite();

        particles = new Transform[ParticleCount];
        particleRenderers = new SpriteRenderer[ParticleCount];
        particleVelocities = new Vector2[ParticleCount];
        for (int i = 0; i < ParticleCount; i++)
        {
            GameObject p = new GameObject("Particle");
            p.transform.SetParent(transform, false);
            p.transform.localScale = Vector3.one * ParticleSize * Random.Range(0.7f, 1.3f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = pixelSprite;
            sr.color = color * 0.85f + new Color(0f, 0f, 0f, 0.15f);
            sr.sortingOrder = 200;

            particles[i] = p.transform;
            particleRenderers[i] = sr;
            particleVelocities[i] = new Vector2(Random.Range(-2f, 2f), Random.Range(1.5f, 3.5f));
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float t = timer / Lifetime;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        // Texte : petit "pop" d'échelle au début, montée qui ralentit, fondu sur la fin
        float rise = 1f - (1f - t) * (1f - t);
        text.transform.position = startPosition + Vector3.up * (rise * RiseDistance);
        text.transform.localScale = Vector3.one * (t < 0.15f ? Mathf.Lerp(1.6f, 1f, t / 0.15f) : 1f);
        float alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.alpha = alpha;

        // Particules : gravité simple + fondu
        for (int i = 0; i < particles.Length; i++)
        {
            particleVelocities[i].y -= Gravity * Time.deltaTime;
            particles[i].localPosition += (Vector3)(particleVelocities[i] * Time.deltaTime);

            Color c = particleRenderers[i].color;
            c.a = 1f - t;
            particleRenderers[i].color = c;
        }
    }

    private static Sprite CreatePixelSprite()
    {
        Texture2D tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }
}
