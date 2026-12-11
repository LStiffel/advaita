using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Notifications "[objet] x1" sous le rappel d'inventaire quand le joueur obtient un objet
// (PlayerInventory.ItemReceived). Chaque notification monte depuis le bas en apparaissant, reste quelques
// secondes puis s'efface ; les suivantes s'empilent dessous et remontent quand la place se libère.
// Construit au lancement à côté de l'InventoryHint existant (même planche, même couleur, police du HUD) :
// pas besoin de relancer Tools → HUD, les réglages faits à la main sur le rappel sont repris tels quels.
public class ItemReceivedFeed : MonoBehaviour
{
    const string HintName = "InventoryHint";

    // Tout en pixels du jeu (HudPixelScaler applique le zoom entier)
    const int FontPixelSize = 16;
    const int Gap = 2;            // sous le rappel d'inventaire
    const int Spacing = 2;        // entre deux notifications
    const int Height = 24;
    const int PaddingLeft = 6;
    const int PaddingRight = 7;
    const int IconSize = 16;
    const int IconGap = 4;
    const int TextTop = 5;        // haut des majuscules ~2 px sous le haut du rectangle de texte
    const int RiseDistance = 10;  // départ sous l'emplacement final
    static readonly Vector4 PlankBorder = new Vector4(8, 7, 8, 7); // 9-slice de la planche (g, b, d, h)

    const int MaxVisible = 5;
    const float DisplayDuration = 2.5f;
    const float MinTimeOnTop = 0.4f;   // évite que toute la pile disparaisse d'un coup
    const float FadeInDuration = 0.15f;
    const float FadeOutDuration = 0.25f;
    const float SlideSharpness = 14f;

    static readonly Color TextColor = new Color32(243, 233, 210, 255);
    static readonly Color ShadowColor = new Color32(42, 22, 20, 255);

    class Toast
    {
        public RectTransform rect;
        public CanvasGroup group;
        public float y;
        public float age;
        public float timeOnTop;
        public bool leaving;
    }

    readonly List<Toast> toasts = new List<Toast>();
    readonly Queue<(ItemData data, int quantity)> pending = new Queue<(ItemData, int)>();

    Sprite panelSprite;
    Color panelColor = Color.white;
    TMP_FontAsset font;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var scaler in FindObjectsByType<HudPixelScaler>(FindObjectsInactive.Include))
        {
            if (scaler.gameObject.scene != scene) continue;

            var hint = FindDeep(scaler.transform, HintName) as RectTransform;
            if (hint != null && hint.parent.GetComponentInChildren<ItemReceivedFeed>(true) == null)
                Create(hint);
        }
    }

    static void Create(RectTransform hint)
    {
        var go = new GameObject("ItemReceivedFeed", typeof(RectTransform));
        go.layer = hint.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(hint.parent, false);
        rt.SetSiblingIndex(hint.GetSiblingIndex() + 1);

        // Coin haut droit du flux = coin bas droit du rappel, quel que soit son pivot
        rt.anchorMin = hint.anchorMin;
        rt.anchorMax = hint.anchorMax;
        rt.pivot = new Vector2(1, 1);
        Vector2 size = hint.rect.size;
        rt.anchoredPosition = hint.anchoredPosition
            + new Vector2((1 - hint.pivot.x) * size.x, -hint.pivot.y * size.y - Gap);
        rt.anchoredPosition = new Vector2(Mathf.Round(rt.anchoredPosition.x), Mathf.Round(rt.anchoredPosition.y));
        rt.sizeDelta = Vector2.zero;

        var feed = go.AddComponent<ItemReceivedFeed>();
        var hintImage = hint.GetComponent<Image>();
        if (hintImage != null && hintImage.sprite != null)
        {
            Sprite plank = hintImage.sprite;
            feed.panelSprite = Sprite.Create(plank.texture, plank.rect, new Vector2(0.5f, 0.5f),
                plank.pixelsPerUnit, 0, SpriteMeshType.FullRect, PlankBorder);
            feed.panelColor = hintImage.color;
        }
        var anyText = hint.parent.GetComponentInChildren<TextMeshProUGUI>(true);
        if (anyText != null)
            feed.font = anyText.font;
    }

    static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    void OnEnable()
    {
        PlayerInventory.ItemReceived += OnItemReceived;
    }

    void OnDisable()
    {
        PlayerInventory.ItemReceived -= OnItemReceived;
    }

    void OnItemReceived(ItemData data, int quantity)
    {
        pending.Enqueue((data, quantity));
    }

    void Update()
    {
        // Temps réel : les notifications continuent si le jeu est en pause (inventaire ouvert...)
        float dt = Time.unscaledDeltaTime;

        while (toasts.Count < MaxVisible && pending.Count > 0)
        {
            var (data, quantity) = pending.Dequeue();
            if (data != null)
                toasts.Add(Spawn(data, quantity, SlotY(toasts.Count)));
        }

        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            Toast toast = toasts[i];
            toast.age += dt;
            if (i == 0)
                toast.timeOnTop += dt;

            float targetY = SlotY(i);
            if (toast.leaving)
            {
                toast.group.alpha -= dt / FadeOutDuration;
                if (toast.group.alpha <= 0f)
                {
                    Destroy(toast.rect.gameObject);
                    toasts.RemoveAt(i);
                    continue;
                }
                targetY += RiseDistance / 2f; // s'efface en continuant de monter
            }
            else
            {
                toast.group.alpha = Mathf.MoveTowards(toast.group.alpha, 1f, dt / FadeInDuration);
                // Seule la notification du haut s'en va : les autres attendent leur tour
                if (i == 0 && toast.age >= DisplayDuration && toast.timeOnTop >= MinTimeOnTop)
                    toast.leaving = true;
            }

            toast.y = Mathf.Lerp(toast.y, targetY, 1f - Mathf.Exp(-SlideSharpness * dt));
            if (Mathf.Abs(toast.y - targetY) < 0.5f)
                toast.y = targetY;
            // Arrondi au pixel du jeu pour garder le pixel art net
            toast.rect.anchoredPosition = new Vector2(0, Mathf.Round(toast.y));
        }
    }

    static float SlotY(int index) => -index * (Height + Spacing);

    Toast Spawn(ItemData data, int quantity, float targetY)
    {
        string itemName = string.IsNullOrEmpty(data.itemName) ? data.name : data.itemName;
        string text = $"{itemName} x{quantity}";

        RectTransform root = NewRect("Toast", transform);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 1);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var panel = root.gameObject.AddComponent<Image>();
        panel.sprite = panelSprite;
        panel.type = Image.Type.Sliced;
        panel.color = panelSprite != null ? panelColor : new Color(0f, 0f, 0f, 0.5f);
        panel.raycastTarget = false;

        RectTransform icon = NewRect("Icon", root);
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0, 1);
        icon.anchoredPosition = new Vector2(PaddingLeft, -(Height - IconSize) / 2);
        icon.sizeDelta = new Vector2(IconSize, IconSize);
        var iconImage = icon.gameObject.AddComponent<Image>();
        iconImage.sprite = data.icon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = data.icon != null;

        RectTransform labelRoot = NewRect("Label", root);
        labelRoot.anchorMin = labelRoot.anchorMax = labelRoot.pivot = new Vector2(0, 1);
        labelRoot.anchoredPosition = new Vector2(PaddingLeft + IconSize + IconGap, -TextTop);
        BuildText("Shadow", labelRoot, ShadowColor, new Vector2(1, -1), text);
        TextMeshProUGUI label = BuildText("Text", labelRoot, TextColor, Vector2.zero, text);

        float textWidth = Mathf.Ceil(label.GetPreferredValues(text).x);
        labelRoot.sizeDelta = new Vector2(textWidth + 1, FontPixelSize);
        root.sizeDelta = new Vector2(PaddingLeft + IconSize + IconGap + textWidth + PaddingRight, Height);

        var toast = new Toast { rect = root, group = group, y = targetY - RiseDistance };
        root.anchoredPosition = new Vector2(0, toast.y);
        return toast;
    }

    TextMeshProUGUI BuildText(string name, RectTransform parent, Color color, Vector2 offset, string text)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offset;
        rt.offsetMax = offset;

        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.fontSize = FontPixelSize;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }
}
