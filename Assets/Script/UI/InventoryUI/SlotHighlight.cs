using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Affiche les crochets de survol d'une case d'inventaire quand la souris est dessus
public class SlotHighlight : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image highlight;

    void OnEnable()
    {
        Show(false);
    }

    void OnDisable()
    {
        Show(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Show(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Show(false);
    }

    void Show(bool visible)
    {
        if (highlight != null)
            highlight.enabled = visible;
    }
}
