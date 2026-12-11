using UnityEngine;

// Couche de fond du menu principal qui défile en boucle vers la gauche (SpriteRenderer en mode Tiled).
// La couche oscille entre +largeur/2 et -largeur/2 autour de sa position de départ, et sa largeur est ajustée
// à la caméra pour que ses bords ne soient jamais visibles. La position est arrondie au pixel du jeu.
[RequireComponent(typeof(SpriteRenderer))]
public class MenuBackgroundScroll : MonoBehaviour
{
    const float PixelsPerUnit = 32f;

    [Tooltip("Unités par seconde ; plus lent pour les couches lointaines")]
    public float speed = 0.5f;

    private SpriteRenderer spriteRenderer;
    private float startX;
    private float wrapWidth;
    private float offset;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        startX = transform.position.x;
        wrapWidth = spriteRenderer.sprite.bounds.size.x;
    }

    private void Update()
    {
        FitToCamera();

        // Temps réel : le menu des paramètres arrête Time.timeScale
        offset = Mathf.Repeat(offset + speed * Time.unscaledDeltaTime, wrapWidth);
        Vector3 position = transform.position;
        position.x = startX + wrapWidth / 2f - Mathf.Round(offset * PixelsPerUnit) / PixelsPerUnit;
        transform.position = position;
    }

    // Couvre la largeur de l'écran plus un tour de défilement (+ une tuile de marge), en tuiles entières.
    // Recalculé à chaque image pour suivre un changement de résolution ou de rapport d'aspect.
    private void FitToCamera()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        float halfScreen = cam.orthographicSize * cam.aspect + Mathf.Abs(cam.transform.position.x - startX);
        int tiles = Mathf.CeilToInt((2f * halfScreen + wrapWidth) / wrapWidth) + 1;
        float width = tiles * wrapWidth;
        if (spriteRenderer.size.x < width)
            spriteRenderer.size = new Vector2(width, spriteRenderer.size.y);
    }
}
