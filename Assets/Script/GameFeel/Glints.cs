using UnityEngine;

// Paillettes qui montent doucement en scintillant (coffre ouvert, récompense) : des pixels non éclairés qui
// ondulent, clignotent puis s'effacent. Créées à l'exécution, pas de prefab. Temps normal : figées pendant un hitstop.
// Usage : GameFeel.Glints(...) plutôt que directement.
public class Glints : MonoBehaviour
{
    private const float PixelSize = 1f / 32f;
    private const float TwinkleRate = 12f;

    private Transform[] glints;
    private SpriteRenderer[] renderers;
    private Vector2[] origins;
    private float[] speeds;
    private float[] phases;
    private float[] lifetimes;
    private Color color;
    private float timer;
    private float maxLifetime;

    // area = largeur et hauteur de la zone de départ, centrée sur position
    public static void Spawn(Vector2 position, Vector2 area, int count, float riseSpeed, float lifetime, Color color)
    {
        if (count <= 0) return;
        GameObject go = new GameObject("Glints");
        go.transform.position = position;
        go.AddComponent<Glints>().Init(area, count, riseSpeed, lifetime, color);
    }

    private void Init(Vector2 area, int count, float riseSpeed, float lifetime, Color glintColor)
    {
        color = glintColor;
        glints = new Transform[count];
        renderers = new SpriteRenderer[count];
        origins = new Vector2[count];
        speeds = new float[count];
        phases = new float[count];
        lifetimes = new float[count];

        for (int i = 0; i < count; i++)
        {
            GameObject p = new GameObject("Glint");
            p.transform.SetParent(transform, false);
            // 1 ou 2 pixels de jeu : quelques grosses paillettes parmi les petites
            p.transform.localScale = Vector3.one * PixelSize * (Random.value < 0.3f ? 2f : 1f);

            SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
            sr.sprite = DamagePopup.PixelSprite;
            sr.sharedMaterial = GameFeel.FlashMaterial;
            sr.sortingOrder = 199; // sous les nombres de DamagePopup, comme les étincelles

            origins[i] = new Vector2(Random.Range(-0.5f, 0.5f) * area.x, Random.Range(-0.5f, 0.5f) * area.y);
            speeds[i] = riseSpeed * Random.Range(0.6f, 1.3f);
            phases[i] = Random.Range(0f, Mathf.PI * 2f);
            lifetimes[i] = lifetime * Random.Range(0.6f, 1f);
            maxLifetime = Mathf.Max(maxLifetime, lifetimes[i]);

            glints[i] = p.transform;
            renderers[i] = sr;
            Place(i);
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
        for (int i = 0; i < glints.Length; i++) Place(i);
    }

    private void Place(int i)
    {
        float t = timer / lifetimes[i];
        if (t >= 1f)
        {
            renderers[i].enabled = false;
            return;
        }

        // Montée qui ralentit, petite ondulation de côté
        float rise = speeds[i] * lifetimes[i] * (1f - (1f - t) * (1f - t)) * 0.5f;
        float sway = Mathf.Sin(timer * 6f + phases[i]) * 0.06f;
        glints[i].localPosition = origins[i] + new Vector2(sway, rise);

        // Scintille (une frame sur deux éteinte par moments) et s'efface sur la fin
        bool twinkle = Mathf.Sin(timer * TwinkleRate + phases[i] * 3f) > -0.6f;
        Color c = Color.Lerp(Color.white, color, t * 1.5f);
        c.a = twinkle ? 1f - t * t : 0f;
        renderers[i].color = c;
    }
}
