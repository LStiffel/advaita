using UnityEngine;

// Retour visuel de soin : de petits carrés verts qui montent du corps du joueur et s'effacent.
// Même principe que les particules de DamagePopup, mais elles flottent vers le haut et suivent la cible.
// Usage : HealEffect.Spawn(this);
public class HealEffect : MonoBehaviour
{
    private static readonly Color HealColor = new Color(0.35f, 1f, 0.4f);

    private const float Lifetime = 1f;
    private const int ParticleCount = 12;
    private const float ParticleSize = 0.08f;

    private Transform target;
    private Vector3 targetOffset;
    private Transform[] particles;
    private SpriteRenderer[] particleRenderers;
    private Vector2[] particleVelocities;
    private float[] particleDelays;
    private float[] swayPhases;
    private float timer;

    public static void Spawn(Component target)
    {
        GameObject go = new GameObject("HealEffect");
        go.AddComponent<HealEffect>().Init(target.transform);
    }

    private void Init(Transform followed)
    {
        target = followed;

        // Zone d'apparition : le corps de la cible si on a son collider, sinon autour de son pivot
        Vector2 halfSize = new Vector2(0.3f, 0.5f);
        Vector3 center = target.position + Vector3.up * 0.5f;
        if (target.TryGetComponent(out Collider2D col))
        {
            center = col.bounds.center;
            halfSize = col.bounds.extents;
        }
        targetOffset = center - target.position;
        transform.position = center;

        particles = new Transform[ParticleCount];
        particleRenderers = new SpriteRenderer[ParticleCount];
        particleVelocities = new Vector2[ParticleCount];
        particleDelays = new float[ParticleCount];
        swayPhases = new float[ParticleCount];
        for (int i = 0; i < ParticleCount; i++)
        {
            GameObject p = new GameObject("Particle");
            p.transform.SetParent(transform, false);
            p.transform.localPosition = new Vector3(
                Random.Range(-halfSize.x, halfSize.x),
                Random.Range(-halfSize.y, halfSize.y * 0.5f), 0f);
            p.transform.localScale = Vector3.one * ParticleSize * Random.Range(0.7f, 1.3f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = DamagePopup.PixelSprite;
            sr.color = new Color(HealColor.r, HealColor.g, HealColor.b, 0f);
            sr.sortingOrder = 200;

            particles[i] = p.transform;
            particleRenderers[i] = sr;
            particleVelocities[i] = new Vector2(Random.Range(-0.2f, 0.2f), Random.Range(0.8f, 1.6f));
            particleDelays[i] = Random.Range(0f, 0.3f); // apparitions échelonnées
            swayPhases[i] = Random.Range(0f, Mathf.PI * 2f);
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= Lifetime || target == null)
        {
            Destroy(gameObject);
            return;
        }

        // Suit la cible sans en être enfant (évite d'hériter de son flip / échelle)
        transform.position = target.position + targetOffset;

        for (int i = 0; i < particles.Length; i++)
        {
            float local = timer - particleDelays[i];
            if (local < 0f) continue;
            float t = local / (Lifetime - particleDelays[i]);

            // Montée avec un léger balancement horizontal
            Vector2 v = particleVelocities[i];
            v.x += Mathf.Sin(local * 10f + swayPhases[i]) * 0.4f;
            particles[i].localPosition += (Vector3)(v * Time.deltaTime);

            // Apparition rapide puis fondu
            Color c = particleRenderers[i].color;
            c.a = t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f;
            particleRenderers[i].color = c;
        }
    }
}
