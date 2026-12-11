using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Stabilise la caméra Pixel Perfect quand elle ralentit.
// Le Pixel Perfect Camera arrondit la position au pixel le plus proche : quand la caméra s'arrête
// près d'une demi-case, les micro-mouvements du joueur la font basculer d'un pixel à l'autre
// et tout le décor tremble. On arrondit ici avec une hystérésis : la position arrondie ne change
// que si la vraie position s'en éloigne nettement de plus d'un demi-pixel.
// À placer sur la Main Camera (avec le CinemachineBrain et le Pixel Perfect Camera).
[RequireComponent(typeof(Camera))]
public class PixelCameraStabilizer : MonoBehaviour
{
    [Tooltip("Marge au-delà du demi-pixel avant de changer de pixel (en fraction de pixel)")]
    [Range(0f, 0.45f)] public float hysteresis = 0.25f;

    Camera cam;
    PixelPerfectCamera pixelPerfect;
    Vector2 snapped;
    bool hasSnapped;

    void Awake()
    {
        cam = GetComponent<Camera>();
        pixelPerfect = GetComponent<PixelPerfectCamera>();
    }

    // OnEnable s'exécute avant les Start des ParallaxLayer : on est donc appelé avant eux
    // et ils lisent la position déjà stabilisée.
    void OnEnable() => CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
    void OnDisable() => CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

    void OnCameraUpdated(CinemachineBrain brain)
    {
        if (brain.OutputCamera != cam || pixelPerfect == null || !pixelPerfect.isActiveAndEnabled
            || pixelPerfect.gridSnapping == PixelPerfectCamera.GridSnapping.None)
            return;

        float unit = 1f / pixelPerfect.assetsPPU;
        Vector3 pos = transform.position;

        if (!hasSnapped)
        {
            snapped = Round(pos, unit);
            hasSnapped = true;
        }

        float threshold = unit * (0.5f + hysteresis);
        if (Mathf.Abs(pos.x - snapped.x) > threshold)
            snapped.x = Mathf.Round(pos.x / unit) * unit;
        if (Mathf.Abs(pos.y - snapped.y) > threshold)
            snapped.y = Mathf.Round(pos.y / unit) * unit;

        // Déjà sur la grille : l'arrondi du Pixel Perfect Camera ne changera plus rien
        transform.position = new Vector3(snapped.x, snapped.y, pos.z);
    }

    static Vector2 Round(Vector3 p, float unit) =>
        new Vector2(Mathf.Round(p.x / unit) * unit, Mathf.Round(p.y / unit) * unit);
}
