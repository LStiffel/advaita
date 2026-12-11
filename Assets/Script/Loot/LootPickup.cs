using UnityEngine;
using System.Collections.Generic;

public class LootPickup : MonoBehaviour
{
    private List<InventoryItem> loot;
    private bool playerInRange = false;
    private PlayerInventory playerInventory;

    public void InitLoot(List<InventoryItem> items)
    {
        loot = items;
    }

    private void Update()
    {
        if (playerInRange && ControlSettings.WasPressedThisFrame("Player/BasicAction"))
        {
            if (playerInventory != null)
            {
                foreach (var item in loot)
                {
                    playerInventory.ReceiveItem(item.itemData, item.quantity);
                }
            }

            GameFeel.LootCollect(this, playerInventory != null ? playerInventory.gameObject : null);
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            playerInventory = collision.GetComponent<PlayerInventory>();
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            playerInventory = null;
        }
    }
}
