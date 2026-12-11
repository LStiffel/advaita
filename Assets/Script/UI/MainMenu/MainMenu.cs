using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu principal (scène MainMenu) : titre du jeu, puis Start / Continue / Settings / Quit.
// - Start : nouvelle partie, efface la sauvegarde et charge firstScene.
// - Continue : reprend au dernier checkpoint sauvegardé (SaveGame) ; grisé s'il n'y a pas de sauvegarde.
// - Settings : petite fenêtre Controls / Sound / Back ; les deux pages sont celles du menu pause (SettingsMenu).
// L'interface est construite par Tools → Main Menu → Build Main Menu Scene et se retouche ensuite dans l'Inspector.
public class MainMenu : MonoBehaviour
{
    // Zone en pixels du jeu qui doit tenir à l'écran (résolution de la Pixel Perfect Camera)
    static readonly Vector2 ReferenceSize = new Vector2(640, 384);

    [SerializeField] private string firstScene = "Advaita";
    [SerializeField] private CanvasScaler scaler;
    [SerializeField] private SettingsMenu settingsMenu;

    [Header("Menu principal")]
    [SerializeField] private RectTransform mainWindow;
    [SerializeField] private Button startButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Settings")]
    [SerializeField] private RectTransform settingsWindow;
    [SerializeField] private Button controlsButton;
    [SerializeField] private Button soundButton;
    [SerializeField] private Button backButton;

    [SerializeField, Range(0f, 1f)] private float disabledAlpha = 0.45f;

    private int settingsClosedFrame = -1;
    private bool loading;

    private void Awake()
    {
        // Le menu pause d'une partie quittée a pu laisser le temps arrêté
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Wire(startButton, StartNewGame);
        Wire(continueButton, ContinueGame);
        Wire(settingsButton, () => ShowSettings(true));
        Wire(quitButton, Quit);
#if UNITY_WEBGL && !UNITY_EDITOR
        // Pas de « quitter » dans un navigateur : le bouton ne ferait rien
        if (quitButton != null) quitButton.gameObject.SetActive(false);
#endif
        Wire(controlsButton, () => OpenSettingsPage(SettingsMenu.Page.Controls));
        Wire(soundButton, () => OpenSettingsPage(SettingsMenu.Page.Sound));
        Wire(backButton, () => ShowSettings(false));

        if (continueButton != null)
        {
            bool canContinue = SaveGame.HasSave && Application.CanStreamedLevelBeLoaded(SaveGame.SceneName);
            continueButton.interactable = canContinue;
            // Grisé par le CanvasGroup (planche et texte ensemble) plutôt que par la couleur du bouton
            var colors = continueButton.colors;
            colors.disabledColor = colors.normalColor;
            continueButton.colors = colors;
            var group = continueButton.GetComponent<CanvasGroup>();
            if (group == null) group = continueButton.gameObject.AddComponent<CanvasGroup>();
            group.alpha = canContinue ? 1f : disabledAlpha;
        }

        ShowSettings(false);
    }

    private void OnEnable()
    {
        if (settingsMenu != null) settingsMenu.Closed += OnSettingsClosed;
    }

    private void OnDisable()
    {
        if (settingsMenu != null) settingsMenu.Closed -= OnSettingsClosed;
    }

    private void Update()
    {
        ApplyScale();

        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        // Échap qui vient de refermer une page de SettingsMenu ne remonte pas jusqu'au menu principal
        if (SettingsMenu.IsOpen || Time.frameCount == settingsClosedFrame) return;
        if (settingsWindow.gameObject.activeSelf)
            ShowSettings(false);
    }

    // Plus grand facteur entier qui fait tenir l'écran du jeu : mêmes pixels qu'en partie
    private void ApplyScale()
    {
        float fit = Mathf.Min(Screen.width / ReferenceSize.x, Screen.height / ReferenceSize.y);
        scaler.scaleFactor = Mathf.Max(1f, Mathf.Floor(fit));
    }

    private void StartNewGame()
    {
        if (loading) return;
        SaveGame.Delete();
        RespawnPoint.Clear();
        GameProgress.Clear();
        Load(firstScene);
    }

    private void ContinueGame()
    {
        if (loading || !SaveGame.Load()) return;
        Load(SaveGame.SceneName);
    }

    private void Load(string sceneName)
    {
        loading = true;
        SceneManager.LoadScene(sceneName);
    }

    private void ShowSettings(bool show)
    {
        mainWindow.gameObject.SetActive(!show);
        settingsWindow.gameObject.SetActive(show);
    }

    // Les pages du menu pause s'affichent par-dessus : la fenêtre Settings est cachée en attendant
    private void OpenSettingsPage(SettingsMenu.Page page)
    {
        if (settingsMenu == null) return;
        settingsWindow.gameObject.SetActive(false);
        settingsMenu.OpenPage(page);
    }

    private void OnSettingsClosed()
    {
        settingsClosedFrame = Time.frameCount;
        ShowSettings(true);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void Wire(Button button, Action onClick)
    {
        if (button == null) return;
        button.onClick.AddListener(() => onClick());
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        });
    }
}
