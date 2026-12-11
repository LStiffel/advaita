using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Outil éditeur : construit la boîte de dialogue (DialogueBox) dans DialogueCanvas, avec les sprites de
// l'inventaire : planche en bas de l'écran, portrait du personnage à gauche dans un cadre, nom sur une
// planche au-dessus, texte écrit lettre par lettre (DialogueManager) et flèche "suite" en bas à droite.
// L'ancien DialoguePanel est désactivé, pas supprimé. Relançable sans risque.
public static class DialogueUITool
{
    static readonly string[] ScenePaths = { "Assets/Scenes/Advaita.unity", "Assets/Scenes/Demo.unity" };

    const string InventoryFolder = "Assets/Art/UI/Inventory/";
    const string BoardPath = InventoryFolder + "INV_Board.png";
    const string PlankPath = InventoryFolder + "INV_TitlePlank.png";
    const string SlotPath = InventoryFolder + "INV_Slot.png";
    const string ArrowPath = "Assets/Art/UI/Dialogue/DLG_Arrow.png";
    const string TypingSoundPath = "Assets/Audio/Dialogue/DLG_TypeBlip.wav";
    const string FontAssetPath = "Assets/Art/Font/Abaddon Bold Pixel.asset";

    const string BoxName = "DialogueBox";
    const string OldPanelName = "DialoguePanel";

    // Tout est en pixels du jeu (640x384)
    const int PixelsPerUnit = 32;
    const int BoxWidth = 480;
    const int BoxHeight = 100;
    const int BottomMargin = 6;
    const int Padding = 16;            // bord du cadre (13) + 3
    const int PortraitSize = 68;
    const int PortraitInset = 4;       // bord du cadre INV_Slot
    const int PortraitTextGap = 8;
    const int TextTop = 18;            // laisse la place à la planche du nom
    const int NamePlateWidth = 110;
    const int NamePlateOverhang = 12;  // la planche du nom déborde au-dessus de la boîte
    const int NameTextTop = 8;
    const int ChoiceRowHeight = 18;
    const int ChoiceCount = 3;
    const float PreviewScale = 2f;     // aperçu en mode édition ; UIPixelScale prend le relais en jeu

    static int TextLeft => Padding + PortraitSize + PortraitTextGap;

    static readonly Color TextColor = new Color32(243, 233, 210, 255);
    static readonly Color ShadowColor = new Color32(42, 22, 20, 255);
    static readonly Color SelectedChoiceColor = new Color32(255, 214, 102, 255);

    static float canvasReferencePpu = 100f;

    [MenuItem("Tools/Dialogue/Build Dialogue UI (Advaita + Demo)")]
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
                Debug.Log($"Boîte de dialogue construite dans {path}");
            }
        }

        if (!string.IsNullOrEmpty(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    static bool ImportSprites()
    {
        bool ok = true;
        ok &= ConfigureSprite(BoardPath, new Vector4(13, 13, 13, 13));
        ok &= ConfigureSprite(PlankPath, new Vector4(13, 0, 13, 0));
        ok &= ConfigureSprite(SlotPath, new Vector4(4, 4, 4, 4));
        ok &= ConfigureSprite(ArrowPath, Vector4.zero);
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
        var manager = Object.FindAnyObjectByType<DialogueManager>(FindObjectsInactive.Include);
        if (manager == null || manager.dialoguePanel == null)
        {
            Debug.LogError($"DialogueManager (ou son dialoguePanel) introuvable dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        Transform canvas = manager.dialoguePanel.transform.parent;
        var scaler = canvas.GetComponentInParent<CanvasScaler>(true);
        canvasReferencePpu = scaler != null ? scaler.referencePixelsPerUnit : 100f;

        Transform oldPanel = canvas.Find(OldPanelName);
        if (oldPanel != null)
            oldPanel.gameObject.SetActive(false);

        Transform previous = canvas.Find(BoxName);
        if (previous != null)
            Object.DestroyImmediate(previous.gameObject);

        // Boîte en bas, centrée
        RectTransform box = PlayerHudTool.NewRect(BoxName, canvas);
        box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0f);
        box.sizeDelta = new Vector2(BoxWidth, BoxHeight);
        box.anchoredPosition = new Vector2(0, BottomMargin);
        box.localScale = new Vector3(PreviewScale, PreviewScale, 1f);
        box.gameObject.AddComponent<UIPixelScale>();

        RectTransform board = BuildImage("Board", box, BoardPath, Image.Type.Tiled);
        Stretch(board, 0, 0, 0, 0);

        // Portrait à gauche
        RectTransform frame = BuildImage("PortraitFrame", box, SlotPath, Image.Type.Sliced);
        PlaceTopLeft(frame, Padding, (BoxHeight - PortraitSize) / 2, PortraitSize, PortraitSize);

        RectTransform portrait = PlayerHudTool.NewRect("Portrait", frame);
        Stretch(portrait, PortraitInset, PortraitInset, PortraitInset, PortraitInset);
        var portraitImage = portrait.gameObject.AddComponent<Image>();
        portraitImage.preserveAspect = true;
        portraitImage.raycastTarget = false;

        // Nom sur une planche, à cheval sur le haut de la boîte
        RectTransform namePlate = BuildImage("NamePlate", box, PlankPath, Image.Type.Sliced);
        namePlate.anchorMin = namePlate.anchorMax = namePlate.pivot = new Vector2(0, 1);
        namePlate.anchoredPosition = new Vector2(Padding - 4, NamePlateOverhang);
        namePlate.sizeDelta = new Vector2(NamePlateWidth, namePlate.sizeDelta.y);
        HudLabel nameLabel = PlayerHudTool.BuildLabel("Name", namePlate, font, new Vector2(0, -NameTextTop), centered: true, "Name");
        PlayerHudTool.CenterLabel(nameLabel, namePlate, "Name");

        // Texte de la ligne, avec ombre d'un pixel (police bitmap)
        RectTransform textArea = PlayerHudTool.NewRect("TextArea", box);
        Stretch(textArea, TextLeft, Padding, TextTop, Padding);
        TextMeshProUGUI shadow = BuildText("Shadow", textArea, font, ShadowColor, new Vector2(1, -1), wrap: true);
        TextMeshProUGUI text = BuildText("Text", textArea, font, TextColor, Vector2.zero, wrap: true);
        shadow.text = text.text = "Bonjour recrue, demain on part pour le front...";

        // Choix : même zone que le texte, une ligne par choix
        RectTransform choices = PlayerHudTool.NewRect("Choices", textArea);
        Stretch(choices, 0, 0, 0, 0);
        var choiceTexts = new TextMeshProUGUI[ChoiceCount];
        var choiceShadows = new TextMeshProUGUI[ChoiceCount];
        for (int i = 0; i < ChoiceCount; i++)
        {
            RectTransform row = PlayerHudTool.NewRect("Choice" + (i + 1), choices);
            row.anchorMin = new Vector2(0, 1);
            row.anchorMax = new Vector2(1, 1);
            row.pivot = new Vector2(0, 1);
            row.anchoredPosition = new Vector2(0, -i * ChoiceRowHeight);
            row.sizeDelta = new Vector2(0, ChoiceRowHeight);
            choiceShadows[i] = BuildText("Shadow", row, font, ShadowColor, new Vector2(1, -1), wrap: false);
            choiceTexts[i] = BuildText("Text", row, font, TextColor, Vector2.zero, wrap: false);
        }
        choices.gameObject.SetActive(false);

        // Flèche "suite" en bas à droite
        RectTransform arrow = BuildImage("ContinueArrow", box, ArrowPath, Image.Type.Simple);
        arrow.anchorMin = arrow.anchorMax = arrow.pivot = new Vector2(1, 0);
        arrow.anchoredPosition = new Vector2(-Padding, Padding - 4);
        arrow.gameObject.SetActive(false);

        box.gameObject.SetActive(false);   // DialogueManager l'affiche au début d'un dialogue

        var so = new SerializedObject(manager);
        so.FindProperty("dialoguePanel").objectReferenceValue = box.gameObject;
        so.FindProperty("dialogueText").objectReferenceValue = text;
        so.FindProperty("dialogueTextShadow").objectReferenceValue = shadow;
        so.FindProperty("choiceContainer").objectReferenceValue = choices.gameObject;
        AssignArray(so.FindProperty("choiceTexts"), choiceTexts);
        AssignArray(so.FindProperty("choiceShadows"), choiceShadows);
        so.FindProperty("choiceColor").colorValue = TextColor;
        so.FindProperty("selectedChoiceColor").colorValue = SelectedChoiceColor;
        so.FindProperty("portraitFrame").objectReferenceValue = frame.gameObject;
        so.FindProperty("portraitImage").objectReferenceValue = portraitImage;
        so.FindProperty("namePlate").objectReferenceValue = namePlate.gameObject;
        so.FindProperty("speakerNameLabel").objectReferenceValue = nameLabel;
        so.FindProperty("textArea").objectReferenceValue = textArea;
        so.FindProperty("textAreaLeftWithoutPortrait").floatValue = Padding;
        so.FindProperty("continueIndicator").objectReferenceValue = arrow.gameObject;

        // Son de frappe : AudioSource 2D sur le DialogueManager
        var audio = manager.GetComponent<AudioSource>();
        if (audio == null) audio = manager.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.loop = false;
        audio.spatialBlend = 0f;
        so.FindProperty("typingAudio").objectReferenceValue = audio;
        so.FindProperty("typingSound").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(TypingSoundPath);
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    static void AssignArray(SerializedProperty array, Object[] values)
    {
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }

    static TextMeshProUGUI BuildText(string name, RectTransform parent, TMP_FontAsset font, Color color, Vector2 offset, bool wrap)
    {
        RectTransform rt = PlayerHudTool.NewRect(name, parent);
        Stretch(rt, 0, 0, 0, 0);
        rt.offsetMin += offset;
        rt.offsetMax += offset;

        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = PlayerHudTool.FontPixelSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.text = "";
        return tmp;
    }

    static RectTransform BuildImage(string name, Transform parent, string spritePath, Image.Type type)
    {
        RectTransform rt = PlayerHudTool.NewRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.type = type;
        image.raycastTarget = false;
        // DialogueCanvas a 100 PPU de référence : un pixel de bordure du sprite = un pixel du jeu
        image.pixelsPerUnitMultiplier = canvasReferencePpu / image.sprite.pixelsPerUnit;
        rt.sizeDelta = image.sprite.rect.size;
        return rt;
    }

    // Remplit le parent, avec des marges en pixels du jeu
    static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static void PlaceTopLeft(RectTransform rt, int x, int y, int width, int height)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(width, height);
    }
}
