using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools → Signs → Use Key Tags in Signs (Advaita) : remplace les touches écrites en dur dans les panneaux
// ("numpad7: ...") par des balises {Action}, pour que les panneaux suivent les touches choisies par le joueur.
public static class SignKeyTagsTool
{
    const string MainScenePath = "Assets/Scenes/Advaita.unity";

    // Ordre important : les textes les plus précis d'abord (numpad6 = attaque légère sur un ancien panneau)
    static readonly (string from, string to)[] Replacements =
    {
        ("numpad6: light attack", "{SwordAttack}: light attack"),
        ("A: heavy attack", "{SlashAttack}: heavy attack"),
        ("numpad4", "{Block}"),
        ("numpad5", "{SwordAttack}"),
        ("numpad6", "{Parry}"),
        ("numpad7", "{UseHealthPotion}"),
        ("numpad8", "{SpearDash}"),
    };

    [MenuItem("Tools/Signs/Use Key Tags in Signs (Advaita)")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string previousScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);

        int changed = 0;
        foreach (var sign in Object.FindObjectsByType<SignPost>(FindObjectsInactive.Include))
        {
            string message = sign.message;
            foreach (var (from, to) in Replacements)
                message = message.Replace(from, to);
            if (message == sign.message) continue;

            Undo.RecordObject(sign, "Use Key Tags in Signs");
            sign.message = message;
            PrefabUtility.RecordPrefabInstancePropertyModifications(sign);
            changed++;
            Debug.Log($"Panneau {sign.name} : {message.Replace("\n", " / ")}", sign);
        }

        if (changed > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log($"Use Key Tags in Signs : {changed} panneau(x) mis à jour dans Advaita.");

        if (!string.IsNullOrEmpty(previousScene) && previousScene != MainScenePath)
            EditorSceneManager.OpenScene(previousScene, OpenSceneMode.Single);
    }
}
