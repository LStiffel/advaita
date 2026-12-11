using UnityEngine;
using System.Collections.Generic;

public class BoxInventory : MonoBehaviour

{
    public int boxSize = 300;
    public int stockedItems = 0;
    private InventoryItem[] boxContent;

    void Awake()
    {
        // Restore a pu passer avant si la box était inactive au chargement de la scène
        if (boxContent == null)
            boxContent = new InventoryItem[boxSize];
    }
    public void AddItem(InventoryItem item)
    {
        Debug.Log($"La box à stocké l'item {item.itemData.itemName}");
        if (item.itemData.IsStackable)
        {
            for (int i = 0; i < boxContent.Length; i++)
            {
                // Les cases vides sont null : on les saute
                if (boxContent[i] != null && boxContent[i].itemData == item.itemData)
                {
                    boxContent[i].quantity += item.quantity;
                    return;
                }
            }
        }
        if (stockedItems >= boxSize - 30)
        {
            boxSize += 60;
            InventoryItem[] tempTab = new InventoryItem[boxSize];
            for (int i = 0; i < boxContent.Length; i++)
            {
                tempTab[i] = boxContent[i];
            }
            boxContent = tempTab;
        }

        // Première case libre : le joueur a pu réorganiser la box, l'index stockedItems peut être occupé
        int slot = System.Array.IndexOf(boxContent, null);
        boxContent[slot] = item;
        stockedItems++;
    }

    public void RemoveItem(InventoryItem item, int slotIndex)
    {
        if (boxContent[slotIndex] != null)
        {
            boxContent[slotIndex].quantity -= item.quantity;
            if (boxContent[slotIndex].quantity <= 0)
            {
                boxContent[slotIndex] = null;
                stockedItems--;
            }
        }
    }

    // Contenu conservé à la mort ou repris d'une sauvegarde (GameProgress)
    public void Restore(InventoryItem[] savedContent)
    {
        boxSize = Mathf.Max(boxSize, savedContent.Length);
        boxContent = new InventoryItem[boxSize];
        stockedItems = 0;
        for (int i = 0; i < savedContent.Length; i++)
        {
            boxContent[i] = savedContent[i];
            if (savedContent[i] != null) stockedItems++;
        }
    }

    public InventoryItem[] GetContent()
    {
        return boxContent;
    }

    public InventoryItem GetItemAt(int index)
    {
        if (index >= 0 && index < boxContent.Length)
            return boxContent[index];
        return null;
    }

    public int GetBoxSize()
    {
        return boxContent.Length;
    }
}
