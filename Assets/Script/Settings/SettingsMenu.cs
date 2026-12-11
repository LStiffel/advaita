using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine.UI;

// Menu pause, ouvert/fermé avec Échap : met le jeu (et le son) en pause, puis mène à deux pages de paramètres.
// - Controls : cliquer sur une touche puis appuyer sur la nouvelle (Échap annule). Les touches sont sauvegardées
//   (ControlSettings) et tous les textes qui les affichent (panneaux, étiquettes "E - talk", balises {Action}) suivent.
// - Sound : volumes Master / Music / Effects (SoundSettings), sauvegardés eux aussi.
// Échap sur une page de paramètres revient au menu pause ; Échap sur le menu pause reprend la partie.
// L'interface est un vrai objet de la scène (SettingsCanvas, enfant de ce composant), construite par
// Tools → Settings → Build Settings Menu : elle se retouche ensuite dans l'Inspector comme le reste de l'UI.
// Sans menu pause (pauseMenuEnabled décoché, menu principal) : Échap n'ouvre rien, les pages s'ouvrent avec OpenPage
// et Back / Échap les referment.
[DefaultExecutionOrder(-100)] // charge les touches sauvegardées avant que les autres scripts ne lisent les actions
public class SettingsMenu : MonoBehaviour
{
    const int ScreenMargin = 16;   // pixels du jeu laissés autour de la fenêtre

    [Serializable]
    public class RebindEntry
    {
        public string label;
        public string action;          // "Action" ou "Map/Action"
        public string compositePart;   // pour Move : up / down / left / right ; vide sinon
        public Button button;          // rempli par l'outil éditeur
        public HudLabel key;
    }

    [Serializable]
    public class VolumeEntry
    {
        public string label;
        public SoundChannel channel;
        public Slider slider;          // rempli par l'outil éditeur, de 0 à 100
        public HudLabel value;
    }

    public enum Page { Pause, Controls, Sound }

    public static bool IsOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => IsOpen = false;

    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private GameObject root;          // SettingsCanvas
    [SerializeField] private CanvasScaler scaler;
    [Tooltip("Décoché dans le menu principal : Échap n'ouvre pas le menu pause, Back referme la page")]
    [SerializeField] private bool pauseMenuEnabled = true;

    [Header("Menu pause")]
    [SerializeField] private RectTransform pauseWindow;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button soundButton;
    [SerializeField] private Button mainMenuButton;    // Tools → Settings → Add Main Menu Button
    [SerializeField] private Button quitButton;
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Controls")]
    [FormerlySerializedAs("window")]
    [SerializeField] private RectTransform controlsWindow;
    [SerializeField] private HudLabel hint;
    [SerializeField] private Button resetButton;
    [FormerlySerializedAs("backButton")]
    [SerializeField] private Button controlsBackButton;

    [Header("Sound")]
    [SerializeField] private RectTransform soundWindow;
    [SerializeField] private Button soundBackButton;

    [SerializeField] private List<RebindEntry> entries = new()
    {
        new RebindEntry { label = "Move left", action = "Player/Move", compositePart = "left" },
        new RebindEntry { label = "Move right", action = "Player/Move", compositePart = "right" },
        new RebindEntry { label = "Up", action = "Player/Move", compositePart = "up" },
        new RebindEntry { label = "Down", action = "Player/Move", compositePart = "down" },
        new RebindEntry { label = "Jump", action = "Player/Jump" },
        new RebindEntry { label = "Interact", action = "Player/BasicAction" },
        new RebindEntry { label = "Sword attack", action = "Player/SwordAttack" },
        new RebindEntry { label = "Slash attack", action = "Player/SlashAttack" },
        new RebindEntry { label = "Spear dash", action = "Player/SpearDash" },
        new RebindEntry { label = "Block", action = "Player/Block" },
        new RebindEntry { label = "Parry", action = "Player/Parry" },
        new RebindEntry { label = "Health potion", action = "Player/UseHealthPotion" },
    };

    [SerializeField] private List<VolumeEntry> volumes = new()
    {
        new VolumeEntry { label = "Master", channel = SoundChannel.Master },
        new VolumeEntry { label = "Music", channel = SoundChannel.Music },
        new VolumeEntry { label = "Effects", channel = SoundChannel.Effects },
    };

    // L'outil éditeur y range les boutons et curseurs qu'il construit
    public List<RebindEntry> Entries => entries;
    public List<VolumeEntry> Volumes => volumes;

    public Page CurrentPage { get; private set; }

    // Appelé à chaque fermeture du menu
    public event Action Closed;

    private class Row
    {
        public InputAction action;
        public int bindingIndex;
        public HudLabel keyLabel;
    }

    private readonly List<Row> rows = new();
    private readonly List<InputAction> pausedActions = new();
    private InputActionRebindingExtensions.RebindingOperation rebindOperation;
    private Row rebindingRow;
    private int rebindEndFrame = -1;
    private float previousTimeScale = 1f;
    private bool previousAudioPause;

    private void Awake()
    {
        ControlSettings.Register(inputActions);

        if (root == null || pauseWindow == null || controlsWindow == null || soundWindow == null)
        {
            Debug.LogError("SettingsMenu : interface absente ou ancienne, lancer Tools → Settings → Build Settings Menu.", this);
            enabled = false;
            return;
        }

        foreach (var entry in entries)
            rows.Add(CreateRow(entry));
        foreach (var volume in volumes)
            WireVolume(volume);

        Wire(resumeButton, Close);
        Wire(controlsButton, () => ShowPage(Page.Controls));
        Wire(soundButton, () => ShowPage(Page.Sound));
        Wire(mainMenuButton, ReturnToMainMenu);
        Wire(quitButton, Quit);
#if UNITY_WEBGL && !UNITY_EDITOR
        // Pas de « quitter » dans un navigateur : le bouton ne ferait rien
        if (quitButton != null) quitButton.gameObject.SetActive(false);
#endif
        Wire(resetButton, ResetToDefaults);
        Wire(controlsBackButton, Back);
        Wire(soundBackButton, Back);
        root.SetActive(false);
    }

    private void OnEnable()
    {
        ControlSettings.BindingsChanged += RefreshKeys;
        SoundSettings.VolumesChanged += RefreshVolumes;
    }

    private void OnDisable()
    {
        ControlSettings.BindingsChanged -= RefreshKeys;
        SoundSettings.VolumesChanged -= RefreshVolumes;
        if (IsOpen)
            Close();
    }

    private void Update()
    {
        if (root.activeSelf)
            ApplyScale();

        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        // Échap pendant une réassignation l'annule seulement
        if (rebindOperation != null || Time.frameCount == rebindEndFrame) return;

        if (!IsOpen)
        {
            if (pauseMenuEnabled && Time.timeScale > 0f) // pas par-dessus l'inventaire ou un coffre (déjà en pause)
                Open();
        }
        else if (CurrentPage == Page.Pause)
            Close();
        else
            Back();
    }

    // Ouvre directement une page de paramètres (menu principal)
    public void OpenPage(Page page)
    {
        Open();
        ShowPage(page);
    }

    // Retour d'une page de paramètres : au menu pause, ou fermeture s'il n'y en a pas
    private void Back()
    {
        if (pauseMenuEnabled)
            ShowPage(Page.Pause);
        else
            Close();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        previousAudioPause = AudioListener.pause;
        AudioListener.pause = true;

        // Bloque le gameplay ; les actions doivent de toute façon être désactivées pour être réassignées
        pausedActions.Clear();
        var asset = ControlSettings.Asset;
        if (asset != null)
        {
            foreach (var action in asset)
            {
                if (!action.enabled) continue;
                pausedActions.Add(action);
                action.Disable();
            }
        }

        EnsureEventSystem();
        ApplyScale();
        root.SetActive(true);
        ShowPage(Page.Pause);
    }

    public void ShowPage(Page page)
    {
        if (!IsOpen) return;
        if (page != Page.Controls)
            CancelRebind();

        CurrentPage = page;
        pauseWindow.gameObject.SetActive(page == Page.Pause);
        controlsWindow.gameObject.SetActive(page == Page.Controls);
        soundWindow.gameObject.SetActive(page == Page.Sound);

        // Après l'activation : TMP ne mesure pas le texte dans une hiérarchie inactive
        if (page == Page.Controls)
            RefreshKeys();
        else if (page == Page.Sound)
            RefreshVolumes();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    // Plus grand facteur entier qui fait tenir la plus grande fenêtre à l'écran : pixels nets, boutons aussi gros
    // que possible, et la même taille d'une page à l'autre
    private void ApplyScale()
    {
        Vector2 largest = Vector2.Max(pauseWindow.rect.size, Vector2.Max(controlsWindow.rect.size, soundWindow.rect.size));
        Vector2 size = largest + 2f * ScreenMargin * Vector2.one;
        float fit = Mathf.Min(Screen.width / size.x, Screen.height / size.y);
        scaler.scaleFactor = Mathf.Max(1f, Mathf.Floor(fit));
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;

        CancelRebind();
        root.SetActive(false);
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;

        foreach (var action in pausedActions)
            action.Enable();
        pausedActions.Clear();

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        Closed?.Invoke();
    }

    // Continue ramène au dernier checkpoint avec l'inventaire et l'état du monde actuels (SaveGame)
    private void ReturnToMainMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuScene))
        {
            Debug.LogError($"SettingsMenu : scène \"{mainMenuScene}\" absente des Build Settings (Tools → Main Menu → Build Main Menu Scene).");
            return;
        }
        SaveGame.Save();
        Close();   // remet le temps et le son
        SceneManager.LoadScene(mainMenuScene);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- Volumes ----------

    private static void WireVolume(VolumeEntry entry)
    {
        if (entry.slider == null || entry.value == null)
        {
            Debug.LogWarning($"SettingsMenu : curseur de \"{entry.label}\" absent, relancer Tools → Settings → Build Settings Menu.");
            return;
        }
        entry.slider.onValueChanged.AddListener(v => SoundSettings.Set(entry.channel, v / 100f));
    }

    private void RefreshVolumes()
    {
        if (root == null || !soundWindow.gameObject.activeInHierarchy) return;

        foreach (var entry in volumes)
        {
            if (entry.slider == null || entry.value == null) continue;
            int percent = Mathf.RoundToInt(SoundSettings.Get(entry.channel) * 100f);
            entry.slider.SetValueWithoutNotify(percent);
            entry.value.SetText(percent + "%");
        }
    }

    // ---------- Réassignation ----------

    private void StartRebind(Row row)
    {
        CancelRebind();
        if (row.action == null || row.bindingIndex < 0) return;

        rebindingRow = row;
        row.keyLabel.SetText("...");
        hint.SetText("Press a key     Esc: cancel");

        if (row.action.enabled)
            row.action.Disable();

        rebindOperation = row.action.PerformInteractiveRebinding(row.bindingIndex)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsExcluding("<Keyboard>/anyKey")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnApplyBinding((op, path) => ControlSettings.ApplyOverride(row.action, row.bindingIndex, path))
            .OnComplete(op => EndRebind())
            .OnCancel(op => EndRebind())
            .Start();
    }

    private void CancelRebind()
    {
        rebindOperation?.Cancel();
    }

    private void EndRebind()
    {
        rebindOperation?.Dispose();
        rebindOperation = null;
        rebindingRow = null;
        rebindEndFrame = Time.frameCount;
        RefreshKeys();
    }

    private void ResetToDefaults()
    {
        CancelRebind();
        ControlSettings.ResetToDefaults();
    }

    private void RefreshKeys()
    {
        if (root == null || !controlsWindow.gameObject.activeInHierarchy) return;

        foreach (var row in rows)
        {
            if (row == rebindingRow || row.keyLabel == null) continue;
            row.keyLabel.SetText(row.action != null && row.bindingIndex >= 0
                ? ShortKeyName(ControlSettings.GetBindingName(row.action, row.bindingIndex))
                : "-");
        }

        if (rebindOperation == null)
            hint.SetText("Click a key to change it     Esc: back");
    }

    // Les noms longs débordent de la case : "NUMPAD ENTER" → "NUM ENTER" (le reste du jeu garde le nom complet)
    private static string ShortKeyName(string key) => key.Replace("NUMPAD ", "NUM ");

    // ---------- Liaison avec l'interface de la scène ----------

    private Row CreateRow(RebindEntry entry)
    {
        var row = new Row { action = ControlSettings.FindAction(entry.action), keyLabel = entry.key };
        if (row.action != null)
            row.bindingIndex = ControlSettings.FindKeyboardBinding(row.action, entry.compositePart);
        else
        {
            row.bindingIndex = -1;
            Debug.LogWarning($"SettingsMenu : action \"{entry.action}\" introuvable.");
        }

        if (entry.button == null || entry.key == null)
            Debug.LogWarning($"SettingsMenu : bouton de \"{entry.label}\" absent, relancer Tools → Settings → Build Settings Menu.");
        else
            Wire(entry.button, () => StartRebind(row));
        return row;
    }

    private static void Wire(Button button, Action onClick)
    {
        if (button == null) return;
        button.onClick.AddListener(() => onClick());
        // Le bouton ne garde pas le focus : Espace/Entrée ne relancent pas une réassignation
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        });
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

#if UNITY_EDITOR
    // Ajout manuel du composant : asset d'input du joueur
    private void Reset()
    {
        inputActions = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputAsset/PlayerInputActions.inputactions");
    }
#endif
}
