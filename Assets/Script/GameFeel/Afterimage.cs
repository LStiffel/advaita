using System.Collections.Generic;
using UnityEngine;

// Traînée d'images fantômes derrière un sprite (dash) : des silhouettes teintées laissées sur place, qui s'effacent.
// Les fantômes sont des objets à part (pas des enfants) pour rester où ils ont été posés, et sont réutilisés.
// Ajouté automatiquement par GameFeel.Dash, pas besoin de le mettre sur les prefabs.
[DisallowMultipleComponent]
public class Afterimage : MonoBehaviour
{
    private SpriteRenderer source;
    private readonly List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
    private readonly List<float> ages = new List<float>();

    private float activeTimer = -1f;
    private float activeDuration;
    private float interval;
    private float lifetime;
    private float spawnTimer;
    private Color color;

    public static Afterimage Get(SpriteRenderer spriteRenderer)
    {
        if (!spriteRenderer.TryGetComponent(out Afterimage afterimage))
        {
            afterimage = spriteRenderer.gameObject.AddComponent<Afterimage>();
            afterimage.source = spriteRenderer;
        }
        return afterimage;
    }

    // Laisse un fantôme toutes les ghostInterval secondes pendant duration, chacun visible ghostLifetime
    public void Play(float duration, float ghostInterval, float ghostLifetime, Color ghostColor)
    {
        activeDuration = duration;
        interval = Mathf.Max(0.01f, ghostInterval);
        lifetime = Mathf.Max(0.01f, ghostLifetime);
        color = ghostColor;
        activeTimer = 0f;
        spawnTimer = 0f;
        Spawn();
    }

    // Après l'Animator : le fantôme prend la frame en cours. Temps normal : la traînée se fige pendant un hitstop.
    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (activeTimer >= 0f)
        {
            activeTimer += dt;
            spawnTimer += dt;
            if (activeTimer > activeDuration) activeTimer = -1f;
            else if (spawnTimer >= interval)
            {
                spawnTimer -= interval;
                Spawn();
            }
        }

        for (int i = 0; i < ghosts.Count; i++)
        {
            if (!ghosts[i].enabled) continue;
            ages[i] += dt;
            if (ages[i] >= lifetime)
            {
                ghosts[i].enabled = false;
                continue;
            }
            Color c = color;
            c.a *= 1f - ages[i] / lifetime;
            ghosts[i].color = c;
        }
    }

    private void Spawn()
    {
        if (source == null || source.sprite == null) return;

        int index = ghosts.FindIndex(g => !g.enabled);
        if (index < 0)
        {
            GameObject go = new GameObject("DashGhost");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = GameFeel.FlashMaterial;
            ghosts.Add(sr);
            ages.Add(0f);
            index = ghosts.Count - 1;
        }

        SpriteRenderer ghost = ghosts[index];
        ages[index] = 0f;

        // Pendant un squash and stretch, le sprite visible est la copie déformée
        Transform shape = source.TryGetComponent(out SquashStretch squash) && squash.ActiveProxy != null
            ? squash.ActiveProxy
            : source.transform;
        ghost.transform.SetPositionAndRotation(shape.position, shape.rotation);
        ghost.transform.localScale = shape.lossyScale; // garde le scale.x négatif du perso retourné

        ghost.sprite = source.sprite;
        ghost.flipX = source.flipX;
        ghost.flipY = source.flipY;
        ghost.sortingLayerID = source.sortingLayerID;
        ghost.sortingOrder = source.sortingOrder - 1; // derrière le perso
        ghost.color = color;
        ghost.enabled = true;
    }

    private void OnDestroy()
    {
        foreach (SpriteRenderer ghost in ghosts)
        {
            if (ghost != null) Destroy(ghost.gameObject);
        }
    }
}
