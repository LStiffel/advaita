    using UnityEngine;

public class GameManager : MonoBehaviour
{
    private void Start()
    {
        PlayerInventory playerInventory = FindFirstObjectByType<PlayerInventory>();
        if (playerInventory != null)
        {
            playerInventory.Init();
            // Inventaire et niveau conservés après une mort ou repris par Continue
            GameProgress.ApplyTo(playerInventory);
        }
        else
        {
            Debug.LogError("PlayerInventory introuvable !");
        }
    }

    // Fermeture du jeu (ou bouton Quit du menu pause) : Continue reprendra avec l'inventaire actuel
    private void OnApplicationQuit()
    {
        SaveGame.Save();
    }
}
