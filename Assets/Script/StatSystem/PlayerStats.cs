using UnityEngine;
using System;

public enum StatType
{
    Strength,
    Dexterity,
    Agility,
    Intelligence,
    Luck
}

public class PlayerStats : MonoBehaviour
{
    //Partie stats du joueur
    [Header("Base Stats")]
    public int baseStrength = 5;
    public int baseDexterity = 5;
    public int baseAgility = 5;
    public int baseIntelligence = 5;
    public int baseLuck = 5;

    [Header("Current Bonuses")]
    [SerializeField] private int bonusStrength = 0;
    [SerializeField] private int bonusDexterity = 0;
    [SerializeField] private int bonusAgility = 0;
    [SerializeField] private int bonusIntelligence = 0;
    [SerializeField] private int bonusLuck = 0;

    public int Strength => baseStrength + bonusStrength;
    public int Dexterity => baseDexterity + bonusDexterity;
    public int Agility => baseAgility + bonusAgility;
    public int Intelligence => baseIntelligence + bonusIntelligence;
    public int Luck => baseLuck + bonusLuck;

    public int GetStat(StatType statType)
    {
        switch (statType)
        {
            case StatType.Strength: return Strength;
            case StatType.Dexterity: return Dexterity;
            case StatType.Agility: return Agility;
            case StatType.Intelligence: return Intelligence;
            case StatType.Luck: return Luck;
            default: return 0;
        }
    }

    // Part de la stat apportée par les items équipés
    public int GetBonus(StatType statType)
    {
        switch (statType)
        {
            case StatType.Strength: return bonusStrength;
            case StatType.Dexterity: return bonusDexterity;
            case StatType.Agility: return bonusAgility;
            case StatType.Intelligence: return bonusIntelligence;
            case StatType.Luck: return bonusLuck;
            default: return 0;
        }
    }

    //Partie en lien avec le level
    public int level = 1;
    public int expPoints = 0;
    private int expToLevelUp = 100;
    private int statPoint = 0;


    //Partie en lien avec les items

    [HideInInspector] public float forcedKnockback = -1; //Knockback forcé quand positif

    public void AddBonus(StatType statType, int amount)
    {
        switch (statType)
        {
            case StatType.Strength:
                bonusStrength += amount;
                break;
            case StatType.Dexterity:
                bonusDexterity += amount;
                break;
            case StatType.Agility:
                bonusAgility += amount;
                break;
            case StatType.Intelligence:
                bonusIntelligence += amount;
                break;
            case StatType.Luck:
                bonusLuck += amount;
                break;
        }
    }

    public void ResetAllBonuses()
    {
        bonusStrength = 0;
        bonusDexterity = 0;
        bonusAgility = 0;
        bonusIntelligence = 0;
        bonusLuck = 0;
    }

    public void SetKnockback(float value)
    {
        forcedKnockback = value;
    }

    public void GainExp(int amount)
    {
        expPoints += amount;
        if (expPoints >= expToLevelUp)
        {
            LevelUp();
            SetNewExpToLvlUp();
        }
        GetComponent<PlayerUI>().UpdateExperience(expPoints, expToLevelUp);
    }
    private void LevelUp()
    {
        level++;
        int expOverflow = expPoints - expToLevelUp;
        expPoints = expOverflow;
        SetNewExpToLvlUp();
        statPoint += 1;
        baseStrength += 1;
        baseDexterity += 1;
        baseAgility += 1;
        baseIntelligence += 1;
        baseLuck += 1;
        GetComponent<PlayerUI>().UpdateLevel(level);
        GameFeel.LevelUp(gameObject, level);
    }
    private void SetNewExpToLvlUp()
    {
        expToLevelUp = (int)Math.Floor(100 * Math.Pow(1.15, level));
    }

    // ---------- Progression conservée à la mort et sauvegardée (GameProgress) ----------

    // Stats de base seulement : les bonus viennent des objets équipés, réappliqués à leur rééquipement
    [Serializable]
    public struct Progress
    {
        public int level;   // 0 = rien d'enregistré
        public int expPoints;
        public int statPoint;
        public int strength, dexterity, agility, intelligence, luck;

        public static Progress None => default;
    }

    public Progress GetProgress() => new Progress
    {
        level = level,
        expPoints = expPoints,
        statPoint = statPoint,
        strength = baseStrength,
        dexterity = baseDexterity,
        agility = baseAgility,
        intelligence = baseIntelligence,
        luck = baseLuck,
    };

    public void SetProgress(Progress progress)
    {
        if (progress.level <= 0) return;

        level = progress.level;
        expPoints = progress.expPoints;
        statPoint = progress.statPoint;
        baseStrength = progress.strength;
        baseDexterity = progress.dexterity;
        baseAgility = progress.agility;
        baseIntelligence = progress.intelligence;
        baseLuck = progress.luck;
        // Comme à la montée de niveau ; au niveau 1 le seuil reste celui de départ
        if (level > 1) SetNewExpToLvlUp();

        var playerUI = GetComponent<PlayerUI>();
        playerUI.UpdateLevel(level);
        playerUI.UpdateExperience(expPoints, expToLevelUp);
    }
}
