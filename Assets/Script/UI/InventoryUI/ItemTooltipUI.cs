using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Infobulle de l'inventaire (construite par Tools → Inventory → Build Inventory UI) : au survol d'une case
// occupée, affiche le nom de l'objet, ses stats et ses effets, puis le rappel « E - Equip » / « E - Unequip ».
// Les cases sont recréées à chaque RefreshInventory : la case survolée est donc cherchée à chaque image
// (même lancer de rayon que le glisser-déposer) plutôt que par OnPointerEnter / OnPointerExit.
public class ItemTooltipUI : MonoBehaviour
{
    [SerializeField] private InventoryUIManager manager;
    [SerializeField] private RectTransform panel;   // planche + texte, cachée quand rien n'est survolé
    [SerializeField] private HudLabel text;
    [SerializeField] private int padding = 16;      // du bord de la planche au texte, en pixels du jeu
    [SerializeField] private Vector2Int cursorOffset = new Vector2Int(10, 6);

    // Teintes adoucies : lisibles sur le fond sombre sans trop trancher
    [SerializeField] private Color titleColor = new Color32(236, 204, 140, 255);
    [SerializeField] private Color bonusColor = new Color32(156, 204, 128, 255);
    [SerializeField] private Color malusColor = new Color32(214, 128, 108, 255);
    [SerializeField] private Color hintColor = new Color32(160, 146, 128, 255);

    private InventoryItem shownItem;
    private bool shownEquipped;
    private readonly StringBuilder builder = new StringBuilder();

    void OnDisable()
    {
        Hide();
    }

    void Update()
    {
        // Rien à montrer quand un objet est tenu : on est en train de le déplacer
        if (manager != null && manager.IsHoldingItem)
        {
            Hide();
            return;
        }

        InventoryItem item = FindItemUnderMouse(out bool equipped);
        if (item == null || item.itemData == null)
        {
            Hide();
            return;
        }

        if (item != shownItem || equipped != shownEquipped || !panel.gameObject.activeSelf)
            Show(item, equipped);

        FollowMouse();
    }

    private InventoryItem FindItemUnderMouse(out bool equipped)
    {
        equipped = false;
        if (EventSystem.current == null || Mouse.current == null) return null;

        var pointer = new PointerEventData(EventSystem.current) { position = Mouse.current.position.ReadValue() };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        foreach (var hit in hits)
        {
            var backpackSlot = hit.gameObject.GetComponentInParent<InventorySlotUI>();
            if (backpackSlot != null)
                return backpackSlot.GetItem();

            var equipmentSlot = hit.gameObject.GetComponentInParent<EquipmentSlotUI>();
            if (equipmentSlot != null)
            {
                equipped = true;
                return equipmentSlot.GetItem();
            }
        }
        return null;
    }

    private void Show(InventoryItem item, bool equipped)
    {
        shownItem = item;
        shownEquipped = equipped;

        // TMP ne mesure pas le texte dans une hiérarchie inactive : on active avant de mesurer
        panel.gameObject.SetActive(true);
        text.SetText(Describe(item, equipped));

        Vector2 size = text.PreferredSize;
        panel.sizeDelta = new Vector2(Mathf.Ceil(size.x) + 2 * padding, Mathf.Ceil(size.y) + 2 * padding);
    }

    private void Hide()
    {
        shownItem = null;
        if (panel != null && panel.gameObject.activeSelf)
            panel.gameObject.SetActive(false);
    }

    // En bas à droite de la souris ; basculé à gauche / au-dessus s'il sortirait de l'écran.
    // Positions en pixels du jeu (le parent est mis à l'échelle par UIPixelScale), arrondies pour un texte net.
    private void FollowMouse()
    {
        var parent = (RectTransform)panel.parent;
        Canvas canvas = parent.GetComponentInParent<Canvas>().rootCanvas;
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Mouse.current.position.ReadValue(), cam, out Vector2 mouse);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, Vector2.zero, cam, out Vector2 screenMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width, Screen.height), cam, out Vector2 screenMax);

        Vector2 size = panel.sizeDelta;
        float x = mouse.x + cursorOffset.x;
        if (x + size.x > screenMax.x)
            x = mouse.x - cursorOffset.x - size.x;
        float y = mouse.y - cursorOffset.y;   // haut de la planche (pivot en haut à gauche)
        if (y - size.y < screenMin.y)
            y = mouse.y + cursorOffset.y + size.y;

        x = Mathf.Clamp(x, screenMin.x, Mathf.Max(screenMin.x, screenMax.x - size.x));
        y = Mathf.Clamp(y, Mathf.Min(screenMax.y, screenMin.y + size.y), screenMax.y);

        // localPosition est relative au pivot du parent : on décale pour retomber sur le coin haut gauche de la planche
        Vector2 pivotOffset = new Vector2(panel.pivot.x * size.x, (panel.pivot.y - 1f) * size.y);
        panel.localPosition = new Vector3(Mathf.Round(x + pivotOffset.x), Mathf.Round(y + pivotOffset.y), 0f);
    }

    // ---------- Texte

    private string Describe(InventoryItem item, bool equipped)
    {
        ItemData data = item.itemData;
        builder.Clear();

        builder.Append(Colored(titleColor, string.IsNullOrEmpty(data.itemName) ? data.name : data.itemName));
        if (item.quantity > 1)
            builder.Append(" x").Append(item.quantity);
        builder.Append('\n').Append(Colored(hintColor, SlotName(data.validSlot)));

        int linesBeforeStats = builder.Length;

        if (data is WeaponData weapon)
        {
            Line($"Damage: {weapon.baseDamage:0.#}" + (weapon.damageType != DamageType.Physical ? $" ({weapon.damageType})" : ""));
            if (weapon.knockback != 0f) Line($"Knockback: {weapon.knockback:0.#}");
            Line($"Weight: {weapon.weight:0.#}");
        }
        else if (data is ShieldData shield)
        {
            Line($"Block: {shield.damageReductionPercent * 100f:0}%");
        }

        if (data is EquipmentData equipment)
        {
            Resistance("Armor", equipment.physicalResistance);
            Resistance("Fire Res.", equipment.fireResistance);
            Resistance("Lightning Res.", equipment.lightningResistance);
            Resistance("Ice Res.", equipment.iceResistance);
        }

        if (data.effects != null)
        {
            foreach (ScriptableItemEffect effect in data.effects)
            {
                if (effect is StatBonusEffectSO statBonus && statBonus.bonus != 0)
                    Line(Colored(statBonus.bonus > 0 ? bonusColor : malusColor, $"{statBonus.bonus:+0;-0} {statBonus.statType}"));
                else if (effect is ForcedKnockbackEffectSO forcedKnockback)
                    Line(forcedKnockback.value <= 0f ? "No knockback" : $"Knockback set to {forcedKnockback.value:0.#}");
            }
        }

        // Ligne vide entre l'en-tête et les stats, puis entre les stats et le rappel de touche
        if (builder.Length > linesBeforeStats)
            builder.Insert(linesBeforeStats, '\n');
        builder.Append("\n\n").Append(Colored(hintColor, equipped ? "E - Unequip" : "E - Equip"));
        return builder.ToString();
    }

    private void Line(string line)
    {
        builder.Append('\n').Append(line);
    }

    private void Resistance(string label, float value)
    {
        if (value != 0f)
            Line(Colored(value > 0f ? bonusColor : malusColor, $"{value:+0.#;-0.#} {label}"));
    }

    private static string Colored(Color color, string s)
    {
        return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{s}</color>";
    }

    // PrimaryWeapon -> "Primary Weapon"
    private static string SlotName(EquipmentSlot slot)
    {
        string name = slot.ToString();
        var sb = new StringBuilder(name.Length + 4);
        for (int i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i])) sb.Append(' ');
            sb.Append(name[i]);
        }
        return sb.ToString();
    }
}
