using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Outil éditeur : crée une RuleTile à partir du tileset sol Cainos
// et remplace toutes les tiles d'une Tilemap sélectionnée par cette RuleTile.
public static class CainosGroundTileTool
{
    const string TexturePath = "Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Tileset Ground.png";
    const string RuleTilePath = "Assets/Art/Tiles/CainosGroundRuleTile.asset";
    const string SpritePrefix = "TX Tileset Ground_";

    const int This = RuleTile.TilingRuleOutput.Neighbor.This;
    const int NotThis = RuleTile.TilingRuleOutput.Neighbor.NotThis;

    static readonly Vector3Int Up = new Vector3Int(0, 1, 0);
    static readonly Vector3Int Down = new Vector3Int(0, -1, 0);
    static readonly Vector3Int Left = new Vector3Int(-1, 0, 0);
    static readonly Vector3Int Right = new Vector3Int(1, 0, 0);
    static readonly Vector3Int UpLeft = new Vector3Int(-1, 1, 0);
    static readonly Vector3Int UpRight = new Vector3Int(1, 1, 0);
    static readonly Vector3Int DownLeft = new Vector3Int(-1, -1, 0);
    static readonly Vector3Int DownRight = new Vector3Int(1, -1, 0);

    [MenuItem("Tools/Tilemap/Create Cainos Ground Rule Tile")]
    public static RuleTile CreateRuleTile()
    {
        Dictionary<string, Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(TexturePath)
            .OfType<Sprite>()
            .ToDictionary(s => s.name);

        Sprite Get(int index)
        {
            if (!sprites.TryGetValue(SpritePrefix + index, out Sprite sprite))
                throw new System.Exception($"Sprite introuvable : {SpritePrefix}{index}");
            return sprite;
        }

        RuleTile ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(RuleTilePath);
        if (ruleTile == null)
        {
            ruleTile = ScriptableObject.CreateInstance<RuleTile>();
            AssetDatabase.CreateAsset(ruleTile, RuleTilePath);
        }

        ruleTile.m_DefaultSprite = Get(4); // remplissage intérieur
        // Collider en grille : on garde exactement les collisions actuelles du niveau
        ruleTile.m_DefaultColliderType = Tile.ColliderType.Grid;
        ruleTile.m_TilingRules = new List<RuleTile.TilingRule>();

        // L'ordre compte : la première règle qui correspond est utilisée
        // Bloc isolé
        AddRule(ruleTile, Get(67), (Up, NotThis), (Down, NotThis), (Left, NotThis), (Right, NotThis));
        // Plateforme d'une tile de haut
        AddRule(ruleTile, Get(108), (Up, NotThis), (Down, NotThis), (Left, NotThis));
        AddRule(ruleTile, Get(110), (Up, NotThis), (Down, NotThis), (Right, NotThis));
        AddRule(ruleTile, Get(109), (Up, NotThis), (Down, NotThis));
        // Colonne d'une tile de large
        AddRule(ruleTile, Get(66), (Left, NotThis), (Right, NotThis), (Up, NotThis));
        AddRule(ruleTile, Get(90), (Left, NotThis), (Right, NotThis), (Down, NotThis));
        AddRule(ruleTile, Get(77), (Left, NotThis), (Right, NotThis));
        // Bord supérieur (herbe)
        AddRule(ruleTile, Get(0), (Up, NotThis), (Left, NotThis));
        AddRule(ruleTile, Get(2), (Up, NotThis), (Right, NotThis));
        AddRule(ruleTile, Get(1), (Up, NotThis));
        // Bord inférieur
        AddRule(ruleTile, Get(6), (Down, NotThis), (Left, NotThis));
        AddRule(ruleTile, Get(8), (Down, NotThis), (Right, NotThis));
        AddRule(ruleTile, Get(7), (Down, NotThis));
        // Côtés
        AddRule(ruleTile, Get(3), (Left, NotThis));
        AddRule(ruleTile, Get(5), (Right, NotThis));
        // Coins intérieurs
        AddRule(ruleTile, Get(19), (Up, This), (Down, This), (Left, This), (Right, This), (DownRight, NotThis));
        AddRule(ruleTile, Get(21), (Up, This), (Down, This), (Left, This), (Right, This), (DownLeft, NotThis));
        AddRule(ruleTile, Get(41), (Up, This), (Down, This), (Left, This), (Right, This), (UpRight, NotThis));
        AddRule(ruleTile, Get(43), (Up, This), (Down, This), (Left, This), (Right, This), (UpLeft, NotThis));

        EditorUtility.SetDirty(ruleTile);
        AssetDatabase.SaveAssets();
        Debug.Log($"RuleTile créée : {RuleTilePath} ({ruleTile.m_TilingRules.Count} règles)");
        return ruleTile;
    }

    static void AddRule(RuleTile ruleTile, Sprite sprite, params (Vector3Int position, int neighbor)[] neighbors)
    {
        RuleTile.TilingRule rule = new RuleTile.TilingRule
        {
            m_Id = ruleTile.m_TilingRules.Count,
            m_Sprites = new[] { sprite },
            m_ColliderType = Tile.ColliderType.Grid,
            m_NeighborPositions = neighbors.Select(n => n.position).ToList(),
            m_Neighbors = neighbors.Select(n => n.neighbor).ToList()
        };
        ruleTile.m_TilingRules.Add(rule);
    }

    [MenuItem("Tools/Tilemap/Replace Selected Tilemap With Cainos Ground")]
    public static void ReplaceSelectedTilemap()
    {
        Tilemap tilemap = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<Tilemap>() : null;
        if (tilemap == null)
        {
            EditorUtility.DisplayDialog("Replace Tilemap", "Sélectionne un GameObject avec une Tilemap (ex : Grid/Ground).", "OK");
            return;
        }

        RuleTile ruleTile = AssetDatabase.LoadAssetAtPath<RuleTile>(RuleTilePath);
        if (ruleTile == null) ruleTile = CreateRuleTile();

        Undo.RegisterCompleteObjectUndo(tilemap, "Replace tiles with Cainos Ground");

        int count = 0;
        foreach (Vector3Int position in tilemap.cellBounds.allPositionsWithin)
        {
            if (tilemap.GetTile(position) == null) continue;
            tilemap.SetTile(position, ruleTile);
            count++;
        }
        tilemap.RefreshAllTiles();

        EditorUtility.SetDirty(tilemap);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(tilemap.gameObject.scene);
        Debug.Log($"{count} tiles remplacées sur {tilemap.name}");
    }
}
