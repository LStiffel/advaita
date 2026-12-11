using System.Collections;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Panneau d'information : affiche une bulle de texte au-dessus du panneau
// quand le joueur s'approche, et la cache quand il s'éloigne.
// Une ligne vide dans le message crée une nouvelle page ; le joueur tourne les pages avec BasicAction.
// Les balises {Action} du message (ex. "Saute avec {Jump}") affichent la touche choisie par le joueur.
// La hiérarchie de la bulle est construite par Tools → Signs → Build Sign Bubble.
[RequireComponent(typeof(Collider2D))]
public class SignPost : MonoBehaviour
{
    [Tooltip("Une ligne vide = nouvelle page.")]
    [TextArea(2, 8)] public string message = "Texte du panneau";

    [SerializeField] private CanvasGroup bubble;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TextMeshProUGUI pageHint;
    [SerializeField] private float maxWidth = 200f;       // en pixels du jeu, bordures comprises
    [SerializeField] private float minWidth = 48f;
    [SerializeField] private int pageHintSpace = 10;     // marge du bas ajoutée pour "[E] 1/3 >"
    [SerializeField] private Color pageKeyColor = new Color32(243, 233, 210, 255);
    [SerializeField] private float fadeDuration = 0.15f;
    [SerializeField] private float riseDistance = 0.125f; // 4 pixels à 32 PPU

    private static readonly Regex PageBreak = new Regex(@"\r?\n[ \t]*\r?\n\s*");

    private string[] pages;
    private int currentPage;
    private RectTransform panel;
    private VerticalLayoutGroup panelLayout;
    private int basePaddingBottom;

    private Vector3 bubbleRestPosition;
    private Coroutine fadeRoutine;
    private int playerCollidersInside;
    private InputAction advanceAction;

    private void Awake()
    {
        pages = PageBreak.Split(message.Trim());

        panel = (RectTransform)label.rectTransform.parent;
        panelLayout = panel.GetComponent<VerticalLayoutGroup>();
        basePaddingBottom = panelLayout.padding.bottom;

        bubbleRestPosition = bubble.transform.localPosition;
        bubble.alpha = 0f;
        bubble.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        ControlSettings.BindingsChanged += OnBindingsChanged;
    }

    private void OnDisable()
    {
        ControlSettings.BindingsChanged -= OnBindingsChanged;
        SetAdvanceAction(null);
        playerCollidersInside = 0;
    }

    // Touches changées dans le menu des paramètres : la bulle affichée se met à jour
    private void OnBindingsChanged()
    {
        if (playerCollidersInside > 0)
            ShowPage(currentPage);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerCollidersInside++;
        if (playerCollidersInside == 1)
        {
            var playerInput = other.GetComponentInParent<PlayerInput>();
            if (playerInput != null)
                ControlSettings.Register(playerInput.actions);
            SetAdvanceAction(playerInput != null ? playerInput.actions["BasicAction"] : null);

            ShowPage(0);
            Fade(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        playerCollidersInside = Mathf.Max(0, playerCollidersInside - 1);
        if (playerCollidersInside == 0)
        {
            SetAdvanceAction(null);
            Fade(false);
        }
    }

    private void SetAdvanceAction(InputAction action)
    {
        if (advanceAction != null)
            advanceAction.performed -= OnAdvance;

        advanceAction = action;

        if (advanceAction != null)
            advanceAction.performed += OnAdvance;
    }

    private void OnAdvance(InputAction.CallbackContext ctx)
    {
        if (pages.Length > 1)
            ShowPage((currentPage + 1) % pages.Length);
    }

    private void ShowPage(int index)
    {
        currentPage = index;
        string text = ControlSettings.Format(pages[index]);
        label.text = text;

        bool hasPages = pages.Length > 1;
        pageHint.gameObject.SetActive(hasPages);
        if (hasPages)
        {
            // Affiche la touche réellement associée à BasicAction (E par défaut)
            string key = ControlSettings.GetKeyName(advanceAction, "E");
            string keyColor = ColorUtility.ToHtmlStringRGB(pageKeyColor);
            pageHint.text = $"<color=#{keyColor}>[{key}]</color> {index + 1}/{pages.Length} >";
        }
        panelLayout.padding.bottom = basePaddingBottom + (hasPages ? pageHintSpace : 0);

        // La bulle épouse le texte en largeur jusqu'à maxWidth, puis le texte passe à la ligne.
        // Largeur paire pour rester alignée sur la grille de pixels (pivot au centre).
        int horizontalPadding = panelLayout.padding.horizontal;
        float textWidth = label.GetPreferredValues(text).x;
        float width = Mathf.Clamp(textWidth + horizontalPadding, minWidth, maxWidth);
        if (hasPages)
            width = Mathf.Max(width, pageHint.GetPreferredValues(pageHint.text).x + horizontalPadding);
        width = Mathf.Ceil(width / 2f) * 2f;

        panel.sizeDelta = new Vector2(width, panel.sizeDelta.y);
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
    }

    private void Fade(bool show)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = null;

        // Le panneau peut être désactivé pendant que le joueur est dedans (OnTriggerExit2D est
        // alors appelé sur un objet inactif) : pas de coroutine possible, on applique l'état final
        if (!isActiveAndEnabled)
        {
            bubble.alpha = show ? 1f : 0f;
            bubble.transform.localPosition = bubbleRestPosition;
            bubble.gameObject.SetActive(show);
            return;
        }

        fadeRoutine = StartCoroutine(FadeRoutine(show));
    }

    private IEnumerator FadeRoutine(bool show)
    {
        bubble.gameObject.SetActive(true);

        float targetAlpha = show ? 1f : 0f;
        Vector3 hiddenPosition = bubbleRestPosition - Vector3.up * riseDistance;

        // L'alpha avance à vitesse constante (reprend là où l'animation précédente s'est arrêtée),
        // la position suit une courbe ease-out pour un petit effet de "pop"
        while (!Mathf.Approximately(bubble.alpha, targetAlpha))
        {
            bubble.alpha = Mathf.MoveTowards(bubble.alpha, targetAlpha, Time.deltaTime / fadeDuration);
            float eased = 1f - (1f - bubble.alpha) * (1f - bubble.alpha);
            bubble.transform.localPosition = Vector3.Lerp(hiddenPosition, bubbleRestPosition, eased);
            yield return null;
        }

        bubble.alpha = targetAlpha;
        bubble.transform.localPosition = show ? bubbleRestPosition : hiddenPosition;

        if (!show)
            bubble.gameObject.SetActive(false);

        fadeRoutine = null;
    }
}
