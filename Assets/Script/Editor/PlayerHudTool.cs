using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Outil éditeur : construit le HUD du joueur (vie, endurance, expérience, potions, niveau) dans HUDCanvas
// avec les sprites de Art/UI/HUD (générés depuis MediavelFree.png / freeversion.png, potion = P_Red01 des icônes RPG),
// plus un rappel "I : inventaire" sous la planche du niveau.
// Les anciens groupes LifeAndRessource / ExperienceAndLevel sont désactivés, pas supprimés.
public static class PlayerHudTool
{
    static readonly string[] ScenePaths = { "Assets/Scenes/Advaita.unity", "Assets/Scenes/Demo.unity" };

    const string HudFolder = "Assets/Art/UI/HUD/";
    const string FramePath = HudFolder + "HUD_BarFrame.png";
    const string HealthFillPath = HudFolder + "HUD_BarFill_Health.png";
    const string StaminaFillPath = HudFolder + "HUD_BarFill_Stamina.png";
    const string ExperienceFillPath = HudFolder + "HUD_BarFill_Experience.png";
    const string TrailFillPath = HudFolder + "HUD_BarFill_Trail.png";
    const string PlankPath = HudFolder + "HUD_PlankWide.png";
    const string PotionPath = HudFolder + "HUD_Potion.png";
    const string BagPath = HudFolder + "HUD_Bag.png";     // Cainos Gunny Bag 01 réduit aux 2/3
    const string KeyPath = HudFolder + "HUD_KeyI.png";    // bouton crème de freeversion.png avec un "I"
    const string FontAssetPath = "Assets/Art/Font/Abaddon Bold Pixel.asset";

    const string CanvasName = "HUDCanvas";
    const string HudName = "PlayerHUD";
    static readonly string[] OldGroups = { "LifeAndRessource", "ExperienceAndLevel" };

    // Tout est en pixels du jeu (640x384) : HudPixelScaler applique le zoom entier de la Pixel Perfect Camera
    const int PixelsPerUnit = 32;
    internal const int FontPixelSize = 16;
    const int Margin = 6;
    const int HealthWidth = 128;
    const int StaminaWidth = 96;
    const int ExperienceWidth = 128;

    // Barre 61x12 : bouts de 8 px, zone de remplissage décalée de (6, 3), haute de 6 px
    const int BarHeight = 12;
    const int BarCap = 8;
    const int FillInsetX = 6;
    const int FillInsetY = 3;
    const int FillHeight = 6;
    const int PlankWidth = 45;
    const int PlankHeight = 29;
    const int TextTop = 8;   // haut des majuscules à 10 px sous le haut de la planche (centre du bois)

    static readonly Color TextColor = new Color32(243, 233, 210, 255);
    static readonly Color ShadowColor = new Color32(42, 22, 20, 255);

    [MenuItem("Tools/HUD/Build Player HUD (Advaita + Demo)")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();
        if (!ImportSprites()) return;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            Debug.LogError("Police introuvable : lancer d'abord Tools → Signs → Build Sign Bubble.");
            return;
        }

        string previousScene = SceneManager.GetActiveScene().path;
        foreach (string path in ScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (BuildInScene(font))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"HUD du joueur construit dans {path}");
            }
        }

        if (!string.IsNullOrEmpty(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    static bool ImportSprites()
    {
        bool ok = true;
        ok &= ConfigureSprite(FramePath, new Vector4(BarCap, 0, BarCap, 0));
        ok &= ConfigureSprite(HealthFillPath, new Vector4(1, 0, 1, 0));
        ok &= ConfigureSprite(StaminaFillPath, new Vector4(1, 0, 1, 0));
        ok &= ConfigureSprite(ExperienceFillPath, new Vector4(1, 0, 1, 0));
        ok &= ConfigureSprite(TrailFillPath, new Vector4(1, 0, 1, 0));
        ok &= ConfigureSprite(PlankPath, Vector4.zero);
        ok &= ConfigureSprite(PotionPath, Vector4.zero);
        ok &= ConfigureSprite(BagPath, Vector4.zero);
        ok &= ConfigureSprite(KeyPath, Vector4.zero);
        return ok;
    }

    static bool ConfigureSprite(string path, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Sprite introuvable : {path}");
            return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = border;
        importer.SaveAndReimport();
        return true;
    }

    static bool BuildInScene(TMP_FontAsset font)
    {
        GameObject canvasGo = GameObject.Find(CanvasName);
        if (canvasGo == null)
        {
            Debug.LogError($"{CanvasName} introuvable dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        var playerUI = Object.FindAnyObjectByType<PlayerUI>(FindObjectsInactive.Include);
        if (playerUI == null)
        {
            Debug.LogError($"Aucun PlayerUI dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        // Canvas en taille de pixel constante, 1 unité UI = 1 pixel de sprite (32 PPU)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.referencePixelsPerUnit = PixelsPerUnit;
        canvasGo.GetComponent<Canvas>().referencePixelsPerUnit = PixelsPerUnit;
        scaler.scaleFactor = 3;   // aperçu en mode édition ; HudPixelScaler prend le relais en jeu
        if (canvasGo.GetComponent<HudPixelScaler>() == null)
            canvasGo.AddComponent<HudPixelScaler>();

        foreach (string group in OldGroups)
        {
            Transform old = canvasGo.transform.Find(group);
            if (old != null)
                old.gameObject.SetActive(false);
        }

        Transform previous = canvasGo.transform.Find(HudName);
        if (previous != null)
            Object.DestroyImmediate(previous.gameObject);

        RectTransform hud = NewRect(HudName, canvasGo.transform);
        hud.anchorMin = Vector2.zero;
        hud.anchorMax = Vector2.one;
        hud.offsetMin = hud.offsetMax = Vector2.zero;

        // Haut gauche : vie, endurance, potions
        HudBar health = BuildBar("HealthBar", hud, TopLeft, new Vector2(Margin, -Margin), HealthWidth,
            HealthFillPath, withTrail: true, startValue: 1f);
        HudBar stamina = BuildBar("StaminaBar", hud, TopLeft, new Vector2(Margin, -(Margin + BarHeight + 2)), StaminaWidth,
            StaminaFillPath, withTrail: true, startValue: 1f);

        RectTransform potionPlank = BuildImage("Potions", hud, PlankPath, TopLeft, new Vector2(Margin, -(Margin + 2 * BarHeight + 6)));
        BuildImage("Icon", potionPlank, PotionPath, TopLeft, new Vector2(4, 0));
        HudLabel potions = BuildLabel("Count", potionPlank, font, new Vector2(26, -TextTop), centered: false, "x2");

        // Haut droite : niveau sur une planche, barre d'expérience à sa gauche
        RectTransform levelPlank = BuildImage("Level", hud, PlankPath, TopRight, new Vector2(-Margin, -Margin));
        HudLabel level = BuildLabel("Count", levelPlank, font, new Vector2(0, -TextTop), centered: true, "LV 1");
        CenterLabel(level, levelPlank, "LV 1");

        RectTransform inventoryPlank = BuildImage("InventoryHint", hud, PlankPath, TopRight,
            new Vector2(-Margin, -(Margin + PlankHeight + 2)));
        BuildImage("Bag", inventoryPlank, BagPath, TopLeft, new Vector2(6, -4));
        BuildImage("Key", inventoryPlank, KeyPath, TopLeft, new Vector2(25, -8));

        HudBar experience = BuildBar("ExperienceBar", hud, TopRight,
            new Vector2(-(Margin + PlankWidth + 2), -(Margin + 9)), ExperienceWidth,
            ExperienceFillPath, withTrail: false, startValue: 0f);

        var so = new SerializedObject(playerUI);
        so.FindProperty("healthBar").objectReferenceValue = health;
        so.FindProperty("staminaBar").objectReferenceValue = stamina;
        so.FindProperty("experienceBar").objectReferenceValue = experience;
        so.FindProperty("levelCounterText").objectReferenceValue = level;
        so.FindProperty("potionsCounterText").objectReferenceValue = potions;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    static readonly Vector2 TopLeft = new Vector2(0, 1);
    static readonly Vector2 TopRight = new Vector2(1, 1);

    static HudBar BuildBar(string name, Transform parent, Vector2 corner, Vector2 position, int width,
        string fillPath, bool withTrail, float startValue)
    {
        RectTransform frame = BuildImage(name, parent, FramePath, corner, position);
        frame.GetComponent<Image>().type = Image.Type.Sliced;
        frame.sizeDelta = new Vector2(width, BarHeight);

        RectTransform area = NewRect("FillArea", frame);
        area.anchorMin = area.anchorMax = area.pivot = TopLeft;
        area.anchoredPosition = new Vector2(FillInsetX, -FillInsetY);
        area.sizeDelta = new Vector2(width - 2 * FillInsetX, FillHeight);

        RectTransform trail = withTrail ? BuildFill("Trail", area, TrailFillPath) : null;
        RectTransform fill = BuildFill("Fill", area, fillPath);

        var bar = frame.gameObject.AddComponent<HudBar>();
        var so = new SerializedObject(bar);
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("trail").objectReferenceValue = trail;
        so.FindProperty("startValue").floatValue = startValue;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Aperçu en mode édition (HudBar recalcule tout dans Awake)
        int previewWidth = Mathf.RoundToInt(startValue * area.sizeDelta.x);
        fill.sizeDelta = new Vector2(previewWidth, 0);
        fill.GetComponent<Image>().enabled = previewWidth >= 2;
        if (trail != null)
        {
            trail.sizeDelta = fill.sizeDelta;
            trail.GetComponent<Image>().enabled = fill.GetComponent<Image>().enabled;
        }
        return bar;
    }

    static RectTransform BuildFill(string name, Transform area, string spritePath)
    {
        var rt = NewRect(name, area);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;

        // Ancré à gauche sur toute la hauteur : HudBar ne change que la largeur
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.zero;
        return rt;
    }

    static RectTransform BuildImage(string name, Transform parent, string spritePath, Vector2 corner, Vector2 position)
    {
        var rt = NewRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.raycastTarget = false;
        // Pas de SetNativeSize : le Canvas n'a pas encore repris le referencePixelsPerUnit du CanvasScaler
        rt.sizeDelta = image.sprite.rect.size;

        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.anchoredPosition = position;
        return rt;
    }

    internal static HudLabel BuildLabel(string name, RectTransform parent, TMP_FontAsset font, Vector2 position, bool centered, string text)
    {
        RectTransform root = NewRect(name, parent);
        root.anchorMin = root.anchorMax = root.pivot = TopLeft;
        root.anchoredPosition = position;
        root.sizeDelta = new Vector2(parent.sizeDelta.x, FontPixelSize);

        TextMeshProUGUI shadow = BuildText("Shadow", root, font, ShadowColor, new Vector2(1, -1), text);
        TextMeshProUGUI label = BuildText("Text", root, font, TextColor, Vector2.zero, text);

        var hudLabel = root.gameObject.AddComponent<HudLabel>();
        var so = new SerializedObject(hudLabel);
        so.FindProperty("label").objectReferenceValue = label;
        so.FindProperty("shadow").objectReferenceValue = shadow;
        so.FindProperty("centered").boolValue = centered;
        so.ApplyModifiedPropertiesWithoutUndo();
        return hudLabel;
    }

    static TextMeshProUGUI BuildText(string name, RectTransform parent, TMP_FontAsset font, Color color, Vector2 offset, string text)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offset;
        rt.offsetMax = offset;

        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = FontPixelSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    // Même calcul que HudLabel.Center, pour que l'aperçu en mode édition soit déjà centré
    internal static void CenterLabel(HudLabel label, RectTransform parent, string text)
    {
        var rt = (RectTransform)label.transform;
        var tmp = label.GetComponentsInChildren<TextMeshProUGUI>()[1];
        float textWidth = Mathf.Ceil(tmp.GetPreferredValues(text).x);
        rt.anchoredPosition = new Vector2(Mathf.Round((parent.sizeDelta.x - textWidth) / 2f), rt.anchoredPosition.y);
    }

    internal static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }
}
