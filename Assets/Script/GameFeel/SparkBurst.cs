using UnityEngine;

// Gerbe d'étincelles d'impact : de petits carrés de 2 pixels projetés depuis un point, freinés puis effacés.
// Non éclairés (GameFeel.FlashMaterial) pour briller même dans l'ombre. Créée à l'exécution, pas de prefab.
// Temps normal (pas unscaled) : pendant le hitstop les étincelles restent figées sur le point d'impact, puis partent.
// Usage : GameFeel.Sparks(...) plutôt que directement.
public class SparkBurst : MonoBehaviour
{
    private const float Lifetime = 0.28f;
    private const float PixelSize = 2f / 32f;
    private const float Drag = 9f;
    private const float Gravity = 6f;

    private Transform[] sparks;
    private SpriteRenderer[] renderers;
    private Vector2[] velocities;
    private Color color;
    private float timer;

    // direction : sens principal (vers l'ennemi touché par exemple) ; spreadDegrees = 360 pour un anneau régulier
    public static void Spawn(Vector2 position, Vector2 direction, float spreadDegrees, int count, float speed, Color color)
    {
        if (count <= 0) return;
        GameObject go = new GameObject("SparkBurst");
        go.transform.position = position;
        go.AddComponent<SparkBurst>().Init(direction, spreadDegrees, count, speed, color);
    }

    private void Init(Vector2 direction, float spreadDegrees, int count, float speed, Color sparkColor)
    {
        color = sparkColor;
        float baseAngle = direction == Vector2.zero ? 90f : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        bool ring = spreadDegrees >= 360f;

        sparks = new Transform[count];
        renderers = new SpriteRenderer[count];
        velocities = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("Spark");
            p.transform.SetParent(transform, false);
            p.transform.localScale = Vector3.one * PixelSize;

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = DamagePopup.PixelSprite;
            sr.sharedMaterial = GameFeel.FlashMaterial;
            sr.color = Color.white;
            sr.sortingOrder = 199; // sous les nombres de DamagePopup

            float angle = ring
                ? baseAngle + 360f * i / count
                : baseAngle + Random.Range(-spreadDegrees, spreadDegrees) * 0.5f;
            float s = ring ? speed : speed * Random.Range(0.6f, 1.2f);
            velocities[i] = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)) * s;

            sparks[i] = p.transform;
            renderers[i] = sr;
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

        // Blanc au départ puis vers la couleur, en rétrécissant et en s'effaçant
        Color c = Color.Lerp(Color.white, color, t * 2f);
        c.a = 1f - t * t;
        float damping = Mathf.Exp(-Drag * Time.deltaTime);
        float scale = PixelSize * (t < 0.5f ? 1f : 0.5f);

        for (int i = 0; i < sparks.Length; i++)
        {
            velocities[i] *= damping;
            velocities[i].y -= Gravity * Time.deltaTime;
            sparks[i].localPosition += (Vector3)(velocities[i] * Time.deltaTime);
            sparks[i].localScale = Vector3.one * scale;
            renderers[i].color = c;
        }
    }
}
