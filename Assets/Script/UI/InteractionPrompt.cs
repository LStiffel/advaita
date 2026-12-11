using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Petite étiquette "E - talk" / "E - open" au-dessus d'un objet interactif, visible quand le joueur
// est dans le trigger de l'objet. Le propriétaire (Chest, DialogueTrigger...) indique via isAvailable
// si l'interaction est possible (coffre déjà ouvert, dialogue en cours...).
// L'étiquette est construite au lancement : seules la police et le cadre sont à renseigner
// (Tools → Interaction → Add Interaction Prompts le fait pour les prefabs).
[RequireComponent(typeof(Collider2D))]
public class InteractionPrompt : MonoBehaviour
{
    const int PixelsPerUnit = 32;
    const int FontPixelSize = 16;
    const int PaddingX = 6, PaddingTop = 4, PaddingBottom = 5; // pixels du jeu, cadre de 4 px compris

    public string verb = "interact";
    public Func<bool> isAvailable;

    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Sprite frame;
    [SerializeField] private int gapAboveSprite = 3;    // en pixels du jeu
    [SerializeField] private float heightOverride = 0f; // > 0 : hauteur fixe (unités) au lieu du haut du sprite
    [SerializeField] private Color panelTint = new Color32(72, 58, 50, 235);
    [SerializeField] private Color textColor = new Color32(243, 233, 210, 255);
    [SerializeField] private Color keyColor = new Color32(240, 196, 92, 255);
    [SerializeField] private float fadeDuration = 0.12f;
    [SerializeField] private float riseDistance = 0.125f; // 4 pixels à 32 PPU

    private CanvasGroup group;
    private RectTransform root;
    private RectTransform panel;
    private TextMeshProUGUI label;
    private Vector3 restPosition;
    private Coroutine fadeRoutine;
    private bool shown;

    private int playerCollidersInside;
    private InputAction interactAction;

    private void Awake()
    {
        Build();
    }

    private void OnEnable()
    {
        ControlSettings.BindingsChanged += OnBindingsChanged;
    }

    private void OnBindingsChanged()
    {
        if (shown)
            RefreshText();
    }

    private void OnDisable()
    {
        ControlSettings.BindingsChanged -= OnBindingsChanged;
        playerCollidersInside = 0;
        shown = false;
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = null;
        if (group != null)
        {
            group.alpha = 0f;
            group.gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerCollidersInside++;
        if (interactAction == null)
        {
            var playerInput = other.GetComponentInParent<PlayerInput>();
            if (playerInput != null)
            {
                ControlSettings.Register(playerInput.actions);
                interactAction = playerInput.actions["BasicAction"];
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerCollidersInside = Mathf.Max(0, playerCollidersInside - 1);
    }

    private void Update()
    {
        bool show = playerCollidersInside > 0 && (isAvailable == null || isAvailable());
        if (show != shown)
        {
            shown = show;
            if (show)
                RefreshText();
            Fade(show);
        }
    }

    private void LateUpdate()
    {
        // Compense l'échelle de l'objet (ex. PNJ retourné avec scale.x = -1) pour garder 1 unité de canvas = 1 pixel, texte à l'endroit
        Vector3 parentScale = transform.lossyScale;
        root.localScale = new Vector3(1f / (PixelsPerUnit * parentScale.x), 1f / (PixelsPerUnit * parentScale.y), 1f);
    }

    private void RefreshText()
    {
        string key = ColorUtility.ToHtmlStringRGB(keyColor);
        label.text = $"<color=#{key}>{ControlSettings.GetKeyName(interactAction, "E")}</color> - {ControlSettings.Format(verb)}";

        // Largeur paire pour rester alignée sur la grille de pixels (pivot au centre)
        Vector2 textSize = label.GetPreferredValues(label.text);
        float width = Mathf.Ceil((Mathf.Ceil(textSize.x) + 2 * PaddingX) / 2f) * 2f;
        panel.sizeDelta = new Vector2(width, Mathf.Ceil(textSize.y) + PaddingTop + PaddingBottom);
    }

    private void Build()
    {
        var go = new GameObject("InteractionPrompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        root = (RectTransform)go.transform;
        root.SetParent(transform, false);
        root.sizeDelta = Vector2.zero;
        root.pivot = new Vector2(0.5f, 0f);

        // Juste au-dessus du sprite le plus haut de l'objet, calé sur la grille de pixels
        float top = heightOverride > 0f ? transform.position.y + heightOverride : GetSpriteTop();
        top = Mathf.Round((top + gapAboveSprite / (float)PixelsPerUnit) * PixelsPerUnit) / PixelsPerUnit;
        root.position = new Vector3(transform.position.x, top, transform.position.z);
        restPosition = root.localPosition;

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.referencePixelsPerUnit = PixelsPerUnit; // bordure 9-slice de 4 px = 4 pixels du jeu
        canvas.sortingOrder = 100;

        group = go.GetComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        var panelGo = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel = (RectTransform)panelGo.transform;
        panel.SetParent(root, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = Vector2.zero;

        var image = panelGo.GetComponent<Image>();
        image.sprite = frame;
        image.type = Image.Type.Sliced;
        image.color = frame != null ? panelTint : Color.clear;
        image.raycastTarget = false;

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        var labelRect = (RectTransform)labelGo.transform;
        labelRect.SetParent(panel, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(PaddingX, PaddingBottom);
        labelRect.offsetMax = new Vector2(-PaddingX, -PaddingTop);

        label = labelGo.GetComponent<TextMeshProUGUI>();
        if (font != null)
            label.font = font;
        label.fontSize = FontPixelSize;
        label.color = textColor;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        LateUpdate();
        group.alpha = 0f;
        go.SetActive(false);
    }

    private float GetSpriteTop()
    {
        float top = float.NegativeInfinity;
        // Sommets du maillage (Tight) plutôt que bounds : une frame de spritesheet peut être bien plus
        // haute que le personnage (vide transparent au-dessus de la tête)
        foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr.sprite == null) continue;

            float spriteTop = float.NegativeInfinity;
            foreach (Vector2 v in sr.sprite.vertices)
            {
                Vector3 local = new Vector3(sr.flipX ? -v.x : v.x, sr.flipY ? -v.y : v.y, 0f);
                spriteTop = Mathf.Max(spriteTop, sr.transform.TransformPoint(local).y);
            }
            top = Mathf.Max(top, float.IsNegativeInfinity(spriteTop) ? sr.bounds.max.y : spriteTop);
        }
        return float.IsNegativeInfinity(top) ? transform.position.y + 1f : top;
    }

    private void Fade(bool show)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(show));
    }

    private IEnumerator FadeRoutine(bool show)
    {
        group.gameObject.SetActive(true);

        float targetAlpha = show ? 1f : 0f;
        Vector3 hiddenPosition = restPosition - Vector3.up * riseDistance / transform.lossyScale.y;

        while (!Mathf.Approximately(group.alpha, targetAlpha))
        {
            group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.deltaTime / fadeDuration);
            float eased = 1f - (1f - group.alpha) * (1f - group.alpha);
            root.localPosition = Vector3.Lerp(hiddenPosition, restPosition, eased);
            yield return null;
        }

        group.alpha = targetAlpha;
        root.localPosition = show ? restPosition : hiddenPosition;

        if (!show)
            group.gameObject.SetActive(false);

        fadeRoutine = null;
    }

#if UNITY_EDITOR
    // Ajout manuel du composant : on renseigne directement la police et le cadre des panneaux
    private void Reset()
    {
        font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/Font/Abaddon Bold Pixel.asset");
        frame = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/Art/UI/Complete_UI_Essential_Pack_Free/Complete_UI_Essential_Pack_Free/01_Flat_Theme/Sprites/UI_Flat_Frame01a.png");
    }
#endif
}
