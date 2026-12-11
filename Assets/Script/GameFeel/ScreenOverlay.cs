using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Calques plein écran de GameFeel : vignette colorée (joueur touché) et fondu au noir (mort du joueur).
// Canvas en overlay au-dessus de tout, créé par GameFeelRunner : rien à placer dans la scène.
// Il survit au rechargement de scène : après une mort, l'écran noir se rouvre tout seul sur la nouvelle scène.
public class ScreenOverlay : MonoBehaviour
{
    // Vignette en grosses marches de 8 pixels de jeu (640x384), pour rester dans le style pixel art
    private const int VignetteWidth = 80;
    private const int VignetteHeight = 48;
    private const float FadeInAfterLoad = 0.5f;

    private RawImage vignette;
    private RawImage black;

    private Color vignetteColor;
    private float vignetteDuration;
    private float vignetteTimer = -1f;

    private float fadeFrom;
    private float fadeTo;
    private float fadeDuration;
    private float fadeTimer = -1f;

    // Vignette de la couleur donnée (alpha = intensité max), qui s'efface en duration secondes réelles
    public void Vignette(Color color, float duration)
    {
        // Une vignette plus faible n'écrase pas une plus forte en cours
        if (vignetteTimer >= 0f && CurrentVignetteAlpha() > color.a) return;
        vignetteColor = color;
        vignetteDuration = Mathf.Max(0.01f, duration);
        vignetteTimer = 0f;
        UpdateVignette();
    }

    // Écran vers le noir (alpha 1) ou depuis le noir (alpha 0), en secondes réelles
    public void Fade(float targetAlpha, float duration)
    {
        fadeFrom = black.color.a;
        fadeTo = Mathf.Clamp01(targetAlpha);
        fadeDuration = Mathf.Max(0.01f, duration);
        fadeTimer = 0f;
        UpdateFade();
    }

    private void Awake()
    {
        GameObject canvasObject = new GameObject("GameFeel Overlay");
        canvasObject.transform.SetParent(transform, false);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // au-dessus du HUD et des menus ; pas de GraphicRaycaster, donc aucun clic bloqué

        vignette = CreateImage(canvas.transform, "Vignette", CreateVignetteTexture());
        black = CreateImage(canvas.transform, "Fade", Texture2D.whiteTexture);
        black.color = new Color(0f, 0f, 0f, 0f);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        vignetteTimer = -1f;
        vignette.enabled = false;
        if (black.color.a > 0f) Fade(0f, FadeInAfterLoad);
    }

    private void Update()
    {
        if (vignetteTimer >= 0f)
        {
            vignetteTimer += Time.unscaledDeltaTime;
            UpdateVignette();
        }
        if (fadeTimer >= 0f)
        {
            fadeTimer += Time.unscaledDeltaTime;
            UpdateFade();
        }
    }

    private float CurrentVignetteAlpha()
    {
        float t = vignetteTimer / vignetteDuration;
        // Pleine sur le premier quart, puis s'efface
        return vignetteColor.a * (t < 0.25f ? 1f : 1f - (t - 0.25f) / 0.75f);
    }

    private void UpdateVignette()
    {
        if (vignetteTimer >= vignetteDuration)
        {
            vignetteTimer = -1f;
            vignette.enabled = false;
            return;
        }
        Color c = vignetteColor;
        c.a = CurrentVignetteAlpha();
        vignette.color = c;
        vignette.enabled = true;
    }

    private void UpdateFade()
    {
        float t = Mathf.Clamp01(fadeTimer / fadeDuration);
        black.color = new Color(0f, 0f, 0f, Mathf.Lerp(fadeFrom, fadeTo, t));
        black.enabled = black.color.a > 0f;
        if (t >= 1f) fadeTimer = -1f;
    }

    private static RawImage CreateImage(Transform parent, string name, Texture texture)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RawImage image = go.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        image.enabled = false;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image;
    }

    // Bords opaques, centre transparent, en trois paliers nets (pas de dégradé lisse)
    private static Texture2D CreateVignetteTexture()
    {
        Texture2D texture = new Texture2D(VignetteWidth, VignetteHeight, TextureFormat.RGBA32, false)
        {
            name = "GameFeel Vignette",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave
        };

        Color[] pixels = new Color[VignetteWidth * VignetteHeight];
        for (int y = 0; y < VignetteHeight; y++)
        {
            for (int x = 0; x < VignetteWidth; x++)
            {
                float u = (x + 0.5f) / VignetteWidth * 2f - 1f;
                float v = (y + 0.5f) / VignetteHeight * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = d < 0.8f ? 0f : d < 0.95f ? 0.3f : d < 1.1f ? 0.6f : 1f;
                pixels[y * VignetteWidth + x] = new Color(1f, 1f, 1f, a);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
