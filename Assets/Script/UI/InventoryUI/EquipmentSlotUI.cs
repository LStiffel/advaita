using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
// Ce script est la classe qui correspond aux slots des objets équippés dans l'inventaire
public class EquipmentSlotUI : MonoBehaviour, ISlotUI, IPointerClickHandler, IBeginDragHandler, IDragHandler
{
    public EquipmentSlot acceptedType;
    public Image icon;
    public Image placeholder; // silhouette grise du type d'objet attendu, visible quand le slot est vide
    private InventoryItem currentItem;

    void Update()
    {
        if (MouseIsOver() && ControlSettings.WasPressedThisFrame("Player/BasicAction"))
        {
            PlayerInventory inventory = FindFirstObjectByType<PlayerInventory>();
            if (currentItem != null)
            {
                inventory.UnequipItem(currentItem.itemData.validSlot);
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

        if (item.itemData.validSlot != acceptedType) return;
        icon.sprite = item.itemData.icon;
        icon.enabled = true;
        currentItem = item;
        if (placeholder != null) placeholder.enabled = false;
    }

    public void ClearSlot()
    {
        icon.enabled = false;
        icon.sprite = null;
        currentItem = null;
        if (placeholder != null) placeholder.enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // Le relâchement d'un glisser-déposer est géré par InventoryUIManager
        if (eventData.dragging) return;
        // Appelle la méthode dans InventoryUIManager en passant l’index
        FindFirstObjectByType<InventoryUIManager>().OnEquipmentSlotClicked(acceptedType);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        var manager = FindFirstObjectByType<InventoryUIManager>();
        manager.OnSlotBeginDrag(() => manager.OnEquipmentSlotClicked(acceptedType), currentItem != null);
    }

    // Requis pour que Unity envoie OnBeginDrag à ce slot
    public void OnDrag(PointerEventData eventData) { }
}
