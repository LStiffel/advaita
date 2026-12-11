using TMPro;
using UnityEngine;

// Texte du HUD avec ombre portée d'un pixel (police bitmap : pas d'underlay TMP possible).
// Centré : la position est arrondie au pixel du jeu pour que les glyphes restent nets.
public class HudLabel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private TextMeshProUGUI shadow;
    [SerializeField] private bool centered;

    // Les libellés fixes (titres, en-têtes) ne passent jamais par SetText : on les centre au premier affichage,
    // la mesure faite par les outils éditeur est fausse quand le panneau était inactif
    void Start()
    {
        if (centered)
            Center();
    }

    public void SetText(string text)
    {
        label.text = text;
        shadow.text = text;
        shadow.overrideColorTags = true;   // l'ombre reste sombre même si le texte contient des <color>

        if (centered)
            Center();
    }

    // Taille du texte affiché (plusieurs lignes comprises), sans l'ombre
    public Vector2 PreferredSize => label.GetPreferredValues(label.text);

    void Center()
    {
        var rt = (RectTransform)transform;
        float parentWidth = ((RectTransform)rt.parent).rect.width;
        float textWidth = Mathf.Ceil(label.GetPreferredValues(label.text).x);
        rt.anchoredPosition = new Vector2(Mathf.Round((parentWidth - textWidth) / 2f), rt.anchoredPosition.y);
    }
}
