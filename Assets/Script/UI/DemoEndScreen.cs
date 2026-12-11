using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Écran de fin de la démo : "Thank you for playing!" + boutons Main menu / Keep exploring.
// Déclenché par l'action "endDemo" du TutorialManager (dernier dialogue de l'instructeur) ; attend que le dialogue
// soit fermé avant d'apparaître. Construit à la volée dans le canvas du HUD (celui qui a le HudPixelScaler),
// avec la planche et la police du rappel d'inventaire, comme LevelUpBanner : rien à placer dans la scène.
public class DemoEndScreen : MonoBehaviour
{
    const string HintName = "InventoryHint";
    const string MainMenuScene = "MainMenu";

    // En pixels du jeu (HudPixelScaler applique le zoom entier)
    const int TitleFontSize = 32;      // police bitmap : 16 = 1 px
    const int TextFontSize = 16;
    const int PanelWidth = 344;
    const int PanelHeight = 132;
    const int ButtonWidth = 112;
    const int ButtonHeight = 26;
    static readonly Vector4 PlankBorder = new Vector4(8, 7, 8, 7);

    const float AppearDelay = 0.6f;
    const float FadeDuration = 0.5f;
    const float DimAlpha = 0.75f;

    static readonly Color TitleColor = new Color32(255, 214, 92, 255);
    static readonly Color TextColor = new Color32(243, 233, 210, 255);
    static readonly Color ShadowColor = new Color32(42, 22, 20, 255);

    static DemoEndScreen current;

    CanvasGroup group;
    Button firstButton;
    Sprite panelSprite;
    Color panelColor = new Color(0.45f, 0.3f, 0.2f, 1f);
    TMP_FontAsset font;
    float previousTimeScale = 1f;

    public static void Show()
    {
        if (current != null) return;
        current = Create();
        if (current != null) current.StartCoroutine(current.Appear());
    }

    static DemoEndScreen Create()
    {
        HudPixelScaler hud = null;
        foreach (var scaler in FindObjectsByType<HudPixelScaler>(FindObjectsInactive.Exclude))
        {
            if (scaler.isActiveAndEnabled) { hud = scaler; break; }
        }
        if (hud == null)
        {
            Debug.LogWarning("DemoEndScreen : aucun canvas avec HudPixelScaler dans la scène.");
            return null;
        }

        var go = new GameObject("DemoEndScreen", typeof(RectTransform));
        go.layer = hud.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(hud.transform, false);
        Stretch(rt);

        // Canvas à part : au-dessus de tout le HUD, et cliquable
        var canvas = go.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 500;
        go.AddComponent<GraphicRaycaster>();

        var screen = go.AddComponent<DemoEndScreen>();
        var hint = FindDeep(hud.transform, HintName);
        var hintImage = hint != null ? hint.GetComponent<Image>() : null;
        if (hintImage != null && hintImage.sprite != null)
        {
            Sprite plank = hintImage.sprite;
            screen.panelSprite = Sprite.Create(plank.texture, plank.rect, new Vector2(0.5f, 0.5f),
                plank.pixelsPerUnit, 0, SpriteMeshType.FullRect, PlankBorder);
            screen.panelColor = hintImage.color;
            screen.panelColor.a = 1f;
        }
        var anyText = hud.GetComponentInChildren<TextMeshProUGUI>(true);
        if (anyText != null) screen.font = anyText.font;

        screen.Build();
        return screen;
    }

    void Build()
    {
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        // Fond assombri sur tout l'écran
        var dim = NewRect("Dim", transform);
        Stretch(dim);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, DimAlpha);

        var panel = NewRect("Panel", transform);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        AddPlank(panel);

        AddText(panel, "THANK YOU FOR PLAYING!", TitleFontSize, TitleColor, -10, 2);
        AddText(panel, "You reached the end of the Advaita demo.", TextFontSize, TextColor, -48, 1);
        AddText(panel, "More fights and areas are on the way!", TextFontSize, TextColor, -64, 1);

        firstButton = AddButton(panel, "Main menu", new Vector2(-ButtonWidth / 2 - 6, 18), GoToMainMenu);
        var keepButton = AddButton(panel, "Keep exploring", new Vector2(ButtonWidth / 2 + 6, 18), Close);

        // Navigation clavier gauche/droite entre les deux boutons
        var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = keepButton, selectOnLeft = keepButton };
        firstButton.navigation = nav;
        keepButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = firstButton, selectOnRight = firstButton };
    }

    IEnumerator Appear()
    {
        // L'action "endDemo" part avant la fermeture du dialogue
        var dialogue = FindFirstObjectByType<DialogueManager>();
        while (dialogue != null && dialogue.IsDialogueRunning())
            yield return null;
        yield return new WaitForSecondsRealtime(AppearDelay);

        transform.SetAsLastSibling();
        previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;

        for (float t = 0f; t < FadeDuration; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / FadeDuration;
            yield return null;
        }
        group.alpha = 1f;
        group.interactable = true;
        group.blocksRaycasts = true;

        EnsureEventSystem();
        EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
    }

    void GoToMainMenu()
    {
        SaveGame.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    void Close()
    {
        Time.timeScale = previousTimeScale;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        current = null;
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    // ---------- Construction ----------

    void AddPlank(RectTransform rect)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = panelSprite;
        image.type = Image.Type.Sliced;
        image.color = panelColor;
    }

    void AddText(RectTransform parent, string text, int size, Color color, int top, int shadowOffset)
    {
        var root = NewRect("Text", parent);
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0, top);
        root.sizeDelta = new Vector2(0, size);
        BuildLabel(root, text, size, ShadowColor, new Vector2(shadowOffset, -shadowOffset));
        BuildLabel(root, text, size, color, Vector2.zero);
    }

    Button AddButton(RectTransform parent, string label, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var rect = NewRect(label, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
        AddPlank(rect);

        var button = rect.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        colors.fadeDuration = 0.05f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        // Le texte du bouton sélectionné passe en doré
        var text = rect.gameObject.AddComponent<DemoEndButtonLabel>();
        text.shadow = BuildLabel(rect, label, TextFontSize, ShadowColor, new Vector2(1, -1));
        text.label = BuildLabel(rect, label, TextFontSize, TextColor, Vector2.zero);
        text.normal = TextColor;
        text.selected = TitleColor;
        return button;
    }

    TextMeshProUGUI BuildLabel(RectTransform parent, string text, int size, Color color, Vector2 offset)
    {
        var rect = NewRect("Label", parent);
        Stretch(rect);
        rect.anchoredPosition = offset;
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        tmp.text = text;
        return tmp;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        EventSystem.current = go.GetComponent<EventSystem>();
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
}

// Texte doré quand le bouton est sélectionné (clavier) ou survolé (souris)
public class DemoEndButtonLabel : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    public TextMeshProUGUI label;
    public TextMeshProUGUI shadow;
    public Color normal;
    public Color selected;

    public void OnSelect(BaseEventData eventData) => label.color = selected;
    public void OnDeselect(BaseEventData eventData) => label.color = normal;
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }
    public void OnPointerExit(PointerEventData eventData) { }
}
