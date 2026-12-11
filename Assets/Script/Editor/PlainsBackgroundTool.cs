using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Outil éditeur : construit le fond en parallaxe à partir du pack "2D Pixel Art Platformer Biome - Plains"
// et désactive l'ancien fond Tilemap (Pixel Adventure).
public static class PlainsBackgroundTool
{
    internal const string TexturePath = "Assets/2D Pixel Art Platformer Biome - Plains/Sprites.png";
    const string RootName = "ParallaxBackground";
    const string OldBackgroundName = "Background";

    // Couleur du haut du ciel (Background5), utilisée au-dessus de la couche la plus haute
    internal static readonly Color SkyColor = new Color32(114, 161, 172, 255);

    // Assombrit tout le fond pour mieux faire ressortir le niveau
    internal static readonly Color Tint = new Color(0.8f, 0.8f, 0.8f, 1f);

    // Du plus lointain au plus proche : sprite, parallaxe X, parallaxe Y, décalage vertical
    internal static readonly (string sprite, float px, float py, float offsetY)[] Layers =
    {
        ("Background5", 0.9875f, 1.0000f, -1.0f), // ciel
        ("Background4", 0.9750f, 0.9925f, 1.0f),  // nuages
        ("Background3", 0.9500f, 0.9875f, 0.0f),  // montagnes lointaines
        ("Background2", 0.9125f, 0.9800f, -1.0f), // montagnes
        ("Background1", 0.6500f, 0.9750f, -2.5f), // forêt
    };

    const int FirstSortingOrder = -100;

    [MenuItem("Tools/Background/Build Plains Parallax Background")]
    public static void Build()
    {
        EnsureFullRectSprites();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(TexturePath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name);

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("Aucune Main Camera dans la scène.");
            return;
        }

        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
            Undo.DestroyObjectImmediate(existing);

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Build Plains Parallax Background");

        Vector3 camPos = cam.transform.position;
        for (int i = 0; i < Layers.Length; i++)
        {
            var (spriteName, px, py, offsetY) = Layers[i];
            if (!sprites.TryGetValue(spriteName, out Sprite sprite))
            {
                Debug.LogError($"Sprite introuvable : {spriteName}");
                continue;
            }

            var layer = new GameObject(spriteName);
            layer.transform.SetParent(root.transform, false);
            layer.transform.position = new Vector3(camPos.x, camPos.y + offsetY, 0f);

            var sr = layer.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(sprite.bounds.size.x * 4, sprite.bounds.size.y);
            sr.sortingOrder = FirstSortingOrder + i;
            sr.color = Tint;

            var parallax = layer.AddComponent<ParallaxLayer>();
            parallax.parallaxX = px;
            parallax.parallaxY = py;
            parallax.offsetY = offsetY;
        }

        Undo.RecordObject(cam, "Build Plains Parallax Background");
        cam.backgroundColor = SkyColor * Tint;

        // L'ancien fond sombre masquerait la parallaxe : on le désactive (réversible)
        var oldBackground = Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include)
            .FirstOrDefault(t => t.gameObject.name == OldBackgroundName);
        if (oldBackground != null)
        {
            Undo.RecordObject(oldBackground.gameObject, "Build Plains Parallax Background");
            oldBackground.gameObject.SetActive(false);
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Fond en parallaxe Plains créé" + (oldBackground != null ? ", ancien Background désactivé." : "."));
    }

    // Le mode Tiled du SpriteRenderer exige des sprites en maillage "Full Rect"
    internal static void EnsureFullRectSprites()
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(TexturePath);
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        if (settings.spriteMeshType == SpriteMeshType.FullRect)
            return;

        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
    }
}
