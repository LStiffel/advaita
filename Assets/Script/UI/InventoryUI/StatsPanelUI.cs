using UnityEngine;

// Panneau des statistiques à droite de l'inventaire (construit par Tools → Inventory → Build Inventory UI).
// Rafraîchi par InventoryUIManager à chaque mise à jour : ouverture, équipement / déséquipement.
// Affiche la stat totale suivie du bonus des items équipés : "7 (+2)" en vert, "4 (-1)" en rouge.
// Sous les stats : résistance totale de l'équipement par type de dégâts, suivie de la réduction de dégâts : "16 (12%)".
public class StatsPanelUI : MonoBehaviour
{
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private HudLabel levelValue;
    [SerializeField] private HudLabel[] statValues;         // une valeur par StatType, dans l'ordre de l'enum
    [SerializeField] private HudLabel[] resistanceValues;   // une valeur par DamageType, dans l'ordre de l'enum

    [SerializeField] private Color bonusColor = new Color32(126, 217, 87, 255);
    [SerializeField] private Color malusColor = new Color32(230, 90, 70, 255);

    public void Refresh()
    {
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();
        if (playerStats == null) return;

        if (levelValue != null)
            levelValue.SetText(playerStats.level.ToString());

        for (int i = 0; i < statValues.Length; i++)
        {
            if (statValues[i] == null) continue;

            StatType stat = (StatType)i;
            int bonus = playerStats.GetBonus(stat);
            string text = playerStats.GetStat(stat).ToString();
            if (bonus != 0)
            {
                string color = ColorUtility.ToHtmlStringRGB(bonus > 0 ? bonusColor : malusColor);
                text += $" <color=#{color}>({bonus:+0;-0})</color>";
            }
            statValues[i].SetText(text);
        }

        RefreshResistances();
    }

    private void RefreshResistances()
    {
        if (resistanceValues == null) return;
        if (playerHealth == null)
            playerHealth = playerStats.GetComponent<PlayerHealth>();
        if (playerHealth == null) return;

        for (int i = 0; i < resistanceValues.Length; i++)
        {
            if (resistanceValues[i] == null) continue;

            DamageType type = (DamageType)i;
            float total = playerHealth.GetTotalResistance(type);
            string text = total.ToString("0.#");
            if (total > 0f)   // racine carrée dans le calcul : pas de réduction pour un total négatif
            {
                string color = ColorUtility.ToHtmlStringRGB(bonusColor);
                text += $" <color=#{color}>({playerHealth.GetDamageReduction(type) * 100f:0}%)</color>";
            }
            resistanceValues[i].SetText(text);
        }
    }
}
