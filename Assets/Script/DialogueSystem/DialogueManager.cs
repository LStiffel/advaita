using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public GameObject dialoguePanel;
    public TextMeshProUGUI dialogueText;
    public GameObject choiceContainer;
    public TextMeshProUGUI[] choiceTexts;

    [Header("Personnage (construit par Tools/Dialogue/Build Dialogue UI)")]
    public GameObject portraitFrame;          // caché quand la ligne n'a pas de portrait
    public Image portraitImage;
    public GameObject namePlate;              // caché quand la ligne n'a pas de nom
    public HudLabel speakerNameLabel;
    public RectTransform textArea;            // élargi vers la gauche quand il n'y a pas de portrait
    public float textAreaLeftWithoutPortrait = 19f;

    [Header("Texte lettre par lettre")]
    public TextMeshProUGUI dialogueTextShadow;
    public float charactersPerSecond = 40f;
    public float punctuationPause = 0.12f;   // petite pause après . , ! ? : ;
    public GameObject continueIndicator;      // flèche affichée quand la ligne est entièrement écrite

    [Header("Son de frappe")]
    public AudioSource typingAudio;
    public AudioClip typingSound;             // remplacé par DialogueData.typingSound s'il est rempli
    [Range(0f, 1f)] public float typingVolume = 0.5f;
    public int lettersPerSound = 2;           // un son toutes les N lettres, sinon ça crépite
    public Vector2 typingPitchRange = new Vector2(0.95f, 1.05f);

    [Header("Choix")]
    public TextMeshProUGUI[] choiceShadows;
    public Color choiceColor = Color.white;
    public Color selectedChoiceColor = Color.yellow;

    private DialogueData currentDialogue;
    private int currentLineIndex = 0;
    private int currentChoiceIndex = 0;

    private InputAction navigateAction;
    private InputAction interactAction;

    private bool isInChoice = false;
    public ZoneManager zoneManager;

    private Coroutine typingRoutine;
    private bool isTyping;
    private int lineStartFrame = -1;        // la touche qui affiche une ligne ne doit pas la sauter aussitôt
    private int skipFrame = -1;             // la touche qui termine le texte ne doit pas aussi passer à la suite
    private float textAreaLeftWithPortrait;
    private Vector2 indicatorPosition;
    private int lettersSinceSound;

    private void Awake()
    {
        if (textArea != null)
            textAreaLeftWithPortrait = textArea.offsetMin.x;
        if (continueIndicator != null)
            indicatorPosition = ((RectTransform)continueIndicator.transform).anchoredPosition;
        if (typingAudio == null)
            typingAudio = GetComponent<AudioSource>();
        if (typingAudio == null)
        {
            typingAudio = gameObject.AddComponent<AudioSource>();
            typingAudio.playOnAwake = false;
        }
    }

    public void StartDialogue(DialogueData data, InputActionAsset inputActions)
    {

        currentDialogue = data;
        currentLineIndex = 0;
        dialoguePanel.SetActive(true);
        ShowLine();

        // Setup input
        var map = inputActions.FindActionMap("Player");
        navigateAction = map["Move"];
        interactAction = map["BasicAction"];

        navigateAction.performed += OnNavigate;
        interactAction.performed += OnInteract;

        navigateAction.Enable();
        interactAction.Enable();
    }

    private void EndDialogue()
    {
        StopTyping();
        dialoguePanel.SetActive(false);
        currentDialogue = null;
        currentLineIndex = 0;
        currentChoiceIndex = 0;
        isInChoice = false;

        if (navigateAction != null)
            navigateAction.performed -= OnNavigate;

        if (interactAction != null)
            interactAction.performed -= OnInteract;

        // Don't Disable() these: they're the player's own actions (Move/BasicAction),
        // disabling them would leave the player unable to move after the dialogue.
    }

    private void ShowLine()
    {
        var line = currentDialogue.lines[currentLineIndex];
        ShowSpeaker(line);
        SetDialogueText(ControlSettings.Format(line.text)); // balises {Action} → touche du joueur
        dialogueText.enabled = true;
        if (dialogueTextShadow != null) dialogueTextShadow.enabled = true;
        choiceContainer.SetActive(false);
        isInChoice = false;

        StopTyping();
        lineStartFrame = Time.frameCount;
        typingRoutine = StartCoroutine(TypeLine());
    }

    private void ShowSpeaker(DialogueLine line)
    {
        string speaker = string.IsNullOrEmpty(line.speakerName) ? currentDialogue.speakerName : line.speakerName;
        Sprite portrait = line.portrait != null ? line.portrait : currentDialogue.portrait;

        if (namePlate != null)
            namePlate.SetActive(!string.IsNullOrEmpty(speaker));
        if (speakerNameLabel != null && !string.IsNullOrEmpty(speaker))
            speakerNameLabel.SetText(speaker);

        bool hasPortrait = portrait != null;
        if (portraitFrame != null)
            portraitFrame.SetActive(hasPortrait);
        if (portraitImage != null)
            portraitImage.sprite = portrait;
        if (textArea != null)
        {
            float left = hasPortrait ? textAreaLeftWithPortrait : textAreaLeftWithoutPortrait;
            textArea.offsetMin = new Vector2(left, textArea.offsetMin.y);
        }
    }

    private void SetDialogueText(string text)
    {
        dialogueText.text = text;
        if (dialogueTextShadow != null)
        {
            dialogueTextShadow.text = text;
            dialogueTextShadow.overrideColorTags = true;   // l'ombre reste sombre même avec des <color>
        }
    }

    private IEnumerator TypeLine()
    {
        isTyping = true;
        SetContinueIndicator(false);
        SetVisibleCharacters(0);

        // characterCount ignore les balises riches : on compte les lettres réellement affichées
        dialogueText.ForceMeshUpdate();
        TMP_TextInfo info = dialogueText.textInfo;
        int total = info.characterCount;

        int visible = 0;
        float budget = 0f;
        lettersSinceSound = lettersPerSound;   // la première lettre fait toujours un son
        while (visible < total)
        {
            budget += Time.unscaledDeltaTime * charactersPerSecond;
            while (budget >= 1f && visible < total)
            {
                char c = info.characterInfo[visible].character;
                visible++;
                budget -= 1f;
                PlayTypingSound(c);
                if (IsPausePunctuation(c) && visible < total)
                {
                    budget -= punctuationPause * charactersPerSecond;
                    break;
                }
            }
            SetVisibleCharacters(visible);
            yield return null;
        }

        CompleteLine();
    }

    private void PlayTypingSound(char c)
    {
        AudioClip clip = currentDialogue.typingSound != null ? currentDialogue.typingSound : typingSound;
        if (clip == null || typingAudio == null || char.IsWhiteSpace(c)) return;

        lettersSinceSound++;
        if (lettersSinceSound < Mathf.Max(1, lettersPerSound)) return;
        lettersSinceSound = 0;

        typingAudio.pitch = Random.Range(typingPitchRange.x, typingPitchRange.y);
        typingAudio.PlayOneShot(clip, typingVolume * SoundSettings.Get(SoundChannel.Effects));
    }

    private static bool IsPausePunctuation(char c)
    {
        return c == '.' || c == ',' || c == '!' || c == '?' || c == ':' || c == ';';
    }

    private void SetVisibleCharacters(int count)
    {
        dialogueText.maxVisibleCharacters = count;
        if (dialogueTextShadow != null)
            dialogueTextShadow.maxVisibleCharacters = count;
    }

    // Affiche toute la phrase d'un coup
    private void CompleteLine()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
        SetVisibleCharacters(99999);   // valeur par défaut de TMP : tout est visible
        isTyping = false;
        SetContinueIndicator(true);
    }

    private void StopTyping()
    {
        if (typingRoutine != null)
        {
            StopCoroutine(typingRoutine);
            typingRoutine = null;
        }
        isTyping = false;
        SetContinueIndicator(false);
    }

    private void SkipTyping()
    {
        CompleteLine();
        skipFrame = Time.frameCount;
    }

    private void Update()
    {
        if (isTyping && Time.frameCount != lineStartFrame && AnyButtonPressedThisFrame())
            SkipTyping();

        // Flèche qui sautille d'un pixel
        if (continueIndicator != null && continueIndicator.activeSelf)
        {
            float bob = Mathf.Repeat(Time.unscaledTime * 2f, 1f) < 0.5f ? 0f : -1f;
            ((RectTransform)continueIndicator.transform).anchoredPosition = indicatorPosition + new Vector2(0, bob);
        }
    }

    private static bool AnyButtonPressedThisFrame()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            return true;

        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            foreach (var control in gamepad.allControls)
            {
                if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame)
                    return true;
            }
        }
        return false;
    }

    private void SetContinueIndicator(bool visible)
    {
        if (continueIndicator != null)
            continueIndicator.SetActive(visible);
    }

    private void OnNavigate(InputAction.CallbackContext ctx)
    {
        if (!isInChoice) return;
        float value = ctx.ReadValue<Vector2>().y;

        if (value > 0) currentChoiceIndex = Mathf.Max(currentChoiceIndex - 1, 0);
        if (value < 0) currentChoiceIndex = Mathf.Min(currentChoiceIndex + 1, currentDialogue.lines[currentLineIndex].choices.Length - 1);

        HighlightChoice();
    }

    private void HighlightChoice()
    {
        var choices = currentDialogue.lines[currentLineIndex].choices;
        for (int i = 0; i < choiceTexts.Length; i++)
        {
            bool selected = i == currentChoiceIndex;
            choiceTexts[i].color = selected ? selectedChoiceColor : choiceColor;

            string text = i < choices.Length ? (selected ? "> " : "  ") + ControlSettings.Format(choices[i].choiceText) : "";
            choiceTexts[i].text = text;
            if (choiceShadows != null && i < choiceShadows.Length && choiceShadows[i] != null)
                choiceShadows[i].text = text;
        }
    }

    private void OnInteract(InputAction.CallbackContext ctx)
    {
        // Pendant l'écriture, la touche d'action affiche toute la phrase au lieu de passer à la suite
        if (isTyping)
        {
            SkipTyping();
            return;
        }
        if (skipFrame == Time.frameCount || lineStartFrame == Time.frameCount)
            return;

        if (isInChoice)
        {
            var choice = currentDialogue.lines[currentLineIndex].choices[currentChoiceIndex];

            // Déclenche les actions associées au choix
            if (choice.hasEvent)
                zoneManager.DoAction(choice.onChooseEvent);
            // Fin ou continuation
                if (choice.endsDialogue || choice.nextLineIndex == -1)
                {
                    EndDialogue();
                    return;
                }

            currentLineIndex = choice.nextLineIndex;
            ShowLine();
            isInChoice = false;
            choiceContainer.SetActive(false);
            return;
        }

        var line = currentDialogue.lines[currentLineIndex];

        if (line.hasEvent)
            zoneManager.DoAction(line.afterLineEvent);

        if (line.hasChoices)
        {
            isInChoice = true;
            currentChoiceIndex = 0;
            dialogueText.enabled = false;
            if (dialogueTextShadow != null) dialogueTextShadow.enabled = false;
            SetContinueIndicator(false);
            choiceContainer.SetActive(true);

            HighlightChoice();
        }
        else
        {
            currentLineIndex++;
            if (currentLineIndex < currentDialogue.lines.Length && !currentDialogue.lines[currentLineIndex - 1].endsDialogue)
            {
                ShowLine();
            }
            else
            {
                EndDialogue();
            }
        }
    }
    public bool IsDialogueRunning()
    {
        return currentDialogue != null;
    }
}
