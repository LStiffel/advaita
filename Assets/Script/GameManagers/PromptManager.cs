using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

public class PromptManager : MonoBehaviour
{
    [System.Serializable]
    public class Prompt
    {
        public string actionName;      // Nom de l'action dans l'InputActionAsset
        public string messagePrefix;   // Message avant la touche, ex: "Appuyez sur" (ou avec balises : "Appuyez sur {Jump}")
    }

    public InputActionAsset inputActions;
    public TextMeshProUGUI promptText;  // UI Text ou TMP_Text
    public GameObject promptPanel;
    public float displayDuration = 3f;

    private Coroutine currentPromptCoroutine;

    public void ShowPrompt(Prompt prompt)
    {
        if (currentPromptCoroutine != null)
            StopCoroutine(currentPromptCoroutine);

        currentPromptCoroutine = StartCoroutine(ShowPromptRoutine(prompt));
    }

    private IEnumerator ShowPromptRoutine(Prompt prompt)
    {
        // Avec des balises {Action} dans le message, elles sont remplacées ; sinon la touche est ajoutée à la fin
        string text = ControlSettings.Format(prompt.messagePrefix);
        if (text == prompt.messagePrefix && !string.IsNullOrEmpty(prompt.actionName))
            text = $"{prompt.messagePrefix} {GetBindingDisplayName(prompt.actionName)}";
        promptText.text = text;
        promptPanel.SetActive(true);

        yield return new WaitForSeconds(displayDuration);

        promptPanel.SetActive(false);
        currentPromptCoroutine = null;
    }

    private string GetBindingDisplayName(string actionName)
    {
        ControlSettings.Register(inputActions);
        var action = ControlSettings.FindAction(actionName);
        if (action == null)
        {
            Debug.LogWarning($"Action {actionName} non trouvée !");
            return "[Inconnu]";
        }

        return ControlSettings.GetKeyName(action);
    }
}
