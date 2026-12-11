using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "Dialogue", menuName = "Dialogue System/New Dialogue")]
public class DialogueData : ScriptableObject
{
    [Header("Personnage qui parle (par défaut pour toutes les lignes)")]
    public string speakerName;
    public Sprite portrait;
    [Tooltip("Vide = son de frappe du DialogueManager")] public AudioClip typingSound;

    public DialogueLine[] lines;
}

[System.Serializable]
public class DialogueLine
{
    [Tooltip("Vide = nom du dialogue")] public string speakerName;
    [Tooltip("Vide = portrait du dialogue")] public Sprite portrait;
    [TextArea] public string text;
    public bool hasChoices;
    public bool endsDialogue;
    public DialogueChoice[] choices;
    public bool hasEvent;
    public string afterLineEvent;
}

[System.Serializable]
public class DialogueChoice
{
    public string choiceText;
    public int nextLineIndex = -1; // -1 signifie fin du dialogue
    public bool endsDialogue = false;
    public bool hasEvent;
    public string onChooseEvent;  // Actions à déclencher quand ce choix est sélectionné
}