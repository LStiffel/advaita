using System.Collections.Generic;
using UnityEngine;

public class EnemyStats : MonoBehaviour
{
    [System.Serializable]
    public class ResistanceEntry
    {
        public DamageType type;
        [Range(-1f, 1f)] public float resistance; // -1 = vulnérable, 0 = neutre, 1 = immunisé
    }

    [Header("Resistances")]
    public List<ResistanceEntry> resistances = new List<ResistanceEntry>();

    private Dictionary<DamageType, float> resistanceDict;

    private void Awake()
    {
        resistanceDict = new Dictionary<DamageType, float>();

        foreach (var entry in resistances)
        {
            resistanceDict[entry.type] = entry.resistance;
        }
    }

    public float GetResistance(DamageType type)
    {
        if (resistanceDict.TryGetValue(type, out float value))
            return value;

        return 0f; // neutre par défaut
    }
}
