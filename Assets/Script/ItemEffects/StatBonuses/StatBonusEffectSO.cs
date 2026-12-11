using UnityEngine;
[CreateAssetMenu(menuName = "ItemEffects/StatBonus")]
public class StatBonusEffectSO : ScriptableItemEffect
{
    public StatType statType;
    public int bonus;

    public override void Apply(PlayerStats stats)
    {
        stats.AddBonus(statType, bonus);
    }

    public override void Remove(PlayerStats stats)
    {
        stats.AddBonus(statType, -bonus);
    }
}
