using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Défilement de la réserve case par case : un cran de molette = une rangée de cases.
// À poser sur le Viewport du ScrollRect : il reçoit la molette avant le ScrollRect parent.
// La position du contenu reste sur des pixels entiers (glisser la barre de défilement compris),
// sinon les icônes en filtrage Point tremblent pendant le défilement.
[RequireComponent(typeof(RectTransform))]
public class ScrollRowStep : MonoBehaviour, IScrollHandler
{
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private float rowHeight = 40f;   // case + espacement, en pixels du jeu

    void OnEnable()
    {
        if (scrollRect != null)
            scrollRect.onValueChanged.AddListener(Snap);
    }

    void OnDisable()
    {
        if (scrollRect != null)
            scrollRect.onValueChanged.RemoveListener(Snap);
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (scrollRect == null || Mathf.Approximately(eventData.scrollDelta.y, 0f)) return;

        RectTransform content = scrollRect.content;
        float maxY = Mathf.Max(0f, content.rect.height - scrollRect.viewport.rect.height);
        float y = content.anchoredPosition.y - Mathf.Sign(eventData.scrollDelta.y) * rowHeight;
        y = Mathf.Clamp(Mathf.Round(y / rowHeight) * rowHeight, 0f, maxY);

        scrollRect.StopMovement();
        content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);
    }

    void Snap(Vector2 _)
    {
        RectTransform content = scrollRect.content;
        Vector2 position = content.anchoredPosition;
        Vector2 rounded = new Vector2(Mathf.Round(position.x), Mathf.Round(position.y));
        if (rounded != position)
            content.anchoredPosition = rounded;
    }
}
