using UnityEngine;
using UnityEngine.Rendering.Universal;

// Met ce RectTransform à l'échelle de la Pixel Perfect Camera à l'intérieur d'un Canvas qui n'est pas
// en pixels du jeu (InventoryCanvas est en Scale With Screen Size, 1920x1080) : un pixel des sprites UI
// fait exactement un pixel du jeu, comme le HUD (HudPixelScaler).
[RequireComponent(typeof(RectTransform))]
public class UIPixelScale : MonoBehaviour
{
    [SerializeField] private int referenceWidth = 640;
    [SerializeField] private int referenceHeight = 384;

    Canvas rootCanvas;
    PixelPerfectCamera pixelPerfect;

    void OnEnable()
    {
        Apply();
    }

    void LateUpdate()
    {
        Apply();
    }

    void Apply()
    {
        if (rootCanvas == null)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            rootCanvas = canvas.rootCanvas;
        }
        if (pixelPerfect == null && Camera.main != null)
            pixelPerfect = Camera.main.GetComponent<PixelPerfectCamera>();

        int ratio = pixelPerfect != null && pixelPerfect.isActiveAndEnabled
            ? pixelPerfect.pixelRatio
            : Mathf.Min(Screen.width / referenceWidth, Screen.height / referenceHeight);
        ratio = Mathf.Max(1, ratio);

        float scale = ratio / Mathf.Max(0.0001f, rootCanvas.scaleFactor);
        if (!Mathf.Approximately(transform.localScale.x, scale))
            transform.localScale = new Vector3(scale, scale, 1f);
    }
}
