using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bandeau "LEVEL UP!" qui tombe du haut de l'écran en rebondissant, fait sauter ses lettres en vague,
// passe un reflet sur la planche et lâche quelques paillettes, puis remonte et disparaît.
// Construit à la première montée de niveau dans le canvas du HUD (celui qui a le HudPixelScaler), avec la planche
// et la police du rappel d'inventaire : rien à placer dans la scène. Temps réel : continue pendant hitstop et pause.
// Usage : GameFeel.LevelUp(...) plutôt que directement.
public class LevelUpBanner : MonoBehaviour
{
    const string HintName = "InventoryHint";

    // Tout en pixels du jeu (HudPixelScaler applique le zoom entier)
    const int TitleFontSize = 32;      // police bitmap : 16 = 1 px, donc 32 = 2 px, reste net
    const int SubFontSize = 16;
    const int MinWidth = 176;
    const int PaddingX = 18;
    const int Height = 54;
    const int TitleTop = 5;
    const int SubTop = 33;
    const int TopMargin = 8;           // sous le haut de l'écran une fois posé
    const int ShineInset = 3;          // le reflet reste sur le bois, pas sur le bord de la planche
    static readonly Vector4 PlankBorder = new Vector4(8, 7, 8, 7);

    const float DropDuration = 0.45f;
    const float HoldDuration = 2.2f;
    const float RiseDuration = 0.35f;
    const float HopHeight = 5f;        // saut des lettres à l'arrivée
    const float HopDuration = 0.28f;
    const float HopStagger = 0.045f;
    const float IdleWaveHeight = 1.5f; // vague légère pendant l'attente
    const float ShineDuration = 0.45f;
    const int SparkleCount = 14;

    static readonly Color TitleColor = new Color32(255, 214, 92, 255);
    static readonly Color SubColor = new Color32(243, 233, 210, 255);
    static readonly Color ShadowColor = new Color32(42, 22, 20, 255);
    static readonly Color SparkleColor = new Color32(255, 230, 140, 255);

    class Sparkle
    {
        public RectTransform rect;
        public Image image;
        public Vector2 position;
        public Vector2 velocity;
        public float life;
        public float age;
    }

    static LevelUpBanner current;

    RectTransform root;
    CanvasGroup group;
    RectTransform shine;
    TextMeshProUGUI title, titleShadow, sub, subShadow;
    readonly List<Sparkle> sparkles = new List<Sparkle>();

    Sprite panelSprite;
    Color panelColor = Color.white;
    TMP_FontAsset font;

    float timer = -1f;
    bool landed;
    float landTime;

    // Fait tomber le bandeau ; s'il est déjà affiché, il rebondit à nouveau avec le nouveau niveau
    public static void Show(int level)
    {
        if (current == null) current = Create();
        if (current != null) current.Play(level);
    }

    static LevelUpBanner Create()
    {
        HudPixelScaler hud = null;
        foreach (var scaler in FindObjectsByType<HudPixelScaler>(FindObjectsInactive.Exclude))
        {
            if (scaler.isActiveAndEnabled) { hud = scaler; break; }
        }
        if (hud == null) return null;

        var go = new GameObject("LevelUpBanner", typeof(RectTransform));
        go.layer = hud.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(hud.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = Vector2.zero;

        var banner = go.AddComponent<LevelUpBanner>();
        var hint = FindDeep(hud.transform, HintName);
        var hintImage = hint != null ? hint.GetComponent<Image>() : null;
        if (hintImage != null && hintImage.sprite != null)
        {
            Sprite plank = hintImage.sprite;
            banner.panelSprite = Sprite.Create(plank.texture, plank.rect, new Vector2(0.5f, 0.5f),
                plank.pixelsPerUnit, 0, SpriteMeshType.FullRect, PlankBorder);
            banner.panelColor = hintImage.color;
            banner.panelColor.a = 1f; // le rappel est semi-transparent, le bandeau doit claquer
        }
        var anyText = hud.GetComponentInChildren<TextMeshProUGUI>(true);
        if (anyText != null) banner.font = anyText.font;

        banner.Build();
        return banner;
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

    void Build()
    {
        root = NewRect("Panel", transform);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        var panel = root.gameObject.AddComponent<Image>();
        panel.sprite = panelSprite;
        panel.type = Image.Type.Sliced;
        panel.color = panelSprite != null ? panelColor : new Color(0.25f, 0.15f, 0.1f, 0.9f);
        panel.raycastTarget = false;

        // Reflet : une bande claire qui traverse la planche, coupée aux bords du bois, sous le texte
        RectTransform shineArea = NewRect("ShineArea", root);
        shineArea.anchorMin = Vector2.zero;
        shineArea.anchorMax = Vector2.one;
        shineArea.offsetMin = new Vector2(ShineInset, ShineInset);
        shineArea.offsetMax = new Vector2(-ShineInset, -ShineInset);
        shineArea.gameObject.AddComponent<RectMask2D>();
        shine = NewRect("Shine", shineArea);
        shine.anchorMin = new Vector2(0f, 0f);
        shine.anchorMax = new Vector2(0f, 1f);
        shine.pivot = new Vector2(0.5f, 0.5f);
        shine.sizeDelta = new Vector2(6, 0);
        AddBar(shine, 0, 6, 0.35f);
        AddBar(shine, 2, 2, 0.45f);  // cœur plus clair
        AddBar(shine, 9, 2, 0.2f);   // filet qui suit
        shine.gameObject.SetActive(false);

        RectTransform titleRoot = NewRect("Title", root);
        titleRoot.anchorMin = new Vector2(0f, 1f);
        titleRoot.anchorMax = new Vector2(1f, 1f);
        titleRoot.pivot = new Vector2(0.5f, 1f);
        titleRoot.anchoredPosition = new Vector2(0, -TitleTop);
        titleRoot.sizeDelta = new Vector2(0, TitleFontSize);
        titleShadow = BuildText("Shadow", titleRoot, ShadowColor, new Vector2(2, -2), TitleFontSize);
        title = BuildText("Text", titleRoot, TitleColor, Vector2.zero, TitleFontSize);

        RectTransform subRoot = NewRect("Sub", root);
        subRoot.anchorMin = new Vector2(0f, 1f);
        subRoot.anchorMax = new Vector2(1f, 1f);
        subRoot.pivot = new Vector2(0.5f, 1f);
        subRoot.anchoredPosition = new Vector2(0, -SubTop);
        subRoot.sizeDelta = new Vector2(0, SubFontSize);
        subShadow = BuildText("Shadow", subRoot, ShadowColor, new Vector2(1, -1), SubFontSize);
        sub = BuildText("Text", subRoot, SubColor, Vector2.zero, SubFontSize);

        root.gameObject.SetActive(false);
    }

    void AddBar(RectTransform parent, int x, int width, float alpha)
    {
        RectTransform bar = NewRect("Bar", parent);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(0f, 1f);
        bar.pivot = new Vector2(0f, 0.5f);
        bar.anchoredPosition = new Vector2(x - 6, 0);
        bar.sizeDelta = new Vector2(width, 0);
        var image = bar.gameObject.AddComponent<Image>();
        image.color = new Color(1f, 0.95f, 0.8f, alpha);
        image.raycastTarget = false;
    }

    void Play(int level)
    {
        SetText(title, titleShadow, "LEVEL UP!");
        SetText(sub, subShadow, $"LV {level}  -  ALL STATS +1");

        float width = Mathf.Max(title.GetPreferredValues("LEVEL UP!").x, sub.GetPreferredValues(sub.text).x);
        width = Mathf.Max(MinWidth, Mathf.Ceil(width) + PaddingX * 2);
        // Largeur paire : le bandeau centré reste aligné sur les pixels
        root.sizeDelta = new Vector2(Mathf.Ceil(width / 2f) * 2f, Height);

        transform.SetAsLastSibling();
        root.gameObject.SetActive(true);
        group.alpha = 1f;
        timer = 0f;
        landed = false;
        root.anchoredPosition = new Vector2(0, HiddenY());
    }

    static void SetText(TextMeshProUGUI text, TextMeshProUGUI shadow, string value)
    {
        text.text = value;
        shadow.text = value;
    }

    float HiddenY() => Height + 4f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        UpdateSparkles(dt);
        if (timer < 0f) return;

        timer += dt;
        float y;
        if (timer < DropDuration)
        {
            y = Mathf.LerpUnclamped(HiddenY(), -TopMargin, EaseOutBack(timer / DropDuration));
            // Arrivée : premier passage au point d'arrêt, avant le rebond
            if (!landed && timer / DropDuration > 0.55f) Land();
        }
        else if (timer < DropDuration + HoldDuration)
        {
            if (!landed) Land();
            y = -TopMargin;
        }
        else if (timer < DropDuration + HoldDuration + RiseDuration)
        {
            float t = (timer - DropDuration - HoldDuration) / RiseDuration;
            y = Mathf.LerpUnclamped(-TopMargin, HiddenY(), EaseInBack(t));
            group.alpha = 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
        }
        else
        {
            timer = -1f;
            root.gameObject.SetActive(false);
            return;
        }

        root.anchoredPosition = new Vector2(0, Mathf.Round(y));
        UpdateTitle();
        UpdateShine();
    }

    void Land()
    {
        landed = true;
        landTime = timer;
        shine.gameObject.SetActive(true);
        SpawnSparkles();
    }

    // Lettres du titre : sautent une par une à l'arrivée, puis ondulent doucement ; blanc à l'impact puis doré
    void UpdateTitle()
    {
        float sinceLand = landed ? timer - landTime : -1f;
        title.color = sinceLand < 0f ? Color.white : Color.Lerp(Color.white, TitleColor, sinceLand / 0.3f);

        AnimateLetters(title, sinceLand);
        AnimateLetters(titleShadow, sinceLand);
    }

    void AnimateLetters(TextMeshProUGUI text, float sinceLand)
    {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible) continue;

            float offset = 0f;
            if (sinceLand >= 0f)
            {
                float hop = (sinceLand - i * HopStagger) / HopDuration;
                if (hop > 0f && hop < 1f) offset = Mathf.Sin(hop * Mathf.PI) * HopHeight;
                else if (hop >= 1f) offset = Mathf.Max(0f, Mathf.Sin(timer * 5f - i * 0.6f)) * IdleWaveHeight;
            }
            // Pas de demi-pixel : 1 unité du canvas = 1 pixel du jeu
            offset = Mathf.Round(offset);
            if (offset == 0f) continue;

            Vector3[] vertices = info.meshInfo[c.materialReferenceIndex].vertices;
            for (int v = 0; v < 4; v++) vertices[c.vertexIndex + v].y += offset;
        }
        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
    }

    void UpdateShine()
    {
        if (!shine.gameObject.activeSelf) return;
        float t = (timer - landTime) / ShineDuration;
        if (t >= 1f)
        {
            shine.gameObject.SetActive(false);
            return;
        }
        float width = root.sizeDelta.x - ShineInset * 2;
        shine.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(-12f, width + 12f, t * t * (3f - 2f * t))), 0);
    }

    // Paillettes de 2 px qui jaillissent des bords du bandeau et retombent
    void SpawnSparkles()
    {
        Vector2 size = root.sizeDelta;
        for (int i = 0; i < SparkleCount; i++)
        {
            RectTransform rt = NewRect("Sparkle", transform);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.one * (Random.value < 0.3f ? 3 : 2);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = SparkleColor;
            image.raycastTarget = false;

            // Moitié depuis les côtés, moitié depuis le bas
            float side = i % 2 == 0 ? -1f : 1f;
            Vector2 start, velocity;
            if (i < SparkleCount / 2)
            {
                start = new Vector2(side * size.x / 2f, -TopMargin - Random.Range(8f, size.y - 8f));
                velocity = new Vector2(side * Random.Range(40f, 110f), Random.Range(20f, 90f));
            }
            else
            {
                start = new Vector2(Random.Range(-0.45f, 0.45f) * size.x, -TopMargin - size.y);
                velocity = new Vector2(Random.Range(-50f, 50f), Random.Range(-20f, 40f));
            }

            var sparkle = new Sparkle { rect = rt, image = image, position = start, velocity = velocity, life = Random.Range(0.45f, 0.8f) };
            sparkle.rect.anchoredPosition = start;
            sparkles.Add(sparkle);
        }
    }

    void UpdateSparkles(float dt)
    {
        for (int i = sparkles.Count - 1; i >= 0; i--)
        {
            Sparkle s = sparkles[i];
            s.age += dt;
            if (s.age >= s.life)
            {
                Destroy(s.rect.gameObject);
                sparkles.RemoveAt(i);
                continue;
            }
            s.velocity.y -= 260f * dt;
            s.position += s.velocity * dt;
            s.rect.anchoredPosition = new Vector2(Mathf.Round(s.position.x), Mathf.Round(s.position.y));

            float t = s.age / s.life;
            Color c = Color.Lerp(Color.white, SparkleColor, t * 2f);
            // Scintille sur la fin
            c.a = t < 0.6f || Mathf.Repeat(s.age * 20f, 1f) < 0.5f ? 1f : 0f;
            s.image.color = c;
        }
    }

    static float EaseOutBack(float t)
    {
        const float c1 = 2.2f, c3 = c1 + 1f;
        t -= 1f;
        return 1f + c3 * t * t * t + c1 * t * t;
    }

    static float EaseInBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return c3 * t * t * t - c1 * t * t;
    }

    TextMeshProUGUI BuildText(string name, RectTransform parent, Color color, Vector2 offset, int size)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offset;
        rt.offsetMax = offset;

        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.raycastTarget = false;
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

    void OnDestroy()
    {
        if (current == this) current = null;
    }
}
