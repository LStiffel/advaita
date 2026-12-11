using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Échelle entière du HUD = zoom de la Pixel Perfect Camera : un pixel des sprites UI fait exactement
// un pixel du jeu, quelle que soit la résolution de la fenêtre.
[RequireComponent(typeof(CanvasScaler))]
public class HudPixelScaler : MonoBehaviour
{
    [SerializeField] private int referenceWidth = 640;
    [SerializeField] private int referenceHeight = 384;

    CanvasScaler scaler;
    PixelPerfectCamera pixelPerfect;

    void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
    }

    void LateUpdate()
    {
        if (pixelPerfect == null && Camera.main != null)
            pixelPerfect = Camera.main.GetComponent<PixelPerfectCamera>();

        int ratio = pixelPerfect != null && pixelPerfect.isActiveAndEnabled
            ? pixelPerfect.pixelRatio
            : Mathf.Min(Screen.width / referenceWidth, Screen.height / referenceHeight);
        ratio = Mathf.Max(1, ratio);

        if (!Mathf.Approximately(scaler.scaleFactor, ratio))
            scaler.scaleFactor = ratio;
    }
}
