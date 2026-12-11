using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Outil éditeur : génère la scène de démo (Scenes/Demo.unity) à partir d'une copie d'Advaita.
// On garde les managers, l'UI, la caméra et le joueur déjà câblés, on redessine le sol
// et on déplace les objets existants (PNJ, coffres, pics, ennemis, portes) dans des "stations"
// qui présentent chaque fonctionnalité de gauche à droite.
public static class DemoSceneBuilder
{
    const string SourceScenePath = "Assets/Scenes/Advaita.unity";
    const string DemoScenePath = "Assets/Scenes/Demo.unity";
    const string RuleTilePath = "Assets/Art/Tiles/CainosGroundRuleTile.asset";
    const string CheckpointPrefabPath = "Assets/Prefab/Checkpoint/Checkpoint.prefab";
    const string CainosPrefabFolder = "Assets/Cainos/Pixel Art Platformer - Village Props/Prefab/";
    const string ItemsFolder = "Assets/Resources/Items/";

    // Origine du niveau : la colonne 0 commence en X0 et la surface de hauteur 0 est en Y0
    const int X0 = -1000;
    const int Y0 = -1000;
    const int BottomHeight = -8;
    const int GroundLayer = 3;

    // Profil du sol : (première colonne, dernière colonne, hauteur de la surface en tiles)
    static readonly (int from, int to, int height)[] GroundProfile =
    {
        (-4, -1, 14),   // mur de gauche
        (0, 9, 0),      // départ + instructrice
        (10, 12, 1),    // parcours : marches
        (13, 14, 2),
        (15, 17, 0),    // creux
        (18, 21, 2),
        (22, 25, 0),
        (26, 30, -2),   // fossé à franchir avec la ruée
        (31, 31, -1),   // marche pour ressortir du fossé
        (32, 37, 0),
        (38, 39, -1),   // fosse à pics
        (40, 104, 0),   // coffres, combat, arène, ascenseur
        (105, 114, 5),  // corniche accessible uniquement par l'ascenseur
        (115, 118, 14), // mur de droite
    };

    // Stations : position X (en colonnes), titre et texte du panneau
    static readonly (float x, string title, string body)[] Signs =
    {
        (3f, "Démo", "ZQSD : se déplacer · Espace : sauter\nE : parler à l'instructrice"),
        (22.5f, "Ruée", "Maj : ruée pour franchir le fossé"),
        (34f, "Piège", "Les pics infligent 30 dégâts\net vous renvoient en arrière"),
        (44f, "Coffres & inventaire", "E : ouvrir un coffre · I : inventaire\nÉquipez armes, armures et amulettes"),
        (58.5f, "Coffre de stockage", "E : échanger des objets\navec le coffre de stockage"),
        (63.5f, "Combat", "K : attaque rapide · A : attaque lourde\nLe mannequin laisse du butin (E pour ramasser)"),
        (71.5f, "Défense", "L : bloquer (coûte de l'endurance)\nM : parade · O : potion"),
        (74.5f, "Arène", "Parlez à l'instructrice pour ouvrir l'arène.\nVaincre l'ennemi ouvre la sortie."),
        (99f, "Ascenseur", "Montez sur la plateforme mobile"),
        (110f, "Fin de la démo", "Merci d'avoir joué !"),
    };

    [MenuItem("Tools/Demo/Build Demo Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoScenePath) != null &&
            !EditorUtility.DisplayDialog("Build Demo Scene",
                $"{DemoScenePath} existe déjà. La regénérer depuis {SourceScenePath} ?\n(Les modifications faites à la main dans Demo seront perdues.)",
                "Regénérer", "Annuler"))
            return;

        AssetDatabase.DeleteAsset(DemoScenePath);
        if (!AssetDatabase.CopyAsset(SourceScenePath, DemoScenePath))
        {
            Debug.LogError($"Impossible de copier {SourceScenePath} vers {DemoScenePath}");
            return;
        }

        Scene scene = EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);
        List<string> warnings = new List<string>();

        Tilemap ground = GameObject.Find("Grid/Ground")?.GetComponent<Tilemap>();
        if (ground == null)
        {
            Debug.LogError("Grid/Ground introuvable dans la scène copiée.");
            return;
        }

        // --- Récupération des objets existants (avant d'effacer le sol, pour mesurer leur hauteur au-dessus du sol)
        GameObject[] roots = scene.GetRootGameObjects();
        T[] FindAll<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

        GameObject player = FindAll<PlayerInventory>().FirstOrDefault()?.gameObject;
        DialogueTrigger[] npcs = FindAll<DialogueTrigger>();
        DialogueTrigger firstNpc = npcs.FirstOrDefault(n => n.dialogue != null && n.dialogue.name == "InstructriceFirstDialogue");
        DialogueTrigger secondNpc = npcs.FirstOrDefault(n => n.dialogue != null && n.dialogue.name == "InstructriceSecondDialogue");
        Chest[] chests = FindAll<Chest>().OrderBy(c => c.name).ToArray();
        // Le plus large en premier
        Spikes[] spikes = FindAll<Spikes>().OrderByDescending(SpriteWidth).ToArray();
        Door[] doors = FindAll<Door>().OrderBy(d => d.name).ToArray();
        TutorialEnemy[] tutorialEnemies = FindAll<TutorialEnemy>();
        TutorialEnemy dummy = tutorialEnemies.FirstOrDefault(e => !e.canAttack);
        // Soldat de parade, sinon l'ancien TestAttackEnemy tant qu'il n'a pas été remplacé dans la scène
        GameObject attacker = tutorialEnemies.FirstOrDefault(e => e.canAttack)?.gameObject
            ?? roots.FirstOrDefault(r => r.name == "TestAttackEnemy");
        TutorialManager tutorialManager = FindAll<TutorialManager>().FirstOrDefault();
        Dictionary<string, StartAnEventOnTrigger> prompts = FindAll<StartAnEventOnTrigger>()
            .GroupBy(p => p.eventName).ToDictionary(g => g.Key, g => g.First());

        Require(player, "Player", warnings);
        Require(firstNpc, "Instructeur (premier dialogue)", warnings);
        Require(secondNpc, "Instructeur (second dialogue)", warnings);
        Require(dummy, "TestEnemy", warnings);
        Require(attacker, "TestAttackEnemy", warnings);
        Require(tutorialManager, "TutorialManager", warnings);
        if (chests.Length < 3) warnings.Add($"3 coffres attendus, {chests.Length} trouvé(s)");
        if (spikes.Length < 2) warnings.Add($"2 pics attendus, {spikes.Length} trouvé(s)");
        if (doors.Length < 2) warnings.Add($"2 portes attendues, {doors.Length} trouvée(s)");

        Dictionary<Transform, float> offsets = new Dictionary<Transform, float>();
        void Measure(Component c) { if (c != null) offsets[c.transform] = SurfaceOffset(ground, c.transform.position); }
        Measure(player?.transform);
        Measure(firstNpc);
        Measure(secondNpc);
        Measure(dummy);
        Measure(attacker?.transform);
        foreach (Chest c in chests) Measure(c);
        foreach (Spikes s in spikes) Measure(s);
        foreach (Door d in doors) Measure(d);
        foreach (StartAnEventOnTrigger p in prompts.Values) Measure(p);

        void Place(Component c, float x)
        {
            if (c == null) return;
            float offset = offsets.TryGetValue(c.transform, out float o) ? o : 0.1f;
            c.transform.position = new Vector3(X0 + x, Y0 + HeightAt(x) + offset, c.transform.position.z);
        }

        // --- Sol
        PaintGround(ground);

        // --- Station 1 : départ et dialogue
        Place(player?.transform, 1.5f);
        Place(firstNpc, 7f);

        // --- Station 2 : ruée
        if (prompts.TryGetValue("showDashPrompt", out var dashPrompt)) Place(dashPrompt, 24f);

        // --- Station 3 : pics (la zone de réapparition est juste avant la fosse)
        if (spikes.Length > 0) Place(spikes[0], 38.6f);
        if (spikes.Length > 1) Place(spikes[1], 39.6f);
        foreach (Spikes s in spikes)
        {
            if (s.respawnPoint == null) { warnings.Add($"{s.name} n'a pas de RespawnPoint"); continue; }
            s.respawnPoint.position = new Vector3(X0 + 35.5f, Y0 + 0.1f, s.respawnPoint.position.z);
        }

        // --- Station 4 : coffres et inventaire
        if (prompts.TryGetValue("showInventoryPrompt", out var inventoryPrompt)) Place(inventoryPrompt, 46.5f);
        (float x, string[] items)[] chestContents =
        {
            (47f, new[] { "Weapons/BasicSword", "Weapons/BasicSpear", "Shields/BasicShield" }),
            (51f, new[] { "Helmets/BasicHelmet", "ChestArmors/BasicArmor", "Legs/BasicLeg", "Shoes/BasicBoots" }),
            (55f, new[] { "Weapons/BasicFireSword", "Helmets/RareHelmet", "ChestArmors/RareArmor", "Amulets/LuckAmulet", "Amulets/NoKnockbackAmulet" }),
        };
        for (int i = 0; i < chests.Length; i++)
        {
            if (i >= chestContents.Length)
            {
                chests[i].gameObject.SetActive(false);
                continue;
            }
            Place(chests[i], chestContents[i].x);
            SetChestContents(chests[i], chestContents[i].items, warnings);
        }

        // --- Station 5 : coffre de stockage (Checkpoint)
        PlaceCheckpoint(scene, roots, player, 61f, warnings);

        // --- Station 6 : combat et défense
        if (prompts.TryGetValue("showAttackPrompt", out var attackPrompt)) Place(attackPrompt, 64.5f);
        Place(dummy, 68f);
        if (prompts.TryGetValue("showShieldPrompt", out var shieldPrompt)) Place(shieldPrompt, 72f);
        // Choisir "Non" dans le premier dialogue téléporte ici avec l'équipement de base
        if (tutorialManager != null && tutorialManager.skipTutorialSpawnPoint != null)
            tutorialManager.skipTutorialSpawnPoint.position = new Vector3(X0 + 63f, Y0 + 0.1f, 0f);

        // --- Station 7 : arène. doors[1] s'ouvre via le second dialogue (openBossDoor),
        // doors[0] s'ouvre à la mort de TestAttackEnemy
        Place(secondNpc, 76.5f);
        Door arenaDoor = doors.Length > 0 ? doors[0] : null;
        Door exitDoor = doors.Length > 1 ? doors[1] : null;
        Place(arenaDoor, 79f);
        Place(attacker?.transform, 88f);
        Place(exitDoor, 95.5f);
        DoorManager doorManager = FindAll<DoorManager>().FirstOrDefault();
        if (doorManager != null && arenaDoor != null && exitDoor != null)
        {
            SerializedObject so = new SerializedObject(doorManager);
            SerializedProperty array = so.FindProperty("doors");
            array.arraySize = 2;
            array.GetArrayElementAtIndex(0).objectReferenceValue = exitDoor;
            array.GetArrayElementAtIndex(1).objectReferenceValue = arenaDoor;
            so.ApplyModifiedProperties();
        }
        else warnings.Add("DoorManager ou portes introuvables : l'arène ne pourra pas s'ouvrir");

        // Le prompt d'interaction s'affiche en arrivant près de l'instructrice
        if (prompts.TryGetValue("showInteractPrompt", out var interactPrompt)) Place(interactPrompt, 5f);

        // --- Station 8 : ascenseur vers la corniche finale
        PlaceElevator(scene, 103.5f, warnings);

        // --- Décor et panneaux
        GameObject signsRoot = new GameObject("DemoSigns");
        SceneManager.MoveGameObjectToScene(signsRoot, scene);
        foreach (var sign in Signs) CreateSign(signsRoot.transform, sign.x, sign.title, sign.body, warnings);
        PlaceProp(signsRoot.transform, "Statue", 112f, warnings);
        PlaceProp(signsRoot.transform, "Road Lamp", 80.5f, warnings);
        PlaceProp(signsRoot.transform, "Road Lamp", 93.5f, warnings);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AddToBuildSettings(DemoScenePath);

        foreach (string w in warnings) Debug.LogWarning($"[Demo] {w}");
        Debug.Log($"[Demo] Scène générée : {DemoScenePath} ({warnings.Count} avertissement(s))");
    }

    static void Require(Object o, string label, List<string> warnings)
    {
        if (o == null) warnings.Add($"{label} introuvable dans {SourceScenePath}");
    }

    static float SpriteWidth(Component c)
    {
        SpriteRenderer sr = c.GetComponentInChildren<SpriteRenderer>();
        return sr != null ? sr.bounds.size.x : 0f;
    }

    static int HeightAt(float x)
    {
        int column = Mathf.FloorToInt(x);
        foreach (var segment in GroundProfile)
            if (column >= segment.from && column <= segment.to) return segment.height;
        return 0;
    }

    // Distance verticale entre un objet et la surface du sol juste en dessous (dans la scène d'origine)
    static float SurfaceOffset(Tilemap tilemap, Vector3 position)
    {
        Vector3Int cell = tilemap.WorldToCell(position + Vector3.up * 0.5f);
        for (int i = 0; i < 40; i++)
        {
            Vector3Int below = cell + Vector3Int.down * i;
            if (!tilemap.HasTile(below)) continue;
            float offset = position.y - (tilemap.CellToWorld(below).y + tilemap.layoutGrid.cellSize.y);
            return Mathf.Clamp(offset, -2f, 5f);
        }
        return 0.1f;
    }

    static void PaintGround(Tilemap ground)
    {
        RuleTile ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(RuleTilePath);
        if (ruleTile == null) ruleTile = CainosGroundTileTool.CreateRuleTile();

        ground.ClearAllTiles();
        List<Vector3Int> positions = new List<Vector3Int>();
        foreach (var segment in GroundProfile)
            for (int column = segment.from; column <= segment.to; column++)
                for (int h = BottomHeight; h < segment.height; h++)
                    positions.Add(new Vector3Int(X0 + column, Y0 + h, 0));

        ground.SetTiles(positions.ToArray(), Enumerable.Repeat<TileBase>(ruleTile, positions.Count).ToArray());
        ground.RefreshAllTiles();
        ground.CompressBounds();

        TilemapCollider2D tilemapCollider = ground.GetComponent<TilemapCollider2D>();
        if (tilemapCollider != null) tilemapCollider.ProcessTilemapChanges();
        CompositeCollider2D composite = ground.GetComponent<CompositeCollider2D>();
        if (composite != null) composite.GenerateGeometry();
        EditorUtility.SetDirty(ground);
    }

    static void SetChestContents(Chest chest, string[] itemPaths, List<string> warnings)
    {
        List<ItemData> items = new List<ItemData>();
        foreach (string path in itemPaths)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsFolder}{path}.asset");
            if (item == null) warnings.Add($"Objet introuvable : {path}");
            else items.Add(item);
        }

        SerializedObject so = new SerializedObject(chest);
        so.FindProperty("isOpened").boolValue = false;
        SerializedProperty contents = so.FindProperty("contents");
        contents.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++)
        {
            SerializedProperty element = contents.GetArrayElementAtIndex(i);
            element.FindPropertyRelative("itemData").objectReferenceValue = items[i];
            element.FindPropertyRelative("quantity").intValue = 1;
        }
        so.ApplyModifiedProperties();
    }

    static void PlaceCheckpoint(Scene scene, GameObject[] roots, GameObject player, float x, List<string> warnings)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CheckpointPrefabPath);
        if (prefab == null) { warnings.Add($"Prefab introuvable : {CheckpointPrefabPath}"); return; }

        GameObject checkpointGO = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        checkpointGO.name = "Checkpoint (Demo)";
        SnapToGround(checkpointGO, x);

        T Find<T>() where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true)).FirstOrDefault();
        CombinedInventoryUI combinedUI = Find<CombinedInventoryUI>();
        InventoryToggle inventoryToggle = Find<InventoryToggle>();
        BoxInventory boxInventory = Find<BoxInventory>();

        SerializedObject so = new SerializedObject(checkpointGO.GetComponent<Checkpoint>());
        so.FindProperty("combinedInventoryUI").objectReferenceValue = combinedUI != null ? combinedUI.gameObject : null;
        so.FindProperty("inventoryManager").objectReferenceValue = inventoryToggle != null ? inventoryToggle.gameObject : null;
        so.FindProperty("boxInventory").objectReferenceValue = boxInventory;
        so.FindProperty("playerInventory").objectReferenceValue = player != null ? player.GetComponent<PlayerInventory>() : null;
        so.FindProperty("playerInput").objectReferenceValue = player != null ? player.GetComponent<UnityEngine.InputSystem.PlayerInput>() : null;
        so.ApplyModifiedProperties();

        if (combinedUI == null || inventoryToggle == null || boxInventory == null)
            warnings.Add("Checkpoint : une référence (CombinedInventoryUI, InventoryManager ou BoxInventory) est introuvable");
    }

    static void PlaceElevator(Scene scene, float x, List<string> warnings)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CainosPrefabFolder + "PF Village Props - Elevator.prefab");
        if (prefab == null) { warnings.Add("Prefab Elevator introuvable"); return; }

        // Le sommet de l'ascenseur est 7 tiles au-dessus du sol : la plateforme va du sol (longueur 7)
        // jusqu'un peu au-dessus de la corniche de hauteur 5 (longueur 1.8)
        const float top = 7f;
        GameObject elevator = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        elevator.name = "Elevator (Demo)";
        elevator.transform.position = new Vector3(X0 + x, Y0 + HeightAt(x) + top, 0f);
        SetLayerRecursively(elevator, GroundLayer);

        Component script = elevator.GetComponentInChildren(System.Type.GetType("Cainos.PixelArtPlatformer_VillageProps.Elevator, Assembly-CSharp"));
        if (script == null) { warnings.Add("Script Elevator introuvable sur le prefab"); return; }
        SerializedObject so = new SerializedObject(script);
        so.FindProperty("lengthRange").vector2Value = new Vector2(top - 5.2f, top);
        so.FindProperty("waitTime").floatValue = 1.5f;
        so.FindProperty("moveSpeed").floatValue = 2f;
        so.ApplyModifiedProperties();
    }

    static GameObject PlaceProp(Transform parent, string propName, float x, List<string> warnings)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CainosPrefabFolder}PF Village Props - {propName}.prefab");
        if (prefab == null) { warnings.Add($"Prefab Cainos introuvable : {propName}"); return null; }

        GameObject prop = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        SnapToGround(prop, x);
        // Décor uniquement : on retire les collisions pour ne pas gêner le joueur
        foreach (Collider2D col in prop.GetComponentsInChildren<Collider2D>(true)) col.enabled = false;
        foreach (Rigidbody2D rb in prop.GetComponentsInChildren<Rigidbody2D>(true)) rb.simulated = false;
        return prop;
    }

    static void CreateSign(Transform parent, float x, string title, string body, List<string> warnings)
    {
        GameObject post = PlaceProp(parent, "Sign 01", x, warnings);
        if (post != null) post.name = $"Sign - {title}";

        GameObject label = new GameObject($"Label - {title}");
        label.transform.SetParent(post != null ? post.transform : parent, false);
        label.transform.position = new Vector3(X0 + x, Y0 + HeightAt(x) + 2.8f, 0f);

        TextMeshPro text = label.AddComponent<TextMeshPro>();
        text.text = $"<b>{title}</b>\n<size=65%>{body}</size>";
        text.fontSize = 4f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = Color.white;
        text.rectTransform.sizeDelta = new Vector2(10f, 3f);
        text.GetComponent<MeshRenderer>().sortingOrder = 100;
    }

    // Pose l'objet pour que le bas de ses sprites touche la surface du sol à la colonne x
    static void SnapToGround(GameObject go, float x)
    {
        go.transform.position = new Vector3(X0 + x, Y0 + HeightAt(x), go.transform.position.z);
        Renderer[] renderers = go.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers.Length == 0) return;
        float bottom = renderers.Min(r => r.bounds.min.y);
        go.transform.position += Vector3.up * (Y0 + HeightAt(x) - bottom);
    }

    static void SetLayerRecursively(GameObject go, int layer)
    {
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static void AddToBuildSettings(string path)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(s => s.path == path)) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
