using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CombinedSlotUI : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler
{
    public Image icon;
    private InventoryItem currentItem;
    private int index;
    private bool isPlayerInventory;
    private CombinedInventoryUI ui;

    public int Index => index;
    public bool IsPlayerInventory => isPlayerInventory;

    public void Init(int index, InventoryItem item, bool isPlayer, CombinedInventoryUI uiManager)
    {
        this.index = index;
        this.isPlayerInventory = isPlayer;
        this.ui = uiManager;
        currentItem = item;

        if (item != null)
        {
            icon.enabled = true;
            icon.sprite = item.itemData.icon;
        }
        else
        {
            icon.enabled = false;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Le relâchement d'un glisser-déposer est géré par CombinedInventoryUI
        if (eventData.dragging) return;
        ui.OnSlotClicked(index, isPlayerInventory);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        ui.OnSlotBeginDrag(index, isPlayerInventory, currentItem != null);
    }

    // Requis pour que Unity envoie OnBeginDrag à ce slot
    public void OnDrag(PointerEventData eventData) { }
}
