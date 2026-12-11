using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Couche de fond en parallaxe : suit la caméra avec un facteur et se répète à l'infini horizontalement.
// Le SpriteRenderer doit être en mode "Tiled" (la largeur est ajustée automatiquement à la vue).
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("0 = fixe dans le monde (premier plan), 1 = collé à la caméra (infiniment loin)")]
    [Range(0f, 1f)] public float parallaxX = 0.5f;
    [Range(0f, 1f)] public float parallaxY = 0.9f;

    [Tooltip("Position verticale de la couche par rapport au centre de la caméra au démarrage")]
    public float offsetY;

    [Tooltip("Décalage vertical maximal vers le bas dû à la parallaxe (garde les silhouettes à l'écran)")]
    public float maxDriftY = 3f;

    Camera cam;
    PixelPerfectCamera pixelPerfect;
    SpriteRenderer spriteRenderer;
    Vector2 tileSize;
    Vector3 startCamPos;
    bool driveFromBrain;

    void Start()
    {
        cam = Camera.main;
        pixelPerfect = cam.GetComponent<PixelPerfectCamera>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.drawMode = SpriteDrawMode.Tiled;
        tileSize = spriteRenderer.sprite.bounds.size;
        startCamPos = cam.transform.position;

        // Avec Cinemachine, on se place juste après la mise à jour de la caméra pour éviter les saccades
        driveFromBrain = cam.GetComponent<CinemachineBrain>() != null;
        if (driveFromBrain)
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);

        Follow();
    }

    void OnDestroy()
    {
        if (driveFromBrain)
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
    }

    void LateUpdate()
    {
        if (!driveFromBrain)
            Follow();
    }

    void OnCameraUpdated(CinemachineBrain brain)
    {
        if (brain.OutputCamera == cam)
            Follow();
    }

    void Follow()
    {
        Vector3 camPos = cam.transform.position;
        float halfViewHeight = cam.orthographicSize;
        float viewWidth = halfViewHeight * 2f * cam.aspect;

        // Assez de répétitions pour couvrir la vue plus une tuile de marge de chaque côté
        int tiles = Mathf.CeilToInt(viewWidth / tileSize.x) + 2;
        spriteRenderer.size = new Vector2(tiles * tileSize.x, tileSize.y);

        // X : la couche parcourt parallaxX fois le déplacement de la caméra, recentrée modulo une tuile
        float relX = -(camPos.x - startCamPos.x) * (1f - parallaxX);
        relX = Mathf.Repeat(relX + tileSize.x * 0.5f, tileSize.x) - tileSize.x * 0.5f;

        // Y : légère parallaxe, bornée pour que le bas de la couche ne laisse jamais de trou à l'écran
        float relY = offsetY - (camPos.y - startCamPos.y) * (1f - parallaxY);
        float maxRelY = tileSize.y * 0.5f - halfViewHeight;
        relY = Mathf.Clamp(relY, offsetY - maxDriftY, Mathf.Max(maxRelY, offsetY - maxDriftY));

        Vector3 rel = new Vector3(relX, relY, 0f);

        // Pixel Perfect : la caméra est arrondie au pixel au rendu. On arrondit séparément la caméra
        // et le décalage, sinon les deux arrondis alternent et la couche oscille d'1 px quand la caméra ralentit.
        if (pixelPerfect != null && pixelPerfect.isActiveAndEnabled)
        {
            camPos = pixelPerfect.RoundToPixel(camPos);
            rel = pixelPerfect.RoundToPixel(rel);
        }

        transform.position = new Vector3(camPos.x + rel.x, camPos.y + rel.y, transform.position.z);
    }
}
