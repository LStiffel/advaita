using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Touches personnalisées du joueur : sauvegarde/chargement des réassignations (PlayerPrefs),
// nom de la touche associée à une action, et remplacement des balises {Action} dans les textes.
// Exemple : "Appuie sur {Jump} pour sauter" → "Appuie sur SPACE pour sauter" (ou la touche choisie).
// Les balises acceptent "Action" ou "Map/Action" (ex. {BasicAction}, {UI/BasicAction}).
// Les textes TextMeshPro de la scène qui contiennent des balises sont mis à jour automatiquement.
public static class ControlSettings
{
    const string PrefsKey = "controls.bindingOverrides";
    const string KeyboardPrefix = "<Keyboard>";

    static readonly Regex Token = new Regex(@"\{(\w+(?:/\w+)?)\}");
    static readonly string[] CompositePartOrder = { "up", "left", "down", "right" };

    // En solo, PlayerInput utilise directement l'asset du projet : en général il n'y en a qu'un
    static readonly List<InputActionAsset> assets = new();
    static readonly Dictionary<TMP_Text, (string template, string shown)> sceneTexts = new();

    // Appelé après chaque changement de touche (et après une remise à zéro)
    public static event Action BindingsChanged;

    // Sans domain reload (Enter Play Mode Options), les statiques survivent d'une partie à l'autre
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        assets.Clear();
        sceneTexts.Clear();
        BindingsChanged = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        InputSystem.onDeviceChange += OnDeviceChange;
        RefreshSceneTexts();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshSceneTexts();

    // Changement de disposition clavier en cours de partie (Alt+Maj sous Windows) : les noms des touches changent
    static void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is Keyboard && change == InputDeviceChange.ConfigurationChanged)
            NotifyChanged();
    }

    // Applique les touches sauvegardées à l'asset. Sans effet si l'asset est déjà enregistré.
    public static void Register(InputActionAsset asset)
    {
        if (asset == null || assets.Contains(asset)) return;

        assets.Add(asset);
        string json = PlayerPrefs.GetString(PrefsKey, "");
        if (!string.IsNullOrEmpty(json))
            asset.LoadBindingOverridesFromJson(json);
    }

    // Asset de référence ; à défaut d'enregistrement explicite, celui du PlayerInput de la scène
    public static InputActionAsset Asset
    {
        get
        {
            assets.RemoveAll(a => a == null);
            if (assets.Count == 0)
            {
                var playerInput = Object.FindAnyObjectByType<PlayerInput>();
                if (playerInput != null)
                    Register(playerInput.actions);
            }
            return assets.Count > 0 ? assets[0] : null;
        }
    }

    public static InputAction FindAction(string nameOrPath)
    {
        var asset = Asset;
        return asset != null ? asset.FindAction(nameOrPath) : null;
    }

    // ---------- Noms des touches ----------

    // Touche clavier de l'action ("E", "SPACE"...), ou "W/A/S/D" pour un composite comme Move
    public static string GetKeyName(InputAction action, string fallback = "?")
    {
        if (action == null) return fallback;

        int index = FindKeyboardBinding(action, null);
        if (index < 0) return fallback;

        string key;
        if (action.bindings[index].isComposite)
        {
            var parts = new List<string>();
            foreach (string part in CompositePartOrder)
            {
                int partIndex = FindKeyboardBinding(action, part);
                if (partIndex >= 0)
                    parts.Add(GetBindingName(action, partIndex));
            }
            key = string.Join("/", parts);
        }
        else
        {
            key = GetBindingName(action, index);
        }

        return string.IsNullOrWhiteSpace(key) ? fallback : key;
    }

    public static string GetKeyName(string actionNameOrPath, string fallback = "?")
        => GetKeyName(FindAction(actionNameOrPath), fallback);

    // Les chemins clavier désignent la position physique ("<Keyboard>/w" = touche Z en AZERTY).
    // GetBindingDisplayString ne suit la disposition que si le binding est résolu (map activée) : sinon il
    // renvoie le nom QWERTY. On demande donc directement le nom de la touche au clavier branché.
    public static string GetBindingName(InputAction action, int bindingIndex)
    {
        string path = action.bindings[bindingIndex].effectivePath;
        string key = null;
        if (IsKeyboard(path) && Keyboard.current != null)
            key = InputControlPath.TryFindControl(Keyboard.current, path)?.displayName;
        if (string.IsNullOrWhiteSpace(key))
            key = action.GetBindingDisplayString(bindingIndex);
        if (string.IsNullOrWhiteSpace(key))
            key = InputControlPath.ToHumanReadableString(action.bindings[bindingIndex].effectivePath,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
        return key.ToUpperInvariant();
    }

    // Index du premier binding clavier de l'action. part = nom de la partie d'un composite ("up", "left"...)
    // ou null pour un binding simple / le composite lui-même.
    public static int FindKeyboardBinding(InputAction action, string part)
    {
        var bindings = action.bindings;
        for (int i = 0; i < bindings.Count; i++)
        {
            var b = bindings[i];
            if (string.IsNullOrEmpty(part))
            {
                if (b.isPartOfComposite) continue;
                if (!b.isComposite && IsKeyboard(b.path)) return i;
                // Composite : clavier si sa première partie l'est
                if (b.isComposite && i + 1 < bindings.Count && bindings[i + 1].isPartOfComposite && IsKeyboard(bindings[i + 1].path))
                    return i;
            }
            else if (b.isPartOfComposite && string.Equals(b.name, part, StringComparison.OrdinalIgnoreCase) && IsKeyboard(b.path))
            {
                return i;
            }
        }
        return -1;
    }

    static bool IsKeyboard(string path) => path != null && path.StartsWith(KeyboardPrefix, StringComparison.OrdinalIgnoreCase);

    // Équivalent de Keyboard.current.xKey.wasPressedThisFrame pour la touche de l'action,
    // utilisable même quand l'action est désactivée (inventaire ouvert...)
    public static bool WasPressedThisFrame(string actionNameOrPath)
    {
        var action = FindAction(actionNameOrPath);
        if (action == null) return false;

        foreach (var binding in action.bindings)
        {
            if (binding.isComposite || binding.isPartOfComposite) continue;
            if (InputSystem.FindControl(binding.effectivePath) is ButtonControl button && button.wasPressedThisFrame)
                return true;
        }
        return false;
    }

    // ---------- Textes ----------

    // Remplace chaque {Action} par la touche actuelle ; les balises inconnues sont laissées telles quelles
    public static string Format(string text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;

        return Token.Replace(text, match =>
        {
            var action = FindAction(match.Groups[1].Value);
            return action != null ? GetKeyName(action) : match.Value;
        });
    }

    // Met à jour les TextMeshPro de la scène (actifs ou non) dont le texte contient des balises.
    // Un texte modifié entre-temps par un script n'est plus suivi.
    public static void RefreshSceneTexts()
    {
        var stale = new List<TMP_Text>();
        foreach (var pair in sceneTexts)
            if (pair.Key == null) stale.Add(pair.Key);
        foreach (var text in stale)
            sceneTexts.Remove(text);

        foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include))
        {
            string template;
            if (sceneTexts.TryGetValue(text, out var entry) && text.text == entry.shown)
                template = entry.template;
            else if (text.text != null && Token.IsMatch(text.text))
                template = text.text;
            else
            {
                sceneTexts.Remove(text);
                continue;
            }

            string shown = Format(template);
            if (shown == template)
            {
                // Aucune balise reconnue (pas encore d'asset ?) : on réessaiera au prochain rafraîchissement
                sceneTexts.Remove(text);
                continue;
            }

            text.text = shown;
            sceneTexts[text] = (template, shown);
        }
    }

    // ---------- Réassignation ----------

    // Applique une nouvelle touche à un binding, et à la même touche des actions homonymes des autres maps
    // (BasicAction existe dans Player et UI). Si la touche était déjà prise par une autre action, les deux sont échangées.
    public static void ApplyOverride(InputAction action, int bindingIndex, string newPath)
    {
        string oldPath = action.bindings[bindingIndex].effectivePath;
        if (oldPath == newPath) return;

        // Échange avec l'action (de la même map) qui utilisait déjà cette touche
        foreach (var other in action.actionMap.actions)
        {
            for (int i = 0; i < other.bindings.Count; i++)
            {
                if (other == action && i == bindingIndex) continue;
                var b = other.bindings[i];
                if (b.isComposite || !IsKeyboard(b.path)) continue;
                // Seulement la touche principale (celle du menu), pas les secondaires comme les flèches de Move
                if (FindKeyboardBinding(other, b.isPartOfComposite ? b.name : null) != i) continue;
                if (string.Equals(b.effectivePath, newPath, StringComparison.OrdinalIgnoreCase))
                    SetPathEverywhere(other, i, oldPath);
            }
        }

        SetPathEverywhere(action, bindingIndex, newPath);
        Save();
    }

    static void SetPathEverywhere(InputAction action, int bindingIndex, string newPath)
    {
        var source = action.bindings[bindingIndex];

        foreach (var asset in assets)
        {
            if (asset == null) continue;
            foreach (var map in asset.actionMaps)
            {
                var twin = map.FindAction(action.name);
                if (twin == null) continue;

                for (int i = 0; i < twin.bindings.Count; i++)
                {
                    var b = twin.bindings[i];
                    if (b.isComposite) continue;
                    // Le binding lui-même, ou celui des autres maps/assets qui a la même touche d'origine
                    bool same = twin == action ? i == bindingIndex
                        : b.path == source.path && b.isPartOfComposite == source.isPartOfComposite && b.name == source.name;
                    if (!same) continue;

                    if (newPath == b.path)
                        twin.RemoveBindingOverride(i);
                    else
                        twin.ApplyBindingOverride(i, newPath);
                }
            }
        }
    }

    public static void ResetToDefaults()
    {
        foreach (var asset in assets)
            if (asset != null)
                asset.RemoveAllBindingOverrides();

        PlayerPrefs.DeleteKey(PrefsKey);
        PlayerPrefs.Save();
        NotifyChanged();
    }

    static void Save()
    {
        var asset = Asset;
        if (asset == null) return;

        string json = asset.SaveBindingOverridesAsJson();
        PlayerPrefs.SetString(PrefsKey, json);
        PlayerPrefs.Save();

        // Les autres assets éventuels (joueurs dupliqués...) reprennent exactement les mêmes touches
        foreach (var other in assets)
        {
            if (other == null || other == asset) continue;
            other.RemoveAllBindingOverrides();
            other.LoadBindingOverridesFromJson(json);
        }

        NotifyChanged();
    }

    static void NotifyChanged()
    {
        RefreshSceneTexts();
        BindingsChanged?.Invoke();
    }
}
