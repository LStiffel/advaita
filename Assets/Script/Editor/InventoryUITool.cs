using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Outil éditeur : habille l'inventaire du joueur (InventoryPanel) avec les sprites de Art/UI/Inventory
// (générés depuis MediavelFree.png / freeversion.png, silhouettes grises tirées des icônes RPG et de Cainos).
// Tout le contenu est rangé dans "Windows" (inventaire "Window" + stats "StatsWindow" à droite),
// en pixels du jeu (UIPixelScale), comme le HUD.
// Les objets existants (slots d'équipement, BackpackGrid, ItemOnCursorIcon) sont réutilisés, pas recréés :
// les références de InventoryUIManager / InventoryToggle restent valides. Relançable sans risque.
// La réserve des checkpoints (BoxInventoryPanel) a son propre menu : reconstruire l'une ne touche pas l'autre.
public static class InventoryUITool
{
    static readonly string[] ScenePaths = { "Assets/Scenes/Advaita.unity", "Assets/Scenes/Demo.unity" };

    const string Folder = "Assets/Art/UI/Inventory/";
    const string BoardPath = Folder + "INV_Board.png";
    const string PlankPath = Folder + "INV_TitlePlank.png";
    const string BeamPath = Folder + "INV_Beam.png";
    const string SlotPath = Folder + "INV_Slot.png";
    const string HoverPath = Folder + "INV_SlotHover.png";
    const string ScrollTrackPath = Folder + "INV_ScrollTrack.png";
    const string ScrollHandlePath = Folder + "INV_ScrollHandle.png";
    const string GhostPrefix = Folder + "INV_Ghost_";
    const string SlotPrefabPath = "Assets/Prefab/Inventory/SlotButton.prefab";
    const string BoxSlotPrefabPath = "Assets/Prefab/Inventory/CombinedSlotPrefab.prefab";
    const string ItemIconFolder = "Assets/InventoryAsset/Icons/";
    const string FontAssetPath = "Assets/Art/Font/Abaddon Bold Pixel.asset";

    const string WindowName = "Window";
    const string GroupName = "Windows";            // inventaire + stats, mis à l'échelle ensemble
    const string StatsWindowName = "StatsWindow";
    const string PlaceholderName = "Placeholder";
    const string HighlightName = "Highlight";
    const string TooltipName = "ItemTooltip";

    // Tout est en pixels du jeu (640x384)
    const int PixelsPerUnit = 32;
    const int SlotSize = 38;          // icône 34x34 + 2 px de cadre
    const int IconSize = 34;
    const int SlotGap = 2;
    const int EquipmentColumnGap = 4;
    const int BackpackColumns = 6;    // 6x6 (36 cases) : laisse la place au panneau des stats
    const int BackpackRows = 6;
    const int Padding = 19;           // bord du cadre (13) + 6
    const int ContentTop = 33;        // sous la poutre du haut et la planche du titre
    const int HeaderHeight = 14;
    const int DividerMargin = 8;
    const int DividerWidth = 8;
    const int TitleWidth = 110;
    const int TitleOverhang = 12;     // la planche du titre déborde au-dessus du cadre
    const int TextTop = 8;
    const int BoxColumns = 6;          // réserve : sac (36 cases) en 6x6 à gauche, réserve 6 colonnes à droite
    const int BoxVisibleRows = 6;
    const int ScrollbarGap = 4;
    const int ScrollbarWidth = 8;
    const int WindowGap = 4;          // entre la fenêtre de l'inventaire et celle des stats
    const int ScreenWidth = 640;
    const int StatNameValueGap = 8;   // espace minimum entre le nom d'une stat et sa valeur
    const string StatValueSample = "99 (+99)";   // valeur la plus large prévue, pour mesurer la colonne
    const string ResistanceValueSample = "99.9 (30%)";
    const int StatRowHeight = 18;
    const int StatGroupGap = 8;       // entre le niveau, les caractéristiques et les résistances
    const int TooltipPadding = 16;    // bord du cadre (13) + 3
    const int TooltipInset = 9;       // fond sombre sous le texte, en retrait du bord de la planche
    const float PreviewScale = 2f;    // aperçu en mode édition ; UIPixelScale prend le relais en jeu

    // Textes affichés (police Abaddon : ASCII uniquement, l'anglais n'a pas besoin du fallback m5x7)
    const string TitleInventory = "Inventory";
    const string HeaderEquipment = "Equipment";
    const string HeaderBag = "Backpack";
    const string HintInventory = "Click: pick up / drop     {BasicAction}: equip / unequip     I: close"; // {BasicAction} → touche du joueur (ControlSettings)
    const string TitleStats = "Stats";
    const string LabelLevel = "Level";
    const string TitleBox = "Storage";
    const string HeaderBox = "Stash";
    const string HintBox = "Click: pick up / drop     Wheel: scroll     {BasicAction}: close";

    // Anciens libellés français -> anglais, pour traduire les scènes sans reconstruire les fenêtres
    static readonly Dictionary<string, string> EnglishLabels = new Dictionary<string, string>
    {
        { "Inventaire", TitleInventory },
        { "Équipement", HeaderEquipment },
        { "Sac", HeaderBag },
        { "Clic : prendre / poser     E : équiper / retirer     I : fermer", HintInventory },
        { "Réserve", TitleBox },
        { "Stockage", HeaderBox },
        { "Clic : prendre / poser     Molette : défiler     E : fermer", HintBox },
    };

    static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.55f);
    static readonly Color GhostColor = new Color(1f, 1f, 1f, 0.35f);

    // Disposition « mannequin » : colonne centrale tête → pieds, armes à gauche, amulette et bouclier à droite
    static readonly Dictionary<EquipmentSlot, Vector2Int> EquipmentLayout = new Dictionary<EquipmentSlot, Vector2Int>
    {
        { EquipmentSlot.Head,            new Vector2Int(1, 0) },
        { EquipmentSlot.Amulet,          new Vector2Int(2, 0) },
        { EquipmentSlot.PrimaryWeapon,   new Vector2Int(0, 1) },
        { EquipmentSlot.Chest,           new Vector2Int(1, 1) },
        { EquipmentSlot.Shield,          new Vector2Int(2, 1) },
        { EquipmentSlot.SecondaryWeapon, new Vector2Int(0, 2) },
        { EquipmentSlot.Legs,            new Vector2Int(1, 2) },
        { EquipmentSlot.Boots,           new Vector2Int(1, 3) },
    };

    static int EquipmentWidth => 3 * SlotSize + 2 * EquipmentColumnGap;
    static int BackpackWidth => BackpackColumns * SlotSize + (BackpackColumns - 1) * SlotGap;
    static int GridHeight => BackpackRows * SlotSize + (BackpackRows - 1) * SlotGap;
    static int WindowWidth => 2 * Padding + EquipmentWidth + 2 * DividerMargin + DividerWidth + BackpackWidth;
    static int WindowHeight => ContentTop + HeaderHeight + GridHeight + 6 + 16 + 13;
    static int statsContentWidth;     // mesuré sur la police à chaque construction, cf. MeasureStatsContentWidth
    static int StatsWindowWidth => 2 * Padding + statsContentWidth;
    static int GroupWidth => WindowWidth + WindowGap + StatsWindowWidth;
    static int MaxStatsContentWidth => ScreenWidth - WindowWidth - WindowGap - 2 * Padding;

    static int BoxGridWidth => BoxColumns * SlotSize + (BoxColumns - 1) * SlotGap;
    static int BoxGridHeight => BoxVisibleRows * SlotSize + (BoxVisibleRows - 1) * SlotGap;
    static int BoxWindowWidth => 2 * Padding + 2 * BoxGridWidth + 2 * DividerMargin + DividerWidth + ScrollbarGap + ScrollbarWidth;
    static int BoxWindowHeight => ContentTop + HeaderHeight + BoxGridHeight + 6 + 16 + 13;

    static float canvasReferencePpu = 100f;

    [MenuItem("Tools/Inventory/Build Inventory UI (Advaita + Demo)")]
    public static void Build()
    {
        Run(SlotPrefabPath, prefab =>
        {
            var slot = prefab.GetComponent<InventorySlotUI>();
            return slot != null ? slot.icon : null;
        }, BuildInScene, "Interface d'inventaire");
    }

    // Réserve des checkpoints (CombinedInventoryUI) : sac du joueur + contenu de la BoxInventory
    [MenuItem("Tools/Inventory/Build Box Inventory UI (Advaita + Demo)")]
    public static void BuildBox()
    {
        Run(BoxSlotPrefabPath, prefab =>
        {
            var slot = prefab.GetComponent<CombinedSlotUI>();
            return slot != null ? slot.icon : null;
        }, BuildBoxInScene, "Interface de la réserve");
    }

    static void Run(string slotPrefabPath, System.Func<GameObject, Image> slotIcon,
                    System.Func<TMP_FontAsset, bool> buildInScene, string label)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.Refresh();
        if (!ImportSprites()) return;
        ImportItemIcons();

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            Debug.LogError("Police introuvable : lancer d'abord Tools → Signs → Build Sign Bubble.");
            return;
        }

        if (!StyleSlotPrefab(slotPrefabPath, slotIcon)) return;

        string previousScene = SceneManager.GetActiveScene().path;
        foreach (string path in ScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (buildInScene(font))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"{label} construite dans {path}");
            }
        }

        if (!string.IsNullOrEmpty(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    // Ne touche qu'au texte : positions et retouches manuelles des fenêtres sont conservées
    // (les libellés centrés se recentrent au premier affichage, cf. HudLabel)
    [MenuItem("Tools/Inventory/Translate Inventory Labels to English (Advaita + Demo)")]
    public static void TranslateLabels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string previousScene = SceneManager.GetActiveScene().path;
        foreach (string path in ScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            // InventoryCanvas : contient InventoryPanel et BoxInventoryPanel, pas le HUD
            var boxUI = Object.FindAnyObjectByType<CombinedInventoryUI>(FindObjectsInactive.Include);
            Transform inventoryCanvas = boxUI != null ? boxUI.transform.root : null;
            int count = 0;
            foreach (HudLabel label in Object.FindObjectsByType<HudLabel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (inventoryCanvas == null || !label.transform.IsChildOf(inventoryCanvas)) continue;

                bool changed = false;
                foreach (TextMeshProUGUI tmp in label.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    if (!EnglishLabels.TryGetValue(tmp.text, out string english)) continue;
                    tmp.text = english;
                    EditorUtility.SetDirty(tmp);
                    changed = true;
                }
                if (changed) count++;
            }

            if (count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"{count} libellé(s) d'inventaire traduit(s) dans {path}");
        }

        if (!string.IsNullOrEmpty(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    // Recale horizontalement les zones des libellés centrés sur leur section (en-têtes sur leur grille, rappel sur
    // toute la fenêtre) sans rien reconstruire. Sert à annuler les décalages faits à la main pour compenser
    // l'ancien centrage faux ; la hauteur choisie à la main est gardée (arrondie au pixel).
    [MenuItem("Tools/Inventory/Realign Inventory Labels (Advaita + Demo)")]
    public static void RealignLabels()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string previousScene = SceneManager.GetActiveScene().path;
        foreach (string path in ScenePaths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var manager = Object.FindAnyObjectByType<InventoryUIManager>(FindObjectsInactive.Include);
            var equipmentSlot = Object.FindAnyObjectByType<EquipmentSlotUI>(FindObjectsInactive.Include);
            if (manager == null || manager.backpackGrid == null || equipmentSlot == null) continue;

            var equipmentPanel = (RectTransform)equipmentSlot.transform.parent;
            var window = (RectTransform)equipmentPanel.parent;
            if (window.name != WindowName) continue;
            var backpack = (RectTransform)manager.backpackGrid;

            AlignSpan(window, window.Find("EquipmentHeader"), LeftInWindow(window, equipmentPanel), equipmentPanel.rect.width);
            AlignSpan(window, window.Find("BackpackHeader"), LeftInWindow(window, backpack), backpack.rect.width);
            AlignSpan(window, window.Find("Hint"), 0f, window.rect.width);

            // Libellés : hauteur arrondie au pixel, l'abscisse est recalculée au premier affichage (HudLabel)
            foreach (HudLabel label in window.GetComponentsInChildren<HudLabel>(true))
            {
                var rt = (RectTransform)label.transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, Mathf.Round(rt.anchoredPosition.y));
                EditorUtility.SetDirty(rt);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Libellés de l'inventaire recalés dans {path}");
        }

        if (!string.IsNullOrEmpty(previousScene))
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }

    // Bord gauche d'un enfant direct de la fenêtre, mesuré depuis le bord gauche de la fenêtre
    static float LeftInWindow(RectTransform window, RectTransform child)
    {
        return child.anchorMin.x * window.rect.width + child.anchoredPosition.x - child.pivot.x * child.rect.width;
    }

    static void AlignSpan(RectTransform window, Transform target, float left, float width)
    {
        if (target == null) return;
        var rt = (RectTransform)target;
        rt.anchorMax = new Vector2(rt.anchorMin.x, rt.anchorMax.y);   // largeur fixe, pas étirée
        rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
        float x = left - rt.anchorMin.x * window.rect.width + rt.pivot.x * width;
        rt.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(rt.anchoredPosition.y));
        EditorUtility.SetDirty(rt);
    }

    // ---------- Imports

    static bool ImportSprites()
    {
        bool ok = true;
        ok &= ConfigureSprite(BoardPath, new Vector4(13, 13, 13, 13));
        ok &= ConfigureSprite(PlankPath, new Vector4(13, 0, 13, 0));
        ok &= ConfigureSprite(BeamPath, Vector4.zero);
        ok &= ConfigureSprite(SlotPath, new Vector4(4, 4, 4, 4));
        ok &= ConfigureSprite(HoverPath, new Vector4(6, 6, 6, 6));
        ok &= ConfigureSprite(ScrollTrackPath, new Vector4(0, 2, 0, 2));
        ok &= ConfigureSprite(ScrollHandlePath, new Vector4(0, 3, 0, 3));
        foreach (EquipmentSlot slot in EquipmentLayout.Keys)
            ok &= ConfigureSprite(GhostPath(slot), Vector4.zero);
        return ok;
    }

    static string GhostPath(EquipmentSlot slot) => GhostPrefix + slot + ".png";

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

    // Les icônes RPG (34x34) sont affichées à 1:1 : filtrage Point et sans compression pour qu'elles restent nettes
    static void ImportItemIcons()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (item == null || item.icon == null) continue;

            string texturePath = AssetDatabase.GetAssetPath(item.icon.texture);
            if (!texturePath.StartsWith(ItemIconFolder)) continue;

            var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null) continue;
            if (importer.filterMode == FilterMode.Point
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && !importer.mipmapEnabled) continue;

            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }

    // ---------- Prefabs des cases (sac de l'inventaire ; sac + réserve du checkpoint)

    static bool StyleSlotPrefab(string prefabPath, System.Func<GameObject, Image> slotIcon)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            Image icon = slotIcon(root);
            if (icon == null)
            {
                Debug.LogError($"{prefabPath} : script de case ou son icône introuvable");
                return false;
            }

            // Le prefab est instancié dans InventoryCanvas (100 PPU de référence)
            canvasReferencePpu = 100f;
            StyleSlot((RectTransform)root.transform, icon);

            var button = root.GetComponent<Button>();
            if (button != null)
                button.transition = Selectable.Transition.None;   // le survol est géré par SlotHighlight

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            return true;
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---------- Scène

    static bool BuildInScene(TMP_FontAsset font)
    {
        var manager = Object.FindAnyObjectByType<InventoryUIManager>(FindObjectsInactive.Include);
        if (manager == null || manager.backpackGrid == null || manager.cursorIcon == null)
        {
            Debug.LogError($"InventoryUIManager (ou ses références) introuvable dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        var equipmentSlots = Object.FindObjectsByType<EquipmentSlotUI>(FindObjectsInactive.Include);
        if (equipmentSlots.Length == 0)
        {
            Debug.LogError($"Aucun EquipmentSlotUI dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        var backpack = (RectTransform)manager.backpackGrid;
        var cursor = manager.cursorIcon.rectTransform;
        var equipmentPanel = (RectTransform)equipmentSlots[0].transform.parent;

        // InventoryPanel = le panneau que InventoryToggle active ; on remonte depuis Window (et Windows) si l'outil a déjà tourné
        Transform panelTransform = equipmentPanel.parent;
        if (panelTransform.name == WindowName) panelTransform = panelTransform.parent;
        if (panelTransform.name == GroupName) panelTransform = panelTransform.parent;
        var panel = (RectTransform)panelTransform;

        var scaler = panel.GetComponentInParent<CanvasScaler>(true);
        canvasReferencePpu = scaler != null ? scaler.referencePixelsPerUnit : 100f;

        // TMP ne mesure pas le texte dans une hiérarchie inactive : libellés mal centrés dans l'aperçu
        bool wasActive = panel.gameObject.activeSelf;
        panel.gameObject.SetActive(true);

        // Reconstruction : on sort les objets réutilisés avant de détruire l'ancienne fenêtre
        // (Windows depuis l'ajout des stats, Window seule avant)
        Transform oldWindow = panel.Find(GroupName);
        if (oldWindow == null) oldWindow = panel.Find(WindowName);
        if (oldWindow != null)
        {
            equipmentPanel.SetParent(panel, false);
            backpack.SetParent(panel, false);
            cursor.SetParent(panel, false);
            Object.DestroyImmediate(oldWindow.gameObject);
        }

        // Fond assombri plein écran
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        var backdrop = panel.GetComponent<Image>();
        if (backdrop != null)
        {
            backdrop.sprite = null;
            backdrop.color = BackdropColor;
        }

        statsContentWidth = MeasureStatsContentWidth(panel, font);

        // Les deux fenêtres côte à côte, mises à l'échelle ensemble pour que l'écart reste en pixels du jeu
        RectTransform group = PlayerHudTool.NewRect(GroupName, panel);
        group.anchorMin = group.anchorMax = group.pivot = new Vector2(0.5f, 0.5f);
        group.anchoredPosition = Vector2.zero;   // centré pile : tailles paires, reste aligné sur les pixels
        group.sizeDelta = new Vector2(GroupWidth, WindowHeight);
        group.localScale = new Vector3(PreviewScale, PreviewScale, 1f);
        group.gameObject.AddComponent<UIPixelScale>();

        RectTransform window = BuildBoard(WindowName, group, WindowWidth, WindowHeight, font, TitleInventory);
        PlaceTopLeft(window, 0, 0, WindowWidth, WindowHeight);

        int equipmentX = Padding;
        int dividerX = equipmentX + EquipmentWidth + DividerMargin;
        int backpackX = dividerX + DividerWidth + DividerMargin;
        int gridY = ContentTop + HeaderHeight;

        // En-têtes des deux sections
        RectTransform equipmentHeader = BuildArea("EquipmentHeader", window, equipmentX, ContentTop - 1, EquipmentWidth, HeaderHeight);
        BuildCenteredLabel("Label", equipmentHeader, font, 0, HeaderEquipment);
        RectTransform backpackHeader = BuildArea("BackpackHeader", window, backpackX, ContentTop - 1, BackpackWidth, HeaderHeight);
        BuildCenteredLabel("Label", backpackHeader, font, 0, HeaderBag);

        // Séparateur : montant du cadre
        RectTransform divider = BuildImage("Divider", window, BeamPath, Image.Type.Simple);
        PlaceTopLeft(divider, dividerX, ContentTop, DividerWidth, HeaderHeight + GridHeight);

        // Équipement
        equipmentPanel.SetParent(window, false);
        RemoveLayout(equipmentPanel.gameObject);
        var equipmentBackground = equipmentPanel.GetComponent<Image>();
        if (equipmentBackground != null) equipmentBackground.enabled = false;
        PlaceTopLeft(equipmentPanel, equipmentX, gridY, EquipmentWidth, GridHeight);

        foreach (EquipmentSlotUI slotUI in equipmentSlots)
        {
            var slotRect = (RectTransform)slotUI.transform;
            if (!EquipmentLayout.TryGetValue(slotUI.acceptedType, out Vector2Int cell))
            {
                Debug.LogWarning($"{slotUI.name} : pas de place prévue pour {slotUI.acceptedType}");
                continue;
            }

            PlaceTopLeft(slotRect, cell.x * (SlotSize + EquipmentColumnGap), cell.y * (SlotSize + SlotGap), SlotSize, SlotSize);
            StyleSlot(slotRect, slotUI.icon);
            slotUI.placeholder = BuildPlaceholder(slotRect, slotUI.acceptedType);
            EditorUtility.SetDirty(slotUI);
        }

        // Sac
        backpack.SetParent(window, false);
        RemoveFitters(backpack.gameObject);
        PlaceTopLeft(backpack, backpackX, gridY, BackpackWidth, GridHeight);
        StyleGrid(backpack.GetComponent<GridLayoutGroup>(), BackpackColumns);

        // Rappel des commandes
        RectTransform hint = BuildArea("Hint", window, 0, gridY + GridHeight + 4, WindowWidth, 16);
        BuildCenteredLabel("Label", hint, font, 0, HintInventory);

        // Stats du joueur, à droite
        manager.statsPanel = BuildStatsWindow(group, font, WindowWidth + WindowGap, gridY,
                                              manager.playerInventory != null ? manager.playerInventory.GetComponent<PlayerStats>() : null);
        EditorUtility.SetDirty(manager);

        // Infobulle des objets survolés : au-dessus des deux fenêtres
        BuildTooltip(group, font, manager);

        // Icône de l'objet tenu : au-dessus de tout (stats comprises), ne bloque pas les clics
        cursor.SetParent(group, false);
        cursor.SetAsLastSibling();
        cursor.anchorMin = cursor.anchorMax = cursor.pivot = new Vector2(0.5f, 0.5f);
        cursor.sizeDelta = new Vector2(IconSize, IconSize);
        manager.cursorIcon.preserveAspect = true;
        manager.cursorIcon.raycastTarget = false;
        EditorUtility.SetDirty(manager.cursorIcon);
        panel.gameObject.SetActive(wasActive);
        return true;
    }

    // ---------- Scène : réserve du checkpoint (BoxInventoryPanel)

    static bool BuildBoxInScene(TMP_FontAsset font)
    {
        var ui = Object.FindAnyObjectByType<CombinedInventoryUI>(FindObjectsInactive.Include);
        if (ui == null || ui.playerGrid == null || ui.boxGrid == null || ui.cursorIcon == null)
        {
            Debug.LogError($"CombinedInventoryUI (ou ses références) introuvable dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        var scrollRect = ui.boxGrid.GetComponentInParent<ScrollRect>(true);
        if (scrollRect == null || scrollRect.viewport == null)
        {
            Debug.LogError($"ScrollRect de la réserve (ou son Viewport) introuvable dans {SceneManager.GetActiveScene().path}");
            return false;
        }

        var panel = (RectTransform)ui.transform;
        var playerGrid = (RectTransform)ui.playerGrid;
        var boxGrid = (RectTransform)ui.boxGrid;
        var scrollArea = (RectTransform)scrollRect.transform;
        var viewport = scrollRect.viewport;
        var cursor = ui.cursorIcon.rectTransform;

        var scaler = panel.GetComponentInParent<CanvasScaler>(true);
        canvasReferencePpu = scaler != null ? scaler.referencePixelsPerUnit : 100f;

        // TMP ne mesure pas le texte dans une hiérarchie inactive : libellés mal centrés dans l'aperçu
        bool wasActive = panel.gameObject.activeSelf;
        panel.gameObject.SetActive(true);

        // Reconstruction : on sort les objets réutilisés avant de détruire l'ancienne fenêtre (barre de défilement comprise)
        Transform oldWindow = panel.Find(WindowName);
        if (oldWindow != null)
        {
            playerGrid.SetParent(panel, false);
            scrollArea.SetParent(panel, false);
            cursor.SetParent(panel, false);
            Object.DestroyImmediate(oldWindow.gameObject);
        }

        // Fond assombri plein écran
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.offsetMin = panel.offsetMax = Vector2.zero;
        var backdrop = panel.GetComponent<Image>();
        if (backdrop != null)
        {
            backdrop.sprite = null;
            backdrop.type = Image.Type.Simple;
            backdrop.color = BackdropColor;
            EditorUtility.SetDirty(backdrop);
        }

        RectTransform window = BuildBoard(WindowName, panel, BoxWindowWidth, BoxWindowHeight, font, TitleBox);
        window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
        window.anchoredPosition = Vector2.zero;
        window.localScale = new Vector3(PreviewScale, PreviewScale, 1f);
        window.gameObject.AddComponent<UIPixelScale>();

        int bagX = Padding;
        int dividerX = bagX + BoxGridWidth + DividerMargin;
        int boxX = dividerX + DividerWidth + DividerMargin;
        int scrollbarX = boxX + BoxGridWidth + ScrollbarGap;
        int gridY = ContentTop + HeaderHeight;

        RectTransform bagHeader = BuildArea("BagHeader", window, bagX, ContentTop - 1, BoxGridWidth, HeaderHeight);
        BuildCenteredLabel("Label", bagHeader, font, 0, HeaderBag);
        RectTransform boxHeader = BuildArea("BoxHeader", window, boxX, ContentTop - 1, BoxGridWidth, HeaderHeight);
        BuildCenteredLabel("Label", boxHeader, font, 0, HeaderBox);

        RectTransform divider = BuildImage("Divider", window, BeamPath, Image.Type.Simple);
        PlaceTopLeft(divider, dividerX, ContentTop, DividerWidth, HeaderHeight + BoxGridHeight);

        // Sac du joueur : 6x6
        playerGrid.SetParent(window, false);
        RemoveFitters(playerGrid.gameObject);
        PlaceTopLeft(playerGrid, bagX, gridY, BoxGridWidth, BoxGridHeight);
        StyleGrid(playerGrid.GetComponent<GridLayoutGroup>(), BoxColumns);

        // Réserve : zone défilante, 6 rangées visibles
        scrollArea.SetParent(window, false);
        PlaceTopLeft(scrollArea, boxX, gridY, BoxGridWidth, BoxGridHeight);

        viewport.anchorMin = Vector2.zero;
        viewport.anchorMax = Vector2.one;
        viewport.pivot = new Vector2(0.5f, 0.5f);
        viewport.offsetMin = viewport.offsetMax = Vector2.zero;
        foreach (var mask in viewport.GetComponents<Mask>())
            Object.DestroyImmediate(mask);   // le Mask était désactivé : la réserve débordait de l'écran
        if (viewport.GetComponent<RectMask2D>() == null)
            viewport.gameObject.AddComponent<RectMask2D>();
        var viewportImage = viewport.GetComponent<Image>();
        if (viewportImage != null)
        {
            viewportImage.color = Color.clear;   // invisible, mais capte la molette entre les cases
            viewportImage.raycastTarget = true;
            EditorUtility.SetDirty(viewportImage);
        }

        boxGrid.anchorMin = new Vector2(0, 1);
        boxGrid.anchorMax = new Vector2(1, 1);
        boxGrid.pivot = new Vector2(0, 1);
        boxGrid.anchoredPosition = Vector2.zero;
        boxGrid.sizeDelta = new Vector2(0, BoxGridHeight);
        StyleGrid(boxGrid.GetComponent<GridLayoutGroup>(), BoxColumns);
        var fitter = boxGrid.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = boxGrid.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        EditorUtility.SetDirty(fitter);

        Scrollbar scrollbar = BuildScrollbar(window, scrollbarX, gridY, BoxGridHeight);
        scrollRect.content = boxGrid;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = false;
        scrollRect.horizontalScrollbar = null;
        scrollRect.verticalScrollbar = scrollbar;
        scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        EditorUtility.SetDirty(scrollRect);

        var rowStep = viewport.GetComponent<ScrollRowStep>();
        if (rowStep == null) rowStep = viewport.gameObject.AddComponent<ScrollRowStep>();
        var so = new SerializedObject(rowStep);
        so.FindProperty("scrollRect").objectReferenceValue = scrollRect;
        so.FindProperty("rowHeight").floatValue = SlotSize + SlotGap;
        so.ApplyModifiedPropertiesWithoutUndo();

        RectTransform hint = BuildArea("Hint", window, 0, gridY + BoxGridHeight + 4, BoxWindowWidth, 16);
        BuildCenteredLabel("Label", hint, font, 0, HintBox);

        // Icône de l'objet tenu : au-dessus de tout ; elle suit la souris, donc ne doit pas bloquer les clics
        cursor.SetParent(window, false);
        cursor.SetAsLastSibling();
        cursor.anchorMin = cursor.anchorMax = cursor.pivot = new Vector2(0.5f, 0.5f);
        cursor.sizeDelta = new Vector2(IconSize, IconSize);
        ui.cursorIcon.preserveAspect = true;
        ui.cursorIcon.raycastTarget = false;
        EditorUtility.SetDirty(ui.cursorIcon);
        panel.gameObject.SetActive(wasActive);
        return true;
    }

    // ---------- Panneau des stats

    static StatsPanelUI BuildStatsWindow(RectTransform group, TMP_FontAsset font, int x, int top, PlayerStats playerStats)
    {
        RectTransform window = BuildBoard(StatsWindowName, group, StatsWindowWidth, WindowHeight, font, TitleStats);
        PlaceTopLeft(window, x, 0, StatsWindowWidth, WindowHeight);

        // Lignes alignées sur le haut des grilles de l'inventaire : niveau, puis une ligne par StatType
        int y = top;
        HudLabel level = BuildStatRow(window, font, y, LabelLevel);
        y += StatRowHeight + StatGroupGap;

        var statTypes = (StatType[])System.Enum.GetValues(typeof(StatType));
        var values = new HudLabel[statTypes.Length];
        foreach (StatType stat in statTypes)
        {
            values[(int)stat] = BuildStatRow(window, font, y, stat.ToString());
            y += StatRowHeight;
        }
        y += StatGroupGap;

        // Résistances totales de l'équipement : une ligne par DamageType
        var damageTypes = (DamageType[])System.Enum.GetValues(typeof(DamageType));
        var resistances = new HudLabel[damageTypes.Length];
        foreach (DamageType type in damageTypes)
        {
            resistances[(int)type] = BuildStatRow(window, font, y, ResistanceLabel(type));
            y += StatRowHeight;
        }

        var statsPanel = window.gameObject.AddComponent<StatsPanelUI>();
        var so = new SerializedObject(statsPanel);
        so.FindProperty("playerStats").objectReferenceValue = playerStats;
        so.FindProperty("playerHealth").objectReferenceValue = playerStats != null ? playerStats.GetComponent<PlayerHealth>() : null;
        so.FindProperty("levelValue").objectReferenceValue = level;
        AssignLabels(so.FindProperty("statValues"), values);
        AssignLabels(so.FindProperty("resistanceValues"), resistances);
        so.ApplyModifiedPropertiesWithoutUndo();
        return statsPanel;
    }

    // ---------- Infobulle des objets

    // Planche redimensionnée par ItemTooltipUI selon le texte ; rien ne capte les clics
    static void BuildTooltip(RectTransform group, TMP_FontAsset font, InventoryUIManager manager)
    {
        RectTransform root = PlayerHudTool.NewRect(TooltipName, group);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = Vector2.zero;

        RectTransform panel = PlayerHudTool.NewRect("Panel", root);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0, 1);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(120, 80);

        RectTransform board = BuildImage("Board", panel, BoardPath, Image.Type.Tiled);
        board.anchorMin = Vector2.zero;
        board.anchorMax = Vector2.one;
        board.offsetMin = board.offsetMax = Vector2.zero;

        // Le bois clair veiné rend le texte difficile à lire : fond sombre des cases derrière le texte
        RectTransform inset = BuildImage("Inset", panel, SlotPath, Image.Type.Sliced);
        inset.anchorMin = Vector2.zero;
        inset.anchorMax = Vector2.one;
        inset.offsetMin = new Vector2(TooltipInset, TooltipInset);
        inset.offsetMax = new Vector2(-TooltipInset, -TooltipInset);

        HudLabel text = PlayerHudTool.BuildLabel("Text", panel, font, new Vector2(TooltipPadding, -TooltipPadding), centered: false, "");
        panel.gameObject.SetActive(false);

        var tooltip = root.gameObject.AddComponent<ItemTooltipUI>();
        var so = new SerializedObject(tooltip);
        so.FindProperty("manager").objectReferenceValue = manager;
        so.FindProperty("panel").objectReferenceValue = panel;
        so.FindProperty("text").objectReferenceValue = text;
        so.FindProperty("padding").intValue = TooltipPadding;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void AssignLabels(SerializedProperty array, HudLabel[] labels)
    {
        array.arraySize = labels.Length;
        for (int i = 0; i < labels.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = labels[i];
    }

    static string ResistanceLabel(DamageType type) => type == DamageType.Physical ? "Armor" : type + " Res.";

    // Largeur des lignes de stats : nom le plus long + espace + valeur la plus large, mesurés sur la vraie police
    // (le panneau doit être actif, TMP ne mesure pas dans une hiérarchie inactive). Arrondie au pair pour garder
    // le groupe centré sur les pixels, et limitée à ce qui tient à l'écran à côté de l'inventaire.
    static int MeasureStatsContentWidth(RectTransform parent, TMP_FontAsset font)
    {
        RectTransform rt = PlayerHudTool.NewRect("Measure", parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = PlayerHudTool.FontPixelSize;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        float nameWidth = tmp.GetPreferredValues(LabelLevel).x;
        foreach (StatType stat in System.Enum.GetValues(typeof(StatType)))
            nameWidth = Mathf.Max(nameWidth, tmp.GetPreferredValues(stat.ToString()).x);
        foreach (DamageType type in System.Enum.GetValues(typeof(DamageType)))
            nameWidth = Mathf.Max(nameWidth, tmp.GetPreferredValues(ResistanceLabel(type)).x);
        float valueWidth = Mathf.Max(tmp.GetPreferredValues(StatValueSample).x,
                                     tmp.GetPreferredValues(ResistanceValueSample).x);
        Object.DestroyImmediate(rt.gameObject);

        int width = Mathf.CeilToInt(nameWidth) + StatNameValueGap + Mathf.CeilToInt(valueWidth);
        width += width % 2;
        if (width > MaxStatsContentWidth)
        {
            Debug.LogWarning($"Panneau des stats : il faudrait {width} px, seulement {MaxStatsContentWidth} tiennent à l'écran. " +
                             "Les valeurs les plus larges risquent de chevaucher les noms.");
            width = MaxStatsContentWidth - MaxStatsContentWidth % 2;
        }
        Debug.Log($"Panneau des stats : {width} px de contenu (noms {nameWidth:0} px, valeurs {valueWidth:0} px)");
        return width;
    }

    // Nom à gauche, valeur alignée à droite ; renvoie la valeur, mise à jour par StatsPanelUI
    static HudLabel BuildStatRow(RectTransform window, TMP_FontAsset font, int y, string name)
    {
        RectTransform row = BuildArea(name + "Row", window, Padding, y, statsContentWidth, StatRowHeight);
        PlayerHudTool.BuildLabel("Name", row, font, Vector2.zero, centered: false, name);
        HudLabel value = PlayerHudTool.BuildLabel("Value", row, font, Vector2.zero, centered: false, "0");
        foreach (TextMeshProUGUI tmp in value.GetComponentsInChildren<TextMeshProUGUI>(true))
            tmp.alignment = TextAlignmentOptions.TopRight;
        return value;
    }

    static void StyleGrid(GridLayoutGroup grid, int columns)
    {
        grid.padding = new RectOffset(0, 0, 0, 0);
        grid.cellSize = new Vector2(SlotSize, SlotSize);
        grid.spacing = new Vector2(SlotGap, SlotGap);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.childAlignment = TextAnchor.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        EditorUtility.SetDirty(grid);
    }

    static Scrollbar BuildScrollbar(RectTransform window, int x, int y, int height)
    {
        RectTransform track = BuildImage("Scrollbar", window, ScrollTrackPath, Image.Type.Sliced);
        PlaceTopLeft(track, x, y, ScrollbarWidth, height);
        track.GetComponent<Image>().raycastTarget = true;   // clic sur le rail = saut

        RectTransform area = PlayerHudTool.NewRect("SlidingArea", track);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(1, 1);
        area.offsetMax = new Vector2(-1, -1);

        RectTransform handle = BuildImage("Handle", area, ScrollHandlePath, Image.Type.Sliced);
        handle.anchorMin = Vector2.zero;
        handle.anchorMax = Vector2.one;
        handle.offsetMin = handle.offsetMax = Vector2.zero;
        var handleImage = handle.GetComponent<Image>();
        handleImage.raycastTarget = true;

        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImage;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.transition = Selectable.Transition.None;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        return scrollbar;
    }

    // ---------- Construction

    // Fenêtre vide : planche (bords et bois répétés, pas étirés) et planche du titre ; à placer par l'appelant
    static RectTransform BuildBoard(string name, RectTransform parent, int width, int height, TMP_FontAsset font, string titleText)
    {
        RectTransform window = PlayerHudTool.NewRect(name, parent);
        window.sizeDelta = new Vector2(width, height);

        RectTransform board = BuildImage("Board", window, BoardPath, Image.Type.Tiled);
        board.anchorMin = Vector2.zero;
        board.anchorMax = Vector2.one;
        board.offsetMin = board.offsetMax = Vector2.zero;

        RectTransform title = BuildImage("Title", window, PlankPath, Image.Type.Sliced);
        title.anchorMin = title.anchorMax = title.pivot = new Vector2(0.5f, 1f);
        title.anchoredPosition = new Vector2(0, TitleOverhang);
        title.sizeDelta = new Vector2(TitleWidth, title.sizeDelta.y);
        BuildCenteredLabel("Label", title, font, TextTop, titleText);
        return window;
    }

    static void StyleSlot(RectTransform slot, Image icon)
    {
        var frame = slot.GetComponent<Image>();
        frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SlotPath);
        frame.type = Image.Type.Sliced;
        frame.color = Color.white;
        frame.raycastTarget = true;
        SetPixelScale(frame);
        slot.sizeDelta = new Vector2(SlotSize, SlotSize);

        var iconRect = icon.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(IconSize, IconSize);
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Transform old = slot.Find(HighlightName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        RectTransform highlightRect = BuildImage(HighlightName, slot, HoverPath, Image.Type.Sliced);
        highlightRect.anchorMin = Vector2.zero;
        highlightRect.anchorMax = Vector2.one;
        highlightRect.offsetMin = highlightRect.offsetMax = Vector2.zero;
        var highlight = highlightRect.GetComponent<Image>();
        highlight.enabled = false;

        var hover = slot.GetComponent<SlotHighlight>();
        if (hover == null) hover = slot.gameObject.AddComponent<SlotHighlight>();
        var so = new SerializedObject(hover);
        so.FindProperty("highlight").objectReferenceValue = highlight;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Image BuildPlaceholder(RectTransform slot, EquipmentSlot type)
    {
        Transform old = slot.Find(PlaceholderName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        RectTransform rt = BuildImage(PlaceholderName, slot, GhostPath(type), Image.Type.Simple);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.SetAsFirstSibling();   // sous l'icône de l'objet équipé

        var image = rt.GetComponent<Image>();
        image.color = GhostColor;
        image.preserveAspect = true;
        return image;
    }

    static RectTransform BuildImage(string name, Transform parent, string spritePath, Image.Type type)
    {
        RectTransform rt = PlayerHudTool.NewRect(name, parent);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        image.type = type;
        image.raycastTarget = false;
        SetPixelScale(image);
        rt.sizeDelta = image.sprite.rect.size;
        return rt;
    }

    // InventoryCanvas garde 100 PPU de référence (BoxInventoryPanel en dépend) : on compense sur chaque image
    // découpée pour qu'un pixel de bordure du sprite fasse un pixel du jeu
    static void SetPixelScale(Image image)
    {
        if (image.sprite == null) return;
        image.pixelsPerUnitMultiplier = canvasReferencePpu / image.sprite.pixelsPerUnit;
    }

    static RectTransform BuildArea(string name, Transform parent, int x, int y, int width, int height)
    {
        RectTransform rt = PlayerHudTool.NewRect(name, parent);
        PlaceTopLeft(rt, x, y, width, height);
        return rt;
    }

    static void BuildCenteredLabel(string name, RectTransform parent, TMP_FontAsset font, int top, string text)
    {
        HudLabel label = PlayerHudTool.BuildLabel(name, parent, font, new Vector2(0, -top), centered: true, text);
        PlayerHudTool.CenterLabel(label, parent, text);
    }

    static void PlaceTopLeft(RectTransform rt, int x, int y, int width, int height)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(width, height);
    }

    static void RemoveLayout(GameObject go)
    {
        foreach (var layout in go.GetComponents<LayoutGroup>())
            Object.DestroyImmediate(layout);
        RemoveFitters(go);
    }

    static void RemoveFitters(GameObject go)
    {
        foreach (var fitter in go.GetComponents<ContentSizeFitter>())
            Object.DestroyImmediate(fitter);
    }
}
