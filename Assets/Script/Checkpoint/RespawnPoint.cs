using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Point de réapparition du joueur. Statique pour survivre au rechargement de scène à la mort.
public static class RespawnPoint
{
    private static string sceneName;
    private static Vector3 position;
    private static bool hasPoint = false;

    // Checkpoints déjà activés, pour qu'ils restent allumés après le rechargement de scène
    private static readonly HashSet<string> activatedCheckpoints = new HashSet<string>();

    // Remise à zéro au lancement du Play Mode (utile si le Domain Reload est désactivé)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        hasPoint = false;
        activatedCheckpoints.Clear();
    }

    public static void Set(Vector3 newPosition)
    {
        sceneName = SceneManager.GetActiveScene().name;
        position = newPosition;
        hasPoint = true;
    }

    // Seulement si le point a été enregistré dans la scène actuelle
    public static bool TryGet(out Vector3 respawnPosition)
    {
        respawnPosition = position;
        return hasPoint && sceneName == SceneManager.GetActiveScene().name;
    }

    public static void MarkActivated(string checkpointId) => activatedCheckpoints.Add(checkpointId);

    public static bool IsActivated(string checkpointId) => activatedCheckpoints.Contains(checkpointId);

    // ---------- Sauvegarde (SaveGame) ----------

    public static bool HasPoint => hasPoint;
    public static string SceneName => sceneName;
    public static Vector3 Position => position;
    public static IEnumerable<string> ActivatedCheckpoints => activatedCheckpoints;

    // Reprise d'une partie sauvegardée : point d'une scène qui n'est pas encore chargée
    // (sans position si la partie a été sauvegardée avant le premier checkpoint de la scène)
    public static void Restore(string savedScene, Vector3? savedPosition, IEnumerable<string> checkpoints)
    {
        Clear();
        sceneName = savedScene;
        position = savedPosition ?? Vector3.zero;
        hasPoint = savedPosition.HasValue;
        activatedCheckpoints.UnionWith(checkpoints);
    }

    // Nouvelle partie
    public static void Clear() => ResetState();
}
