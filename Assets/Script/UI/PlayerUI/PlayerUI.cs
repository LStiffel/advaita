using UnityEngine;

public class PlayerUI : MonoBehaviour
{
    public HudBar healthBar;
    public HudBar staminaBar;
    public HudBar experienceBar;
    public HudLabel levelCounterText;
    public HudLabel potionsCounterText;

    public void UpdateHealth(float current, float max)
    {
        healthBar.SetValue(current, max);
    }

    public void UpdateStamina(float current, float max)
    {
        staminaBar.SetValue(current, max);
    }

    public void UpdateExperience(float current, float max)
    {
        experienceBar.SetValue(current, max);
    }

    public void UpdateLevel(int level)
    {
        levelCounterText.SetText($"LV {level}");
    }

    public void UpdatePotionsCount(int potions)
    {
        potionsCounterText.SetText($"x{potions}");
    }
}
