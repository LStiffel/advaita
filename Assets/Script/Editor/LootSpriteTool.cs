using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Outil éditeur : remplace le visuel placeholder du loot par la flamme Fire_03_02 (itch.io).
// Réimporte la planche en pixel art (32 PPU, Point, 8 cases 32x32 pivot bas-centre),
// remplit Loot.anim avec les 8 frames, supprime l'état vide Loot2 et recale le prefab.
public static class LootSpriteTool
{
    const string SheetPath = "Assets/Art/Sprites/Loot/Fire_03_02.png";
    const string PrefabPath = "Assets/Prefab/Loot/LootPickup.prefab";
    const string ClipPath = "Assets/Prefab/Loot/Loot.anim";
    const string UnusedClipPath = "Assets/Prefab/Loot/Loot2.anim";
    const string ControllerPath = "Assets/Prefab/Loot/Loot_animator.controller";

    const int CellSize = 32;
    const int FrameCount = 8;
    const float FrameRate = 12f;

    [MenuItem("Tools/Loot/Apply Fire Loot Sprite")]
    public static void Apply()
    {
        if (!ReimportSheet()) return;

        Sprite[] frames = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
            .OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1)))
            .ToArray();
        if (frames.Length != FrameCount)
        {
            Debug.LogError($"{FrameCount} sprites attendus dans {SheetPath}, {frames.Length} trouvés.");
            return;
        }

        FillClip(frames);
        CleanController();
        UpdatePrefab(frames[0]);

        AssetDatabase.SaveAssets();
        Debug.Log("Loot : sprite Fire_03_02 appliqué (32 PPU, animation 8 frames à 12 fps).");
    }

    static bool ReimportSheet()
    {
        var importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"Planche introuvable : {SheetPath}");
            return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = CellSize;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        // Découpe en grille régulière : les rects "Automatic" rognés font trembler l'animation.
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();

        // On garde les SpriteRect existants (triés par nom) pour conserver leurs IDs,
        // et donc la référence du prefab vers Fire_03_02_0.
        SpriteRect[] rects = provider.GetSpriteRects()
            .OrderBy(r => int.Parse(r.name.Substring(r.name.LastIndexOf('_') + 1)))
            .ToArray();
        string baseName = System.IO.Path.GetFileNameWithoutExtension(SheetPath);
        var result = new SpriteRect[FrameCount];
        for (int i = 0; i < FrameCount; i++)
        {
            SpriteRect r = i < rects.Length ? rects[i] : new SpriteRect { spriteID = GUID.Generate() };
            r.name = $"{baseName}_{i}";
            r.rect = new Rect(i * CellSize, 0, CellSize, CellSize);
            r.alignment = SpriteAlignment.BottomCenter;
            r.pivot = new Vector2(0.5f, 0f);
            r.border = Vector4.zero;
            result[i] = r;
        }
        provider.SetSpriteRects(result);

        var nameIds = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameIds != null)
            nameIds.SetNameFileIdPairs(result.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));

        provider.Apply();
        importer.SaveAndReimport();
        return true;
    }

    static void FillClip(Sprite[] frames)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, ClipPath);
        }

        clip.ClearCurves();
        clip.frameRate = FrameRate;

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        // Une clé de plus sur la dernière frame pour qu'elle dure autant que les autres.
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / FrameRate, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / FrameRate, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        settings.stopTime = frames.Length / FrameRate;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        EditorUtility.SetDirty(clip);
    }

    static void CleanController()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Debug.LogError($"Controller introuvable : {ControllerPath}");
            return;
        }

        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
        var sm = controller.layers[0].stateMachine;

        AnimatorState lootState = null;
        foreach (var child in sm.states)
        {
            if (child.state.name == "Loot") lootState = child.state;
            else sm.RemoveState(child.state);
        }
        if (lootState == null) lootState = sm.AddState("Loot");

        lootState.motion = clip;
        sm.defaultState = lootState;
        EditorUtility.SetDirty(controller);

        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(UnusedClipPath) != null)
            AssetDatabase.DeleteAsset(UnusedClipPath);
    }

    static void UpdatePrefab(Sprite firstFrame)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Échelle 1 : sinon les pixels ne tombent plus sur la grille de la Pixel Perfect Camera.
            root.transform.localScale = Vector3.one;

            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = firstFrame;

            // Zone de ramassage : une case (1 unité), posée sur le pivot bas-centre.
            var box = root.GetComponent<BoxCollider2D>();
            if (box != null)
            {
                box.size = new Vector2(1f, 1f);
                box.offset = new Vector2(0f, 0.5f);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
