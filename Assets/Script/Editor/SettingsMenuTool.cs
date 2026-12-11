using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Outil éditeur : construit le menu pause (Échap) et ses pages Controls et Sound dans la scène ouverte,
// habillés comme l'inventaire (planche, planche du titre, cases sombres pour les touches, planches pour les boutons)
// et le HUD (cadre et remplissage de barre pour les curseurs de volume).
// Tout est en pixels du jeu ; SettingsMenu agrandit les fenêtres du plus grand facteur entier qui tient à l'écran.
// Relançable : l'ancien SettingsCanvas est remplacé, les listes de touches (entries) et de volumes du composant sont conservées.
public static class SettingsMenuTool
{
    internal const string FontAssetPath = "Assets/Art/Font/Abaddon Bold Pixel.asset";
    internal const string InputActionsPath = "Assets/InputAsset/PlayerInputActions.inputactions";
    const string Folder = "Assets/Art/UI/Inventory/";
    const string BoardPath = Folder + "INV_Board.png";
    const string PlankPath = Folder + "INV_TitlePlank.png";
    const string BeamPath = Folder + "INV_Beam.png";
    const string SlotPath = Folder + "INV_Slot.png";
    const string HoverPath = Folder + "INV_SlotHover.png";
    const string HudFolder = "Assets/Art/UI/HUD/";
    const string BarFramePath = HudFolder + "HUD_BarFrame.png";
    const string BarFillPath = HudFolder + "HUD_BarFill_Experience.png";

    const string CanvasName = "SettingsCanvas";
    const string MainMenuLabel = "Main menu";
    const string MainScenePath = "Assets/Scenes/Advaita.unity";

    // Pixels du jeu
    internal const int PixelsPerUnit = 32;
    internal const int Padding = 19;           // bord du cadre (13) + 6
    internal const int ContentTop = 33;        // sous la planche du titre
    const int TitleWidth = 110;
    const int TitleOverhang = 12;
    const int PlankTextTop = 8;
    const int LabelWidth = 104;
    const int KeyWidth = 96;        // "LEFT ARROW", "NUM MULTIPLY"... (~90 px) tiennent dans la case
    const int KeyGap = 8;
    const int RowHeight = 24;
    const int RowGap = 4;
    const int RowTextTop = 5;         // (24 - 16) / 2, ajusté à l'œil pour la police Abaddon
    const int DividerMargin = 8;
    const int DividerWidth = 8;
    const int HintGap = 6;
    const int HintHeight = 16;
    const int FooterGap = 6;
    const int ButtonWidth = 80;
    internal const int ButtonHeight = 29;      // hauteur de la planche
    const int ButtonSpacing = 12;
    internal const int BottomPadding = 17;
    internal const int MenuButtonWidth = 110;  // boutons du menu pause, empilés
    internal const int MenuButtonGap = 6;
    const int SliderWidth = 128;
    const int ValueWidth = 40;        // "100%"
    // Cadre de barre du HUD (61x12) : bouts de 8 px, remplissage décalé de (6, 3), haut de 6 px
    const int BarHeight = 12;
    const int FillInsetX = 6;
    const int FillInsetY = 3;
    const int FillHeight = 6;
    const float PreviewScale = 2f;    // aperçu en mode édition ; SettingsMenu prend le relais en jeu

    internal static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.55f);
    internal static readonly Color KeyColor = new Color32(240, 196, 92, 255);

    static int ColumnWidth => LabelWidth + KeyGap + KeyWidth;
    static int VolumeRowWidth => LabelWidth + KeyGap + SliderWidth + KeyGap + ValueWidth;

    [MenuItem("Tools/Settings/Build Settings Menu")]
    public static void Build()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            Debug.LogError($"Police introuvable : {FontAssetPath}");
            return;
        }
        foreach (string path in new[] { BoardPath, PlankPath, BeamPath, SlotPath, HoverPath })
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
            {
                Debug.LogError($"Sprite introuvable : {path} (lancer d'abord Tools → Inventory → Build Inventory UI)");
                return;
            }
        }
        foreach (string path in new[] { BarFramePath, BarFillPath })
        {
            if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
            {
                Debug.LogError($"Sprite introuvable : {path} (lancer d'abord Tools → HUD → Build Player HUD (Advaita + Demo))");
                return;
            }
        }

        var menu = Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        if (menu == null)
        {
            var go = new GameObject("SettingsMenu");
            Undo.RegisterCreatedObjectUndo(go, "Build Settings Menu");
            menu = go.AddComponent<SettingsMenu>();
        }

        Transform old = menu.transform.Find(CanvasName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        Undo.RecordObject(menu, "Build Settings Menu");
        GameObject canvas = BuildCanvas(menu, font);
        canvas.SetActive(false);   // caché dans la scène ; SettingsMenu l'affiche avec Échap

        EditorSceneManager.MarkSceneDirty(menu.gameObject.scene);
        Selection.activeGameObject = menu.gameObject;
        Debug.Log($"Menu pause construit dans {menu.gameObject.scene.name} (Échap en jeu). Sauvegarder la scène.");
    }

    // Ajoute "Main menu" au-dessus de Quit dans le menu pause existant d'Advaita, sans reconstruire le reste
    // (les retouches faites à la main sont conservées) : la fenêtre s'agrandit d'un bouton, Quit descend d'un cran.
    [MenuItem("Tools/Settings/Add Main Menu Button (Advaita)")]
    public static void AddMainMenuButton()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            Debug.LogError($"Police introuvable : {FontAssetPath}");
            return;
        }

        string previousScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

        var menu = Object.FindAnyObjectByType<SettingsMenu>(FindObjectsInactive.Include);
        var so = menu != null ? new SerializedObject(menu) : null;
        var window = so?.FindProperty("pauseWindow").objectReferenceValue as RectTransform;
        var quit = so?.FindProperty("quitButton").objectReferenceValue as Button;
        if (window == null || quit == null)
        {
            Debug.LogError("Menu pause introuvable dans Advaita : lancer d'abord Tools → Settings → Build Settings Menu.");
        }
        else if (so.FindProperty("mainMenuButton").objectReferenceValue != null)
        {
            Debug.Log("Le menu pause d'Advaita a déjà un bouton Main menu.");
        }
        else
        {
            var quitRect = (RectTransform)quit.transform;
            int step = ButtonHeight + MenuButtonGap;
            int x = Mathf.RoundToInt(quitRect.anchoredPosition.x);
            int y = Mathf.RoundToInt(-quitRect.anchoredPosition.y);

            Undo.RecordObjects(new Object[] { window, quitRect }, "Add Main Menu Button");
            window.sizeDelta += new Vector2(0, step);
            quitRect.anchoredPosition -= new Vector2(0, step);

            Button button = BuildPlankButton(window, font, MainMenuLabel, x, y, Mathf.RoundToInt(quitRect.sizeDelta.x));
            button.colors = quit.colors;
            button.transform.SetSiblingIndex(quitRect.GetSiblingIndex());
            Undo.RegisterCreatedObjectUndo(button.gameObject, "Add Main Menu Button");

            so.FindProperty("mainMenuButton").objectReferenceValue = button;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Bouton Main menu ajouté au menu pause d'Advaita.");
        }

        if (!string.IsNullOrEmpty(previousScene) && previousScene != MainScenePath)
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    static GameObject BuildCanvas(SettingsMenu menu, TMP_FontAsset font)
    {
        // Canvas en pixels du jeu : 32 PPU de référence comme les sprites, une bordure découpée = un pixel du jeu
        RectTransform canvasRect = PlayerHudTool.NewRect(CanvasName, menu.transform);
        var canvas = canvasRect.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = PreviewScale;
        scaler.referencePixelsPerUnit = PixelsPerUnit;
        canvasRect.gameObject.AddComponent<GraphicRaycaster>();
        Undo.RegisterCreatedObjectUndo(canvasRect.gameObject, "Build Settings Menu");

        // Fond assombri plein écran, bloque les clics vers le jeu
        RectTransform backdrop = PlayerHudTool.NewRect("Backdrop", canvasRect);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
        backdrop.gameObject.AddComponent<Image>().color = BackdropColor;

        var so = new SerializedObject(menu);
        so.FindProperty("root").objectReferenceValue = canvasRect.gameObject;
        so.FindProperty("scaler").objectReferenceValue = scaler;
        BuildPauseWindow(canvasRect, font, so);
        BuildControlsWindow(canvasRect, font, menu, so);
        BuildSoundWindow(canvasRect, font, menu, so);
        // Après construction (TMP ne mesure pas le texte dans une hiérarchie inactive) ; aperçu : le menu pause
        ((Component)so.FindProperty("controlsWindow").objectReferenceValue).gameObject.SetActive(false);
        ((Component)so.FindProperty("soundWindow").objectReferenceValue).gameObject.SetActive(false);
        if (so.FindProperty("inputActions").objectReferenceValue == null)
            so.FindProperty("inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(menu);
        return canvasRect.gameObject;
    }

    // ---------- Pages

    // Menu pause : Resume, Controls, Sound, Main menu, Quit empilés
    static void BuildPauseWindow(RectTransform canvas, TMP_FontAsset font, SerializedObject so)
    {
        string[] buttons = { "Resume", "Controls", "Sound", MainMenuLabel, "Quit" };
        int width = 2 * Padding + MenuButtonWidth;
        int height = ContentTop + buttons.Length * ButtonHeight + (buttons.Length - 1) * MenuButtonGap + BottomPadding;
        RectTransform window = BuildWindow(canvas, font, "PauseWindow", "Paused", width, height);

        string[] properties = { "resumeButton", "controlsButton", "soundButton", "mainMenuButton", "quitButton" };
        for (int i = 0; i < buttons.Length; i++)
        {
            int y = ContentTop + i * (ButtonHeight + MenuButtonGap);
            Button button = BuildPlankButton(window, font, buttons[i], Padding, y, MenuButtonWidth);
            so.FindProperty(properties[i]).objectReferenceValue = button;
        }
        so.FindProperty("pauseWindow").objectReferenceValue = window;
    }

    // Touches : deux colonnes séparées par un montant du cadre, Reset et Back en bas
    static void BuildControlsWindow(RectTransform canvas, TMP_FontAsset font, SettingsMenu menu, SerializedObject so)
    {
        var entries = menu.Entries;
        int rowsPerColumn = (entries.Count + 1) / 2;
        int gridHeight = rowsPerColumn * RowHeight + (rowsPerColumn - 1) * RowGap;
        int width = 2 * Padding + 2 * ColumnWidth + 2 * DividerMargin + DividerWidth;
        int hintY = ContentTop + gridHeight + HintGap;
        int footerY = hintY + HintHeight + FooterGap;
        int height = footerY + ButtonHeight + BottomPadding;
        RectTransform window = BuildWindow(canvas, font, "ControlsWindow", "Controls", width, height);

        int dividerX = Padding + ColumnWidth + DividerMargin;
        RectTransform divider = BuildImage("Divider", window, BeamPath, Image.Type.Simple);
        PlaceTopLeft(divider, dividerX, ContentTop, DividerWidth, gridHeight);

        for (int i = 0; i < entries.Count; i++)
        {
            int column = i / rowsPerColumn;
            int x = column == 0 ? Padding : dividerX + DividerWidth + DividerMargin;
            int y = ContentTop + (i % rowsPerColumn) * (RowHeight + RowGap);
            // Références écrites via le SerializedObject : un ApplyModifiedProperties écraserait une écriture directe
            var (button, key) = BuildKeyRow(window, font, entries[i], x, y);
            SerializedProperty entry = so.FindProperty("entries").GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("button").objectReferenceValue = button;
            entry.FindPropertyRelative("key").objectReferenceValue = key;
        }

        RectTransform hintArea = BuildArea("Hint", window, 0, hintY, width, HintHeight);
        HudLabel hint = BuildCenteredLabel("Label", hintArea, font, 0, "Click a key to change it     Esc: back");

        int buttonsX = (width - 2 * ButtonWidth - ButtonSpacing) / 2;
        Button reset = BuildPlankButton(window, font, "Reset", buttonsX, footerY, ButtonWidth);
        Button back = BuildPlankButton(window, font, "Back", buttonsX + ButtonWidth + ButtonSpacing, footerY, ButtonWidth);

        so.FindProperty("controlsWindow").objectReferenceValue = window;
        so.FindProperty("hint").objectReferenceValue = hint;
        so.FindProperty("resetButton").objectReferenceValue = reset;
        so.FindProperty("controlsBackButton").objectReferenceValue = back;
    }

    // Volumes : une ligne par canal (nom, curseur, pourcentage), Back en bas
    static void BuildSoundWindow(RectTransform canvas, TMP_FontAsset font, SettingsMenu menu, SerializedObject so)
    {
        var volumes = menu.Volumes;
        int gridHeight = volumes.Count * RowHeight + (volumes.Count - 1) * RowGap;
        int width = 2 * Padding + VolumeRowWidth;
        int hintY = ContentTop + gridHeight + HintGap;
        int footerY = hintY + HintHeight + FooterGap;
        int height = footerY + ButtonHeight + BottomPadding;
        RectTransform window = BuildWindow(canvas, font, "SoundWindow", "Sound", width, height);

        for (int i = 0; i < volumes.Count; i++)
        {
            var (slider, value) = BuildVolumeRow(window, font, volumes[i], Padding, ContentTop + i * (RowHeight + RowGap));
            SerializedProperty entry = so.FindProperty("volumes").GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("slider").objectReferenceValue = slider;
            entry.FindPropertyRelative("value").objectReferenceValue = value;
        }

        RectTransform hintArea = BuildArea("Hint", window, 0, hintY, width, HintHeight);
        BuildCenteredLabel("Label", hintArea, font, 0, "Esc: back");

        Button back = BuildPlankButton(window, font, "Back", (width - ButtonWidth) / 2, footerY, ButtonWidth);

        so.FindProperty("soundWindow").objectReferenceValue = window;
        so.FindProperty("soundBackButton").objectReferenceValue = back;
    }

    // Fenêtre centrée : planche et planche du titre (aucune si titleText est null) ; cachée, SettingsMenu n'en affiche qu'une à la fois
    internal static RectTransform BuildWindow(RectTransform canvas, TMP_FontAsset font, string name, string titleText, int width, int height)
    {
        RectTransform window = PlayerHudTool.NewRect(name, canvas);
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
        window.anchoredPosition = Vector2.zero;
        window.sizeDelta = new Vector2(width, height);

        RectTransform board = BuildImage("Board", window, BoardPath, Image.Type.Tiled);
        board.anchorMin = Vector2.zero;
        board.anchorMax = Vector2.one;
        board.offsetMin = board.offsetMax = Vector2.zero;

        if (titleText == null) return window;   // fenêtre sans planche de titre (menu principal)

        RectTransform title = BuildImage("Title", window, PlankPath, Image.Type.Sliced);
        title.anchorMin = title.anchorMax = title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0, TitleOverhang);
        title.sizeDelta = new Vector2(TitleWidth, title.sizeDelta.y);
        BuildCenteredLabel("Label", title, font, PlankTextTop, titleText);
        return window;
    }

    // ---------- Lignes

    // Nom de l'action à gauche, case sombre cliquable avec la touche à droite (crochets au survol)
    static (Button, HudLabel) BuildKeyRow(RectTransform window, TMP_FontAsset font, SettingsMenu.RebindEntry entry, int x, int y)
    {
        RectTransform row = BuildArea(entry.label, window, x, y, ColumnWidth, RowHeight);
        PlayerHudTool.BuildLabel("Name", row, font, new Vector2(0, -RowTextTop), centered: false, entry.label);

        RectTransform key = BuildImage("Key", row, SlotPath, Image.Type.Sliced);
        PlaceTopLeft(key, LabelWidth + KeyGap, 0, KeyWidth, RowHeight);
        var frame = key.GetComponent<Image>();
        frame.raycastTarget = true;

        RectTransform highlightRect = BuildImage("Highlight", key, HoverPath, Image.Type.Sliced);
        highlightRect.anchorMin = Vector2.zero;
        highlightRect.anchorMax = Vector2.one;
        highlightRect.offsetMin = highlightRect.offsetMax = Vector2.zero;
        var highlight = highlightRect.GetComponent<Image>();
        highlight.enabled = false;

        var hover = key.gameObject.AddComponent<SlotHighlight>();
        var hoverSo = new SerializedObject(hover);
        hoverSo.FindProperty("highlight").objectReferenceValue = highlight;
        hoverSo.ApplyModifiedPropertiesWithoutUndo();

        var button = key.gameObject.AddComponent<Button>();
        button.targetGraphic = frame;
        button.transition = Selectable.Transition.None;   // le survol est géré par SlotHighlight
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        HudLabel label = BuildCenteredLabel("Label", key, font, RowTextTop, "-");
        label.GetComponentsInChildren<TextMeshProUGUI>()[1].color = KeyColor;

        return (button, label);
    }

    // Nom du canal, curseur en barre du HUD (clic ou glisser, flèches gauche/droite une fois cliqué), pourcentage
    static (Slider, HudLabel) BuildVolumeRow(RectTransform window, TMP_FontAsset font, SettingsMenu.VolumeEntry entry, int x, int y)
    {
        RectTransform row = BuildArea(entry.label, window, x, y, VolumeRowWidth, RowHeight);
        PlayerHudTool.BuildLabel("Name", row, font, new Vector2(0, -RowTextTop), centered: false, entry.label);

        RectTransform sliderRect = BuildImage("Slider", row, BarFramePath, Image.Type.Sliced);
        PlaceTopLeft(sliderRect, LabelWidth + KeyGap, (RowHeight - BarHeight) / 2, SliderWidth, BarHeight);
        var frame = sliderRect.GetComponent<Image>();
        frame.raycastTarget = true;

        RectTransform fillArea = PlayerHudTool.NewRect("Fill Area", sliderRect);
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        fillArea.offsetMin = new Vector2(FillInsetX, FillInsetY);
        fillArea.offsetMax = new Vector2(-FillInsetX, -(BarHeight - FillInsetY - FillHeight));

        RectTransform fill = BuildImage("Fill", fillArea, BarFillPath, Image.Type.Sliced);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = fill.offsetMax = Vector2.zero;

        var slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0;
        slider.maxValue = 100;
        slider.wholeNumbers = true;
        slider.value = 100;
        slider.targetGraphic = frame;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.colors = PlankColors(slider.colors);

        RectTransform valueArea = BuildArea("Value", row, LabelWidth + KeyGap + SliderWidth + KeyGap, 0, ValueWidth, RowHeight);
        HudLabel value = BuildCenteredLabel("Label", valueArea, font, RowTextTop, "100%");
        value.GetComponentsInChildren<TextMeshProUGUI>()[1].color = KeyColor;

        return (slider, value);
    }

    // Bouton planche (Resume, Reset, Back...) : légèrement assombri au repos, éclairci au survol
    internal static Button BuildPlankButton(RectTransform window, TMP_FontAsset font, string text, int x, int y, int width)
    {
        RectTransform rt = BuildImage(text + "Button", window, PlankPath, Image.Type.Sliced);
        PlaceTopLeft(rt, x, y, width, ButtonHeight);
        var image = rt.GetComponent<Image>();
        image.raycastTarget = true;

        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.colors = PlankColors(button.colors);

        BuildCenteredLabel("Label", rt, font, PlankTextTop, text);
        return button;
    }

    static ColorBlock PlankColors(ColorBlock colors)
    {
        colors.normalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = colors.normalColor;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0f;
        return colors;
    }

    // ---------- Construction

    internal static RectTransform BuildImage(string name, Transform parent, string spritePath, Image.Type type)
    {
        RectTransform rt = PlayerHudTool.NewRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.type = type;
        image.raycastTarget = false;
        image.pixelsPerUnitMultiplier = PixelsPerUnit / image.sprite.pixelsPerUnit;
        rt.sizeDelta = image.sprite.rect.size;
        return rt;
    }

    static RectTransform BuildArea(string name, Transform parent, int x, int y, int width, int height)
    {
        RectTransform rt = PlayerHudTool.NewRect(name, parent);
        PlaceTopLeft(rt, x, y, width, height);
        return rt;
    }

    internal static HudLabel BuildCenteredLabel(string name, RectTransform parent, TMP_FontAsset font, int top, string text)
    {
        HudLabel label = PlayerHudTool.BuildLabel(name, parent, font, new Vector2(0, -top), centered: true, text);
        PlayerHudTool.CenterLabel(label, parent, text);
        return label;
    }

    internal static void PlaceTopLeft(RectTransform rt, int x, int y, int width, int height)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(width, height);
    }
}
