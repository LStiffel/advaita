using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class CombinedInventoryUI : MonoBehaviour
{
    public GameObject slotPrefab;
    public Transform playerGrid;
    public Transform boxGrid;
    public Image cursorIcon;

    private InventoryItem itemOnCursor = null;

    private PlayerInventory playerInventory;
    private BoxInventory boxInventory;

    // Glisser-déposer : les slots sont recréés à chaque Refresh, donc le relâchement
    // de la souris est détecté ici plutôt que par OnEndDrag / OnDrop sur les slots
    private bool isDragging = false;
    private int dragOriginIndex = -1; // case d'où l'item a été ramassé en début de glisser, -1 sinon
    private bool dragOriginIsPlayer;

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
        // Fenêtre fermée en plein glisser : l'item retourne dans sa case
        if (isDragging)
        {
            isDragging = false;
            if (dragOriginIndex >= 0) HandleSlot(dragOriginIndex, dragOriginIsPlayer);
            dragOriginIndex = -1;
        }
    }

    // Appelé par un slot quand le joueur commence à glisser dessus
    public void OnSlotBeginDrag(int index, bool isPlayerInventory, bool slotHasItem)
    {
        if (itemOnCursor == null && !slotHasItem) return;
        isDragging = true;
        dragOriginIndex = -1;
        if (itemOnCursor == null)
        {
            // Ramasser l'item dans le slot
            dragOriginIndex = index;
            dragOriginIsPlayer = isPlayerInventory;
            OnSlotClicked(index, isPlayerInventory);
        }
    }

    private void EndDrag()
    {
        isDragging = false;
        CombinedSlotUI target = FindSlotUnderMouse();
        if (target != null)
        {
            HandleSlot(target.Index, target.IsPlayerInventory);
        }
        // Lâché hors d'une case : l'item retourne dans sa case.
        // Échange : l'item de la case d'arrivée va dans la case de départ
        if (itemOnCursor != null && dragOriginIndex >= 0)
        {
            HandleSlot(dragOriginIndex, dragOriginIsPlayer);
        }
        dragOriginIndex = -1;
        Refresh();
    }

    private CombinedSlotUI FindSlotUnderMouse()
    {
        var pointer = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            var slot = hit.gameObject.GetComponentInParent<CombinedSlotUI>();
            if (slot != null) return slot;
        }
        return null;
    }
    public void Open(PlayerInventory player, BoxInventory box)
    {
        playerInventory = player;
        boxInventory = box;
        Refresh();
    }

    public void Refresh()
    {
        foreach (Transform t in playerGrid) Destroy(t.gameObject);
        foreach (Transform t in boxGrid) Destroy(t.gameObject);

        // Remplir le sac du joueur
        for (int i = 0; i < playerInventory.inventorySize; i++)
        {
            var item = playerInventory.GetBackpack()[i];
            var slotGO = Instantiate(slotPrefab, playerGrid);
            var slot = slotGO.GetComponent<CombinedSlotUI>();
            slot.Init(i, item, true, this);
        }

        // Remplir la box
        for (int i = 0; i < boxInventory.GetBoxSize(); i++)
        {
            var item = boxInventory.GetItemAt(i);
            var slotGO = Instantiate(slotPrefab, boxGrid);
            var slot = slotGO.GetComponent<CombinedSlotUI>();
            slot.Init(i, item, false, this);
        }

        cursorIcon.enabled = itemOnCursor != null;
        if (itemOnCursor != null)
            cursorIcon.sprite = itemOnCursor.itemData.icon;
    }

    public void OnSlotClicked(int index, bool isPlayerInventory)
    {
        HandleSlot(index, isPlayerInventory);
        Refresh();
    }

    private void HandleSlot(int index, bool isPlayerInventory)
    {
        if (isPlayerInventory)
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
        }
        else
        {
            var slotItem = boxInventory.GetContent()[index];
            if (itemOnCursor == null && slotItem != null)
            {
                // Ramasser l’item dans le slot
                itemOnCursor = slotItem;
                boxInventory.GetContent()[index] = null;
                boxInventory.stockedItems--;
            }
            else if (itemOnCursor != null)
            {
                // Si slot vide, pose l’item
                if (slotItem == null)
                {
                    boxInventory.GetContent()[index] = itemOnCursor;
                    boxInventory.stockedItems++;
                    itemOnCursor = null;
                }
                else
                {
                    // Sinon échange
                    boxInventory.GetContent()[index] = itemOnCursor;
                    itemOnCursor = slotItem;
                }
            }
        }
    }

    public void CloseUI()
    {
        Time.timeScale = 1f;
        gameObject.SetActive(false);
    }
}
