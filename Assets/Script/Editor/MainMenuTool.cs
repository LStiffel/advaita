using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Outil éditeur : construit la scène du menu principal (Assets/Scenes/MainMenu.unity) et la place en tête des Build Settings.
// - Fond : les couches Plains du jeu qui défilent (MenuBackgroundScroll), même caméra Pixel Perfect qu'en partie.
// - Titre "Advaita" en Abaddon x3, fenêtre Start / Continue / Settings / Quit et fenêtre Settings habillées comme le menu pause.
// - Un SettingsMenu sans menu pause (Tools → Settings → Build Settings Menu) fournit les pages Controls et Sound.
// Relançable, mais la scène est entièrement reconstruite : les retouches faites à la main dans MainMenu.unity sont perdues.
public static class MainMenuTool
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string GameTitle = "Advaita";
    const string FirstScene = "Advaita";

    const int TitleScale = 3;        // police bitmap 16 px : multiple entier pour rester nette
    const int TitleTop = 56;         // pixels du jeu sous le haut de l'écran
    const int WindowOffsetY = -24;   // fenêtres un peu sous le centre, sous le titre
    const float PreviewScale = 2f;   // aperçu en mode édition ; MainMenu prend le relais en jeu

    // Vitesse de défilement de chaque couche = (1 - parallaxe du jeu) x ce facteur : les lointaines bougent peu
    const float ScrollFactor = 4f;
    const int FirstSortingOrder = -100;

    [MenuItem("Tools/Main Menu/Build Main Menu Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("Main Menu", $"{ScenePath} existe déjà et sera entièrement reconstruite.", "Reconstruire", "Annuler"))
            return;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(SettingsMenuTool.FontAssetPath);
        if (font == null)
        {
            Debug.LogError($"Police introuvable : {SettingsMenuTool.FontAssetPath}");
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildCamera();
        BuildBackground();
        var lightGo = new GameObject("Global Light 2D");
        lightGo.AddComponent<Light2D>().lightType = Light2D.LightType.Global;

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        // Pages Controls et Sound : le même menu que la pause, construit par son propre outil
        var settings = new GameObject("SettingsMenu").AddComponent<SettingsMenu>();
        SettingsMenuTool.Build();
        if (settings.transform.Find("SettingsCanvas") == null)
        {
            Debug.LogError("Menu des paramètres non construit (voir l'erreur ci-dessus) : scène du menu principal abandonnée.");
            return;
        }
        var settingsSo = new SerializedObject(settings);
        settingsSo.FindProperty("pauseMenuEnabled").boolValue = false;
        settingsSo.ApplyModifiedPropertiesWithoutUndo();

        BuildMenu(font, settings);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettings();
        Debug.Log($"Menu principal construit : {ScenePath} (première scène du build).");
    }

    // ---------- Monde

    static void BuildCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(0, 0, -10);

        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = PlainsBackgroundTool.SkyColor * PlainsBackgroundTool.Tint;

        // Mêmes réglages que la caméra du jeu
        var pixelPerfect = go.AddComponent<PixelPerfectCamera>();
        pixelPerfect.assetsPPU = SettingsMenuTool.PixelsPerUnit;
        pixelPerfect.refResolutionX = 640;
        pixelPerfect.refResolutionY = 384;
        pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
    }

    // Couches Plains en mode Tiled, trois largeurs de sprite pour l'aperçu en édition ; en jeu,
    // MenuBackgroundScroll élargit chaque couche selon la caméra pour couvrir l'écran pendant le défilement
    static void BuildBackground()
    {
        PlainsBackgroundTool.EnsureFullRectSprites();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(PlainsBackgroundTool.TexturePath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name);

        var root = new GameObject("MenuBackground");
        var layers = PlainsBackgroundTool.Layers;
        for (int i = 0; i < layers.Length; i++)
        {
            var (spriteName, px, _, offsetY) = layers[i];
            if (!sprites.TryGetValue(spriteName, out Sprite sprite))
            {
                Debug.LogError($"Sprite introuvable : {spriteName}");
                continue;
            }

            var layer = new GameObject(spriteName);
            layer.transform.SetParent(root.transform, false);
            layer.transform.position = new Vector3(0, offsetY, 0);

            var sr = layer.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(sprite.bounds.size.x * 3, sprite.bounds.size.y);
            sr.sortingOrder = FirstSortingOrder + i;
            sr.color = PlainsBackgroundTool.Tint;

            layer.AddComponent<MenuBackgroundScroll>().speed = (1f - px) * ScrollFactor;
        }
    }

    // ---------- Interface

    static void BuildMenu(TMP_FontAsset font, SettingsMenu settings)
    {
        var menu = new GameObject("MainMenu").AddComponent<MainMenu>();

        RectTransform canvasRect = PlayerHudTool.NewRect("MainMenuCanvas", menu.transform);
        var canvas = canvasRect.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = PreviewScale;
        scaler.referencePixelsPerUnit = SettingsMenuTool.PixelsPerUnit;
        canvasRect.gameObject.AddComponent<GraphicRaycaster>();

        BuildTitle(canvasRect, font);

        var so = new SerializedObject(menu);
        so.FindProperty("firstScene").stringValue = FirstScene;
        so.FindProperty("scaler").objectReferenceValue = scaler;
        so.FindProperty("settingsMenu").objectReferenceValue = settings;

        var (mainWindow, mainButtons) = BuildButtonWindow(canvasRect, font, "MainWindow", null,
            "Start", "Continue", "Settings", "Quit");
        so.FindProperty("mainWindow").objectReferenceValue = mainWindow;
        so.FindProperty("startButton").objectReferenceValue = mainButtons[0];
        so.FindProperty("continueButton").objectReferenceValue = mainButtons[1];
        so.FindProperty("settingsButton").objectReferenceValue = mainButtons[2];
        so.FindProperty("quitButton").objectReferenceValue = mainButtons[3];

        var (settingsWindow, settingsButtons) = BuildButtonWindow(canvasRect, font, "SettingsWindow", "Settings",
            "Controls", "Sound", "Back");
        so.FindProperty("settingsWindow").objectReferenceValue = settingsWindow;
        so.FindProperty("controlsButton").objectReferenceValue = settingsButtons[0];
        so.FindProperty("soundButton").objectReferenceValue = settingsButtons[1];
        so.FindProperty("backButton").objectReferenceValue = settingsButtons[2];
        settingsWindow.gameObject.SetActive(false);   // après construction : TMP ne mesure pas un texte inactif

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Nom du jeu en haut de l'écran : Abaddon agrandie d'un facteur entier, doré, ombre d'un pixel de police
    static void BuildTitle(RectTransform canvas, TMP_FontAsset font)
    {
        int fontSize = PlayerHudTool.FontPixelSize * TitleScale;

        RectTransform area = PlayerHudTool.NewRect("Title", canvas);
        area.anchorMin = area.anchorMax = area.pivot = new Vector2(0.5f, 1f);
        area.anchoredPosition = new Vector2(0, -TitleTop);
        area.sizeDelta = new Vector2(400, fontSize);

        HudLabel label = PlayerHudTool.BuildLabel("Label", area, font, Vector2.zero, centered: true, GameTitle);
        ((RectTransform)label.transform).sizeDelta = new Vector2(area.sizeDelta.x, fontSize);
        var texts = label.GetComponentsInChildren<TextMeshProUGUI>();   // [0] ombre, [1] texte
        foreach (var text in texts)
            text.fontSize = fontSize;
        texts[0].rectTransform.offsetMin = texts[0].rectTransform.offsetMax = new Vector2(TitleScale, -TitleScale);
        texts[1].color = SettingsMenuTool.KeyColor;
        PlayerHudTool.CenterLabel(label, area, GameTitle);
    }

    // Fenêtre de boutons planches empilés, centrée sous le titre ; title null = sans planche de titre
    static (RectTransform, Button[]) BuildButtonWindow(RectTransform canvas, TMP_FontAsset font, string name, string title, params string[] labels)
    {
        int top = title != null ? SettingsMenuTool.ContentTop : SettingsMenuTool.BottomPadding;
        int width = 2 * SettingsMenuTool.Padding + SettingsMenuTool.MenuButtonWidth;
        int height = top + labels.Length * SettingsMenuTool.ButtonHeight
                     + (labels.Length - 1) * SettingsMenuTool.MenuButtonGap + SettingsMenuTool.BottomPadding;

        RectTransform window = SettingsMenuTool.BuildWindow(canvas, font, name, title, width, height);
        window.anchoredPosition = new Vector2(0, WindowOffsetY);

        var buttons = new Button[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            int y = top + i * (SettingsMenuTool.ButtonHeight + SettingsMenuTool.MenuButtonGap);
            buttons[i] = SettingsMenuTool.BuildPlankButton(window, font, labels[i], SettingsMenuTool.Padding, y, SettingsMenuTool.MenuButtonWidth);
        }
        return (window, buttons);
    }

    // ---------- Build Settings

    // Le menu principal devient la scène 0 (lancée au démarrage du jeu), les autres gardent leur ordre
    static void AddToBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == ScenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
