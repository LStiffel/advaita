using UnityEngine;
using UnityEngine.UI;

// Barre du HUD en pixel art : la largeur du remplissage est arrondie au pixel du jeu (Image Sliced, pas Filled,
// pour garder les bouts arrondis) et une traînée claire rattrape la valeur quand elle baisse.
public class HudBar : MonoBehaviour
{
    [SerializeField] private RectTransform fill;
    [SerializeField] private RectTransform trail;   // optionnelle
    [SerializeField, Range(0f, 1f)] private float startValue = 1f;
    [SerializeField] private float trailDelay = 0.35f;
    [SerializeField] private float trailSpeed = 0.6f;   // fraction de barre par seconde

    // En dessous, les bouts arrondis du remplissage se chevauchent
    const int MinVisibleWidth = 2;

    Image fillImage;
    Image trailImage;
    float value;
    float trailValue;
    float trailTimer;

    void Awake()
    {
        fillImage = fill.GetComponent<Image>();
        if (trail != null)
            trailImage = trail.GetComponent<Image>();

        value = trailValue = startValue;
        Apply(fill, fillImage, value);
        Apply(trail, trailImage, trailValue);
    }

    void Update()
    {
        if (trail == null || trailValue <= value) return;

        if (trailTimer > 0f)
        {
            trailTimer -= Time.deltaTime;
            return;
        }
        trailValue = Mathf.MoveTowards(trailValue, value, trailSpeed * Time.deltaTime);
        Apply(trail, trailImage, trailValue);
    }

    public void SetValue(float current, float max)
    {
        float newValue = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        if (newValue < value)
            trailTimer = trailDelay;
        else
            trailValue = Mathf.Max(trailValue, newValue);

        value = newValue;
        Apply(fill, fillImage, value);
        Apply(trail, trailImage, Mathf.Max(trailValue, value));
    }

    void Apply(RectTransform target, Image image, float amount)
    {
        if (target == null) return;

        float fullWidth = ((RectTransform)target.parent).rect.width;
        int width = Mathf.RoundToInt(amount * fullWidth);
        image.enabled = width >= MinVisibleWidth;
        target.sizeDelta = new Vector2(width, target.sizeDelta.y);
    }
}
