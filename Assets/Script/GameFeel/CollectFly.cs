using System;
using UnityEngine;

// Copie du sprite d'un objet ramassé qui file vers le joueur en rétrécissant (petit arc, accélère à l'arrivée),
// puis disparaît en appelant onArrive. Suit la cible si elle bouge. Créée à l'exécution, pas de prefab.
// Temps normal : figée pendant un hitstop. Usage : GameFeel.LootCollect(...) plutôt que directement.
public class CollectFly : MonoBehaviour
{
    private const float ArcHeight = 0.5f;
    private const float EndScale = 0.25f;

    private Transform target;
    private Vector3 targetOffset;
    private Vector3 start;
    private Vector3 end;
    private float duration;
    private float timer;
    private Action onArrive;

    // targetOffset = point visé relatif à la cible (son centre plutôt que ses pieds)
    public static void Spawn(SpriteRenderer source, Transform target, Vector3 targetOffset, float duration, Action onArrive)
    {
        if (source == null || source.sprite == null) return;

        // Racine au centre du sprite pour rétrécir autour du centre, quel que soit le pivot du sprite
        Vector3 center = source.bounds.center;
        GameObject go = new GameObject("CollectFly");
        go.transform.position = center;

        GameObject visual = new GameObject("Sprite");
        visual.transform.SetParent(go.transform, false);
        visual.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        visual.transform.localScale = source.transform.lossyScale;

        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.color = source.color;
        sr.sharedMaterial = source.sharedMaterial;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = 198; // devant le joueur, sous les étincelles

        CollectFly fly = go.AddComponent<CollectFly>();
        fly.target = target;
        fly.targetOffset = targetOffset;
        fly.start = center;
        fly.end = target != null ? target.position + targetOffset : center;
        fly.duration = Mathf.Max(0.01f, duration);
        fly.onArrive = onArrive;
    }

    private void Update()
    {
        timer += Time.deltaTime;
        float k = Mathf.Clamp01(timer / duration);
        if (target != null) end = target.position + targetOffset;

        float ease = k * k; // ease-in : le butin est aspiré
        transform.position = Vector3.Lerp(start, end, ease) + Vector3.up * (ArcHeight * Mathf.Sin(k * Mathf.PI));
        transform.localScale = Vector3.one * Mathf.Lerp(1f, EndScale, ease);

        if (k >= 1f)
        {
            onArrive?.Invoke();
            Destroy(gameObject);
        }
    }
}
