using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

// Fait flotter quelques flammes (le feu de la torche Cainos, sans le manche) au-dessus et autour du checkpoint.
// Chaque flamme suit sa propre boucle en "8" (Lissajous) avec une vitesse légèrement différente,
// et passe tantôt devant, tantôt derrière le checkpoint (ordre de tri + échelle réduite) pour donner de la profondeur.
// Ignite() joue l'animation d'activation : les flammes se resserrent en accélérant, explosent en gerbe
// d'étincelles et passent au bleu clair.
public class CheckpointFlames : MonoBehaviour
{
    [Tooltip("Prefab 'PF Checkpoint Flame' : uniquement le feu (Fire / Glow / Spark) de la torche Cainos.")]
    [FormerlySerializedAs("torchPrefab")]
    [SerializeField] private GameObject flamePrefab;
    [SerializeField, Range(1, 6)] private int flameCount = 4;

    [Header("Parcours (unités monde, relatif au checkpoint)")]
    [SerializeField] private Vector2 center = new Vector2(0f, 1.5f);
    [Tooltip("Demi-largeur (x) et demi-hauteur (y) de la boucle.")]
    [SerializeField] private Vector2 radius = new Vector2(1.4f, 0.45f);
    [Tooltip("Tours par seconde (environ).")]
    [SerializeField] private float speed = 0.12f;
    [Tooltip("Écart de vitesse entre flammes : 0 = motif figé, plus haut = les flammes se croisent et se rattrapent.")]
    [SerializeField, Range(0f, 0.5f)] private float speedSpread = 0.2f;
    [SerializeField] private float bobAmplitude = 0.15f;

    [Header("Apparence")]
    [SerializeField] private float flameScale = 1.5f;
    [Tooltip("Échelle relative quand la flamme passe derrière le checkpoint.")]
    [SerializeField, Range(0.3f, 1f)] private float backScale = 0.7f;

    [Header("Activation")]
    [Tooltip("Teinte et saturation des flammes une fois le checkpoint activé (la luminosité d'origine de chaque particule est conservée).")]
    [SerializeField] private Color litTint = new Color(0.55f, 0.85f, 1f);
    [Tooltip("Durée du rassemblement : les flammes se resserrent vers le centre en accélérant.")]
    [SerializeField] private float gatherDuration = 0.8f;
    [Tooltip("Durée du retour en orbite après l'explosion.")]
    [SerializeField] private float settleDuration = 1.2f;
    [SerializeField, Range(0.05f, 1f)] private float gatherRadius = 0.15f;
    [SerializeField] private float gatherSpeedMultiplier = 6f;
    [Tooltip("Hauteur dont le centre monte pendant le rassemblement (unités monde).")]
    [SerializeField] private float gatherRise = 0.3f;
    [Tooltip("Échelle des flammes au moment de l'explosion, avant de retomber.")]
    [SerializeField] private float burstScale = 1.9f;
    [SerializeField] private int burstSparkCount = 40;
    [SerializeField] private float burstSparkSpeed = 3f;

    public bool IsIgniting { get; private set; }

    private Flame[] flames;
    private int baseSortingLayer;
    private int baseSortingOrder;
    private bool lit;

    // Accumulé plutôt que Time.time * speed, pour pouvoir accélérer pendant l'animation sans saut de position
    private float angle;
    private float radiusMultiplier = 1f;
    private float speedMultiplier = 1f;
    private float scaleMultiplier = 1f;
    private float rise;

    private class Flame
    {
        public Transform root;
        public ParticleSystem[] systems;
        public ParticleSystem burstSystem; // étincelles en espace monde : la gerbe reste sur place
        public ParticleSystemRenderer[] renderers;
        public int[] rendererOrderOffsets;
        public float phase;
        public float speedFactor;
        public bool inFront;
    }

    private void Start()
    {
        if (flamePrefab == null)
        {
            Debug.LogWarning("CheckpointFlames : aucun prefab de flamme assigné.");
            return;
        }

        var checkpointRenderer = GetComponent<SpriteRenderer>();
        if (checkpointRenderer != null)
        {
            baseSortingLayer = checkpointRenderer.sortingLayerID;
            baseSortingOrder = checkpointRenderer.sortingOrder;
        }

        flames = new Flame[flameCount];
        for (int i = 0; i < flameCount; i++)
            flames[i] = SpawnFlame(i);

        // Checkpoint déjà activé avant l'apparition des flammes
        if (lit)
            ApplyLitColors();

        UpdateFlames();
    }

    // Passe directement en bleu, sans animation (checkpoint déjà activé au chargement).
    public void LightInstantly()
    {
        lit = true;
        if (flames != null)
            ApplyLitColors();
    }

    // Centre actuel de la boucle des flammes, là où elles explosent
    public Vector3 BurstOrigin => transform.position + new Vector3(center.x, center.y + rise, 0f);

    // onBurst : au moment de l'explosion (game feel) ; onLit : une fois les flammes revenues en orbite
    public void Ignite(Action onBurst, Action onLit)
    {
        if (lit || IsIgniting) return;
        StartCoroutine(IgniteRoutine(onBurst, onLit));
    }

    private IEnumerator IgniteRoutine(Action onBurst, Action onLit)
    {
        IsIgniting = true;

        // 1. Rassemblement : resserrement vers le centre, accélération, les flammes grossissent et montent un peu
        for (float elapsed = 0f; elapsed < gatherDuration; elapsed += Time.deltaTime)
        {
            float k = elapsed / gatherDuration;
            k *= k; // ease-in : ça s'emballe vers la fin
            radiusMultiplier = Mathf.Lerp(1f, gatherRadius, k);
            speedMultiplier = Mathf.Lerp(1f, gatherSpeedMultiplier, k);
            scaleMultiplier = Mathf.Lerp(1f, 1.4f, k);
            rise = Mathf.Lerp(0f, gatherRise, k);
            yield return null;
        }

        // 2. Explosion : gerbe d'étincelles bleues et passage au bleu, masqué par le flash
        lit = true;
        if (flames != null)
        {
            ApplyLitColors();
            EmitBurst();
        }
        onBurst?.Invoke();

        // 3. Retour en orbite : les flammes ressortent, ralentissent et le flash d'échelle retombe
        for (float elapsed = 0f; elapsed < settleDuration; elapsed += Time.deltaTime)
        {
            float k = 1f - Mathf.Pow(1f - elapsed / settleDuration, 3f); // ease-out
            radiusMultiplier = Mathf.Lerp(gatherRadius, 1f, k);
            speedMultiplier = Mathf.Lerp(gatherSpeedMultiplier, 1f, k);
            scaleMultiplier = Mathf.Lerp(burstScale, 1f, k);
            rise = Mathf.Lerp(gatherRise, 0f, k);
            yield return null;
        }

        radiusMultiplier = speedMultiplier = scaleMultiplier = 1f;
        rise = 0f;
        IsIgniting = false;
        onLit?.Invoke();
    }

    private Flame SpawnFlame(int index)
    {
        GameObject instance = Instantiate(flamePrefab, transform);
        instance.name = $"Flame {index}";

        // Les particules Cainos sont en mode d'échelle "Local" et ignoreraient donc l'échelle x4 du checkpoint
        // ainsi que l'effet de profondeur : on passe en "Hierarchy" et on pilote l'échelle depuis la racine.
        var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
        ParticleSystem burstSystem = null;
        foreach (var ps in systems)
        {
            var main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            if (main.simulationSpace == ParticleSystemSimulationSpace.World)
                burstSystem = ps;
        }

        var renderers = instance.GetComponentsInChildren<ParticleSystemRenderer>(true);
        var offsets = new int[renderers.Length];
        for (int r = 0; r < renderers.Length; r++)
        {
            renderers[r].sortingLayerID = baseSortingLayer;
            offsets[r] = renderers[r].sortingOrder;
        }

        // Phases réparties sur le cycle, avec un léger décalage pour éviter un motif trop régulier.
        float phase = (index / (float)flameCount + 0.07f * Mathf.Sin(index * 12.9898f)) * Mathf.PI * 2f;
        // Vitesses alternées autour de 1 (pour 4 flammes : 1, 1-s/2, 1+s/2, 1-s).
        float speedFactor = 1f + speedSpread * ((index % 2 == 0 ? 1f : -1f) * ((index + 1) / 2) / Mathf.Max(1f, flameCount / 2f));

        var flame = new Flame
        {
            root = instance.transform,
            systems = systems,
            burstSystem = burstSystem,
            renderers = renderers,
            rendererOrderOffsets = offsets,
            phase = phase,
            speedFactor = speedFactor,
            inFront = true,
        };
        ApplySorting(flame);
        return flame;
    }

    private void Update()
    {
        if (flames != null) UpdateFlames();
    }

    private void UpdateFlames()
    {
        angle += Time.deltaTime * speed * speedMultiplier * Mathf.PI * 2f;
        Vector3 parentScale = transform.lossyScale;

        foreach (var flame in flames)
        {
            float theta = angle * flame.speedFactor + flame.phase;

            // Boucle en "8" : x fait un aller-retour pendant que y en fait deux.
            // La profondeur suit cos(theta) : > 0 devant le checkpoint, < 0 derrière.
            float x = radius.x * radiusMultiplier * Mathf.Sin(theta);
            float y = radius.y * radiusMultiplier * Mathf.Sin(2f * theta)
                      + bobAmplitude * radiusMultiplier * Mathf.Sin(Time.time * 2.3f + flame.phase * 3f);
            float depth = Mathf.Cos(theta);

            // Position en unités monde pour ne pas être multipliée par l'échelle du checkpoint.
            flame.root.position = transform.position + new Vector3(center.x + x, center.y + rise + y, 0f);

            float scale = flameScale * scaleMultiplier * Mathf.Lerp(backScale, 1f, (depth + 1f) * 0.5f);
            flame.root.localScale = new Vector3(
                scale / parentScale.x,
                scale / parentScale.y,
                1f);

            bool inFront = depth >= 0f;
            if (inFront != flame.inFront)
            {
                flame.inFront = inFront;
                ApplySorting(flame);
            }
        }
    }

    private void ApplySorting(Flame flame)
    {
        int order = flame.inFront ? baseSortingOrder + 2 : baseSortingOrder - 2;
        for (int r = 0; r < flame.renderers.Length; r++)
            flame.renderers[r].sortingOrder = order + flame.rendererOrderOffsets[r];
    }

    // Les textures Cainos sont blanches : la couleur vient entièrement de startColor.
    // On change la couleur d'émission et celle des particules déjà en vie (sinon l'orange traînerait plusieurs secondes).
    private void ApplyLitColors()
    {
        foreach (var flame in flames)
        {
            foreach (var ps in flame.systems)
            {
                var main = ps.main;
                main.startColor = ToLit(main.startColor);

                var particles = new ParticleSystem.Particle[ps.particleCount];
                int count = ps.GetParticles(particles);
                for (int p = 0; p < count; p++)
                    particles[p].startColor = ToLit(particles[p].startColor);
                ps.SetParticles(particles, count);
            }
        }
    }

    private void EmitBurst()
    {
        Vector3 origin = BurstOrigin;
        Color.RGBToHSV(litTint, out float hue, out float saturation, out _);

        for (int i = 0; i < burstSparkCount; i++)
        {
            var system = flames[i % flames.Length].burstSystem;
            if (system == null) continue;

            Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
            var emit = new ParticleSystem.EmitParams
            {
                position = origin,
                applyShapeToPosition = false,
                velocity = direction * burstSparkSpeed * UnityEngine.Random.Range(0.4f, 1f),
                startLifetime = UnityEngine.Random.Range(0.5f, 1.1f),
                // De blanc-bleu à bleu clair
                startColor = Color.HSVToRGB(hue, saturation * UnityEngine.Random.Range(0.2f, 1f), 1f),
            };
            system.Emit(emit, 1);
        }
    }

    private ParticleSystem.MinMaxGradient ToLit(ParticleSystem.MinMaxGradient gradient)
    {
        switch (gradient.mode)
        {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(ToLit(gradient.color));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(ToLit(gradient.colorMin), ToLit(gradient.colorMax));
            default:
                return gradient;
        }
    }

    // Garde la luminosité (et l'alpha) d'origine, prend la teinte et la saturation de litTint
    private Color ToLit(Color color)
    {
        Color.RGBToHSV(color, out _, out _, out float value);
        Color.RGBToHSV(litTint, out float hue, out float saturation, out _);
        Color result = Color.HSVToRGB(hue, saturation, value);
        result.a = color.a;
        return result;
    }

    private Color32 ToLit(Color32 color) => ToLit((Color)color);
}
