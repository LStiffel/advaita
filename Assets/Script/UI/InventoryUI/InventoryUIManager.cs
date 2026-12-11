using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
// Ce script gère la liaison entre l'inventaire du joueur et l'UI
public class InventoryUIManager : MonoBehaviour
{
    public PlayerInventory playerInventory; // référence au script PlayerInventory
    public GameObject slotPrefab;           // Le prefab de slot
    public Transform backpackGrid;          // parent GridLayoutGroup
    private List<InventorySlotUI> slotUIs = new List<InventorySlotUI>();

    private InventoryItem itemOnCursor = null;
    public bool IsHoldingItem => itemOnCursor != null;
    public Image cursorIcon; // Une UI Image pour suivre la souris avec l’icône de l’item en main
    public StatsPanelUI statsPanel; // Panneau des stats du joueur, à droite de l'inventaire

    // Glisser-déposer : les slots sont recréés à chaque RefreshInventory, donc le relâchement
    // de la souris est détecté ici plutôt que par OnEndDrag / OnDrop sur les slots
    private bool isDragging = false;
    private System.Action dragOrigin = null; // clic sur la case d'où l'item a été ramassé en début de glisser


    void Start()
    {
    }

    void Update()
    {
        if (cursorIcon.enabled)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            cursorIcon.transform.position = mousePos;
        }

        if (isDragging && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            EndDrag();
        }
    }

    void OnDisable()
    {
        // Inventaire fermé en plein glisser : l'item retourne dans sa case
        if (isDragging)
        {
            isDragging = false;
            dragOrigin?.Invoke();
            dragOrigin = null;
        }
    }

    // Appelé par un slot quand le joueur commence à glisser dessus
    public void OnSlotBeginDrag(System.Action clickSlot, bool slotHasItem)
    {
        if (itemOnCursor == null && !slotHasItem) return;
        isDragging = true;
        dragOrigin = null;
        if (itemOnCursor == null)
        {
            // Ramasser l'item dans le slot
            clickSlot();
            dragOrigin = clickSlot;
        }
    }

    private void EndDrag()
    {
        isDragging = false;
        System.Action target = FindSlotUnderMouse();
        if (target != null)
        {
            target();
        }
        // Lâché hors d'une case ou sur une case incompatible : l'item retourne dans sa case.
        // Échange : l'item de la case d'arrivée va dans la case de départ
        if (itemOnCursor != null && dragOrigin != null)
        {
            dragOrigin();
        }
        dragOrigin = null;
    }

    private System.Action FindSlotUnderMouse()
    {
        var pointer = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            var backpackSlot = hit.gameObject.GetComponentInParent<InventorySlotUI>();
            if (backpackSlot != null)
            {
                int index = backpackSlot.slotIndex;
                return () => OnBackpackSlotClicked(index);
            }
            var equipmentSlot = hit.gameObject.GetComponentInParent<EquipmentSlotUI>();
            if (equipmentSlot != null)
            {
                EquipmentSlot slotType = equipmentSlot.acceptedType;
                return () => OnEquipmentSlotClicked(slotType);
            }
        }
        return null;
    }

    public void RefreshInventory()
    {
        // ------Partie backpack
        // Nettoyer les anciens slots
        foreach (Transform child in backpackGrid)
        {
            Destroy(child.gameObject);
        }
        slotUIs.Clear();

        // Créer les nouveaux slots
        for (int i = 0; i < playerInventory.inventorySize; i++)
        {
            GameObject slotGO = Instantiate(slotPrefab, backpackGrid);
            InventorySlotUI slotUI = slotGO.GetComponent<InventorySlotUI>();
            slotUI.SetIndex(i);
            if (playerInventory.GetBackpack()[i] != null)
            {
                //Debug.Log("ça fonctionne");
                slotUI.SetItem(playerInventory.GetBackpack()[i]);
                slotUI.icon.enabled = true;
            }
            else
            {
                slotUI.icon.enabled = false;
            }
            slotUIs.Add(slotUI);
        }

        //------Partie item équippés
        var uiSlots = GameObject.FindObjectsByType<EquipmentSlotUI>(FindObjectsSortMode.None);
        foreach (var ui in uiSlots)
        {
            //Vider le slot
            ui.ClearSlot();

            // Si un item est équippé dans ce slot alors le mettre dans l'UI
            if (playerInventory.GetEquipped().TryGetValue(ui.acceptedType, out InventoryItem equippedItem))
            {
                ui.SetItem(equippedItem);
                ui.icon.enabled = true;
            }
            else
            {
                ui.icon.enabled = false;
            }
        }

        // Mise à jour de l'icon sur la souris
        if (itemOnCursor != null)
        {
            cursorIcon.sprite = itemOnCursor.itemData.icon;
            cursorIcon.enabled = true;
        }
        else
        {
            cursorIcon.enabled = false;
        }

        // Les bonus des items équipés changent les stats
        if (statsPanel != null)
        {
            statsPanel.Refresh();
        }
    }

    public void OnBackpackSlotClicked(int index)
    {
        var slotItem = playerInventory.GetBackpack()[index];

        if (itemOnCursor == null && slotItem != null)
        {
            // Ramasser l’item dans le slot
            itemOnCursor = slotItem;
            playerInventory.GetBackpack()[index] = null;
        }
        else if (itemOnCursor != null)
        {
            // Si slot vide, pose l’item
            if (slotItem == null)
            {
                playerInventory.GetBackpack()[index] = itemOnCursor;
                itemOnCursor = null;
            }
            else
            {
                // Sinon échange
                playerInventory.GetBackpack()[index] = itemOnCursor;
                itemOnCursor = slotItem;
            }
        }
        RefreshInventory();
    }

    public void OnEquipmentSlotClicked(EquipmentSlot slotType)
    {
        if (itemOnCursor == null || itemOnCursor.itemData.validSlot == slotType)
        {
            var item = playerInventory.TryEquipUnequipItem(itemOnCursor, slotType);
            itemOnCursor = item;
        }
        RefreshInventory();
    }
}
