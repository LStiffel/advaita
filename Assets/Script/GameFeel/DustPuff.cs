using UnityEngine;

// Petit nuage de poussière aux pieds (saut, atterrissage) : des grains de 2 à 3 pixels projetés sur les côtés,
// freinés, qui montent un peu et s'effacent. Palette du SlideDust du Hero Knight (GameFeelSettings).
// Matériau par défaut des sprites (éclairé par les lumières 2D comme le décor). Créé à l'exécution, pas de prefab.
// Usage : GameFeel.Dust(...) plutôt que directement.
public class DustPuff : MonoBehaviour
{
    private const float Pixel = 1f / 32f;
    private const float Drag = 7f;
    private const float Lift = 1.2f; // la poussière remonte doucement au lieu de tomber

    private Transform[] grains;
    private SpriteRenderer[] renderers;
    private Vector2[] velocities;
    private float[] lifetimes;
    private float[] sizes;
    private float timer;
    private float maxLifetime;

    // side : 0 = des deux côtés, 1 = vers la droite, -1 = vers la gauche
    public static void Spawn(Vector2 position, int count, float side, float speed, int sortingLayerID, int sortingOrder)
    {
        if (count <= 0) return;
        GameObject go = new GameObject("DustPuff");
        go.transform.position = position;
        go.AddComponent<DustPuff>().Init(count, side, speed, sortingLayerID, sortingOrder);
    }

    private void Init(int count, float side, float speed, int sortingLayerID, int sortingOrder)
    {
        GameFeelSettings s = GameFeel.Settings;
        grains = new Transform[count];
        renderers = new SpriteRenderer[count];
        velocities = new Vector2[count];
        lifetimes = new float[count];
        sizes = new float[count];

        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("Dust");
            p.transform.SetParent(transform, false);
            // Répartis de part et d'autre des pieds, collés au sol
            float dir = side != 0f ? side : (i % 2 == 0 ? 1f : -1f);
            p.transform.localPosition = new Vector3(dir * Random.Range(0f, 4f) * Pixel, Random.Range(0f, 2f) * Pixel, 0f);

            sizes[i] = Mathf.Round(Random.Range(2f, 3.99f)) * Pixel;
            p.transform.localScale = Vector3.one * sizes[i];

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = DamagePopup.PixelSprite;
            sr.color = Random.value < 0.6f ? s.dustColor : s.dustShadeColor;
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = sortingOrder;

            velocities[i] = new Vector2(dir * speed * Random.Range(0.4f, 1.1f), Random.Range(0.2f, 1.2f));
            lifetimes[i] = Random.Range(0.3f, 0.5f);
            maxLifetime = Mathf.Max(maxLifetime, lifetimes[i]);

            grains[i] = p.transform;
            renderers[i] = sr;
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        float damping = Mathf.Exp(-Drag * Time.deltaTime);
        for (int i = 0; i < grains.Length; i++)
        {
            float t = timer / lifetimes[i];
            if (t >= 1f)
            {
                renderers[i].enabled = false;
                continue;
            }

            velocities[i] *= damping;
            velocities[i].y += Lift * Time.deltaTime;
            grains[i].localPosition += (Vector3)(velocities[i] * Time.deltaTime);

            // Rétrécit d'un pixel sur la fin puis s'efface
            grains[i].localScale = Vector3.one * Mathf.Max(Pixel, sizes[i] - (t > 0.6f ? Pixel : 0f));
            Color c = renderers[i].color;
            c.a = t < 0.5f ? 1f : 1f - (t - 0.5f) / 0.5f;
            renderers[i].color = c;
        }
    }
}
