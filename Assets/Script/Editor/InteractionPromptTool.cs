using TMPro;
using UnityEditor;
using UnityEngine;

// Outil éditeur : ajoute l'étiquette "E - verbe" (InteractionPrompt) aux prefabs interactifs.
// Même police et même cadre que les bulles des panneaux (Tools → Signs → Build Sign Bubble doit avoir été lancé).
public static class InteractionPromptTool
{
    const string FontAssetPath = "Assets/Art/Font/Abaddon Bold Pixel.asset";
    const string FramePath = "Assets/Art/UI/Complete_UI_Essential_Pack_Free/Complete_UI_Essential_Pack_Free/01_Flat_Theme/Sprites/UI_Flat_Frame01a.png";

    static readonly (string path, string verb)[] Targets =
    {
        ("Assets/Prefab/Chest/chest.prefab", "open"),
        ("Assets/Prefab/Characters/PNJs/Instructrice/Instructeur.prefab", "talk"),
    };

    [MenuItem("Tools/Interaction/Add Interaction Prompts")]
    public static void AddPrompts()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        var frame = AssetDatabase.LoadAssetAtPath<Sprite>(FramePath);
        if (font == null || frame == null)
        {
            Debug.LogError("Police ou cadre introuvable : lancer d'abord Tools → Signs → Build Sign Bubble.");
            return;
        }

        foreach (var (path, verb) in Targets)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var prompt = root.GetComponent<InteractionPrompt>();
                if (prompt == null)
                    prompt = root.AddComponent<InteractionPrompt>();

                var so = new SerializedObject(prompt);
                so.FindProperty("verb").stringValue = verb;
                so.FindProperty("font").objectReferenceValue = font;
                so.FindProperty("frame").objectReferenceValue = frame;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Debug.Log($"Étiquette \"E - {verb}\" ajoutée à {path}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
