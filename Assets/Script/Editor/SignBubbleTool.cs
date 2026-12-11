using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

// Outil éditeur : prépare la police pixel (Abaddon Bold, m5x7 en secours) et le cadre UI, puis construit
// la bulle de texte (Canvas world space) dans le prefab Sign.
public static class SignBubbleTool
{
    const string PrefabPath = "Assets/Prefab/Sign/Sign.prefab";
    // Abaddon n'a que l'ASCII : les accents viennent de m5x7 (police de secours TMP)
    const string FontPath = "Assets/Art/Font/Abaddon_Fonts/Abaddon_Fonts/Abaddon-Bold.ttf";
    const string FontAssetPath = "Assets/Art/Font/Abaddon Bold Pixel.asset";
    const string FallbackFontPath = "Assets/Art/Font/m5x7.ttf";
    const string FallbackFontAssetPath = "Assets/Art/Font/m5x7 Pixel.asset";
    const string FramePath = "Assets/Art/UI/Complete_UI_Essential_Pack_Free/Complete_UI_Essential_Pack_Free/01_Flat_Theme/Sprites/UI_Flat_Frame01a.png";
    const string BubbleName = "Bubble";

    // Abaddon et m5x7 : 1 pixel de police = 64 unités sur 1024 → taille 16 = 1 pixel de police par pixel du jeu
    const int FontPixelSize = 16;
    const int PixelsPerUnit = 32;
    const int FrameBorder = 4;

    const float BubbleHeight = 1.75f;   // bas de la bulle, juste au-dessus du panneau (46 px)
    const float BubbleWidth = 144f;     // en pixels du jeu
    const int SortingOrder = 100;

    // Cadre gris teinté en brun foncé pour s'accorder au bois Cainos, texte crème
    static readonly Color PanelTint = new Color32(72, 58, 50, 235);
    static readonly Color TextColor = new Color32(243, 233, 210, 255);
    static readonly Color HintColor = new Color32(196, 172, 128, 255);

    const string PreloadedCharacters =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "àâäçéèêëîïôöùûüÿœÀÂÇÉÈÊËÎÏÔÙÛŒ«»…";

    [MenuItem("Tools/Signs/Build Sign Bubble")]
    public static void Build()
    {
        Sprite frame = PrepareFrameSprite();
        TMP_FontAsset fallback = GetOrCreateFontAsset(FallbackFontPath, FallbackFontAssetPath, "m5x7 Pixel");
        TMP_FontAsset font = GetOrCreateFontAsset(FontPath, FontAssetPath, "Abaddon Bold Pixel");
        if (frame == null || font == null || fallback == null) return;

        font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();

        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Le prefab était sauvegardé à une position monde : on le recentre
            root.transform.localPosition = Vector3.zero;

            var trigger = root.GetComponent<BoxCollider2D>();
            if (trigger == null)
            {
                trigger = root.AddComponent<BoxCollider2D>();
                trigger.size = new Vector2(3f, 2f);
                trigger.offset = new Vector2(0f, 1f);
            }
            trigger.isTrigger = true;

            Transform old = root.transform.Find(BubbleName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var (group, label, pageHint) = BuildBubble(root.transform, frame, font);

            var sign = root.GetComponent<SignPost>();
            if (sign == null)
                sign = root.AddComponent<SignPost>();

            var so = new SerializedObject(sign);
            so.FindProperty("bubble").objectReferenceValue = group;
            so.FindProperty("label").objectReferenceValue = label;
            so.FindProperty("pageHint").objectReferenceValue = pageHint;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log($"Bulle de texte construite dans {PrefabPath}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static (CanvasGroup, TextMeshProUGUI, TextMeshProUGUI) BuildBubble(Transform parent, Sprite frame, TMP_FontAsset font)
    {
        // Canvas : 1 unité de canvas = 1 pixel du jeu
        var bubble = new GameObject(BubbleName, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var bubbleRect = (RectTransform)bubble.transform;
        bubbleRect.SetParent(parent, false);
        bubbleRect.localPosition = new Vector3(0f, BubbleHeight, 0f);
        bubbleRect.localScale = Vector3.one / PixelsPerUnit;
        bubbleRect.sizeDelta = new Vector2(BubbleWidth, 0f);
        bubbleRect.pivot = new Vector2(0.5f, 0f);

        var canvas = bubble.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.referencePixelsPerUnit = PixelsPerUnit; // bordure 9-slice de 4 px = 4 pixels du jeu
        canvas.sortingOrder = SortingOrder;

        var group = bubble.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // Panneau : largeur réglée par SignPost selon le texte, hauteur qui s'adapte, grandit vers le haut
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(bubbleRect, false);
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(BubbleWidth, 0f);

        var image = panel.GetComponent<Image>();
        image.sprite = frame;
        image.type = Image.Type.Sliced;
        image.color = PanelTint;
        image.raycastTarget = false;

        var layout = panel.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(7, 7, 5, 6);
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = panel.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(panelRect, false);

        var label = labelGo.GetComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = FontPixelSize;
        label.color = TextColor;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        label.text = "Texte du panneau";

        // Indicateur de page "[E] 1/3 >", en bas à droite, hors du layout
        var hintGo = new GameObject("PageHint", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        var hintRect = (RectTransform)hintGo.transform;
        hintRect.SetParent(panelRect, false);
        hintRect.anchorMin = hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(1f, 0f);
        hintRect.anchoredPosition = new Vector2(-6f, 1f);
        hintRect.sizeDelta = new Vector2(96f, 16f);
        hintGo.GetComponent<LayoutElement>().ignoreLayout = true;

        var hint = hintGo.GetComponent<TextMeshProUGUI>();
        hint.font = font;
        hint.fontSize = FontPixelSize;
        hint.color = HintColor;
        hint.alignment = TextAlignmentOptions.BottomRight;
        hint.textWrappingMode = TextWrappingModes.NoWrap;
        hint.raycastTarget = false;
        hint.text = "[E] 1/2 >";
        hintGo.SetActive(false);

        return (group, label, hint);
    }

    static Sprite PrepareFrameSprite()
    {
        var importer = AssetImporter.GetAtPath(FramePath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Cadre introuvable : {FramePath}");
            return null;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.spriteBorder = new Vector4(FrameBorder, FrameBorder, FrameBorder, FrameBorder);
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
    }

    static TMP_FontAsset GetOrCreateFontAsset(string fontPath, string assetPath, string assetName)
    {
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;

        var font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (font == null)
        {
            Debug.LogError($"Police introuvable : {fontPath}");
            return null;
        }

        // Rendu bitmap (pas SDF) à la taille native : pixels nets
        var fontAsset = TMP_FontAsset.CreateFontAsset(font, FontPixelSize, 1,
            GlyphRenderMode.RASTER_HINTED, 256, 256, AtlasPopulationMode.Dynamic, true);
        fontAsset.name = assetName;

        AssetDatabase.CreateAsset(fontAsset, assetPath);

        Texture2D atlas = fontAsset.atlasTexture;
        atlas.name = assetName + " Atlas";
        atlas.filterMode = FilterMode.Point;
        AssetDatabase.AddObjectToAsset(atlas, fontAsset);

        fontAsset.material.name = assetName + " Material";
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        fontAsset.TryAddCharacters(PreloadedCharacters, out string missing);
        if (!string.IsNullOrEmpty(missing))
            Debug.Log($"Caractères absents de {assetName} : {missing}");

        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return fontAsset;
    }
}
