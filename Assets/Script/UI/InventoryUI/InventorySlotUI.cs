using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
// Ce script est la classe qui correspond aux slots de l'inventaire
public class InventorySlotUI : MonoBehaviour, ISlotUI, IPointerClickHandler, IBeginDragHandler, IDragHandler
{
    public Image icon;
    private InventoryItem currentItem;

    public int slotIndex;

    void Update()
    {
        if (MouseIsOver() && ControlSettings.WasPressedThisFrame("Player/BasicAction"))
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            if (currentItem != null)
            {
                inventory.EquipItem(currentItem, slotIndex);
                ClearSlot();
            }
        }
    }

    private bool MouseIsOver()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        RectTransform rt = GetComponent<RectTransform>();
        return RectTransformUtility.RectangleContainsScreenPoint(rt, mousePos);
    }

    public InventoryItem GetItem()
    {
        return (currentItem);
    }

    public void SetItem(InventoryItem item)
    {
        currentItem = item;
        icon.sprite = item.itemData.icon;
    }

    public void ClearSlot()
    {
        currentItem = null;
        icon.sprite = null;
        icon.enabled = false;
    }

    public void SetIndex(int index)
    {
        slotIndex = index;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Le relâchement d'un glisser-déposer est géré par InventoryUIManager
        if (eventData.dragging) return;
        // Appelle la méthode dans InventoryUIManager en passant l’index
        FindFirstObjectByType<InventoryUIManager>().OnBackpackSlotClicked(slotIndex);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        var manager = FindFirstObjectByType<InventoryUIManager>();
        manager.OnSlotBeginDrag(() => manager.OnBackpackSlotClicked(slotIndex), currentItem != null);
    }

    // Requis pour que Unity envoie OnBeginDrag à ce slot
    public void OnDrag(PointerEventData eventData) { }
}
