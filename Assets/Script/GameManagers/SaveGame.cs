using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sauvegarde de la partie dans les PlayerPrefs : scène et position du dernier checkpoint, checkpoints allumés,
// et progression (GameProgress : inventaire, niveau, coffres ouverts...).
// Écrite à chaque activation d'un checkpoint ou repos (Checkpoint), à la mort, au retour au menu principal
// et à la fermeture du jeu ; relue par Continue du menu principal.
public static class SaveGame
{
    const string Prefix = "save.";
    const string SceneKey = Prefix + "scene";
    const string XKey = Prefix + "x";
    const string YKey = Prefix + "y";
    const string CheckpointsKey = Prefix + "checkpoints";
    const string ProgressKey = Prefix + "progress";
    const char Separator = '|';

    public static bool HasSave => !string.IsNullOrEmpty(PlayerPrefs.GetString(SceneKey, ""));

    public static string SceneName => PlayerPrefs.GetString(SceneKey, "");

    // Sans joueur dans la scène (menu principal) il n'y a rien à sauvegarder
    public static void Save()
    {
        if (!GameProgress.Capture()) return;

        PlayerPrefs.SetString(SceneKey, SceneManager.GetActiveScene().name);
        // Pas encore de checkpoint dans cette scène : Continue repart du début de la scène
        if (RespawnPoint.TryGet(out Vector3 position))
        {
            PlayerPrefs.SetFloat(XKey, position.x);
            PlayerPrefs.SetFloat(YKey, position.y);
        }
        else
        {
            PlayerPrefs.DeleteKey(XKey);
            PlayerPrefs.DeleteKey(YKey);
        }
        PlayerPrefs.SetString(CheckpointsKey, string.Join(Separator, RespawnPoint.ActivatedCheckpoints));
        PlayerPrefs.SetString(ProgressKey, GameProgress.ToJson());
        PlayerPrefs.Save();
    }

    // Remet le point de réapparition et la progression sauvegardés ; il reste à charger la scène (SceneName)
    public static bool Load()
    {
        if (!HasSave) return false;

        Vector3? position = null;
        if (PlayerPrefs.HasKey(XKey))
            position = new Vector3(PlayerPrefs.GetFloat(XKey), PlayerPrefs.GetFloat(YKey), 0f);
        string[] checkpoints = PlayerPrefs.GetString(CheckpointsKey, "")
            .Split(Separator, StringSplitOptions.RemoveEmptyEntries);
        RespawnPoint.Restore(SceneName, position, checkpoints);
        GameProgress.FromJson(PlayerPrefs.GetString(ProgressKey, ""));
        return true;
    }

    public static void Delete()
    {
        PlayerPrefs.DeleteKey(SceneKey);
        PlayerPrefs.DeleteKey(XKey);
        PlayerPrefs.DeleteKey(YKey);
        PlayerPrefs.DeleteKey(CheckpointsKey);
        PlayerPrefs.DeleteKey(ProgressKey);
        PlayerPrefs.Save();
    }
}
