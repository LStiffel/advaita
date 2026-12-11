using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Partie "qui tourne" de GameFeel : hitstop, ralenti, tremblement de caméra, sons et calques plein écran.
// Créé automatiquement au premier appel de GameFeel (caché, survit aux changements de scène) : rien à placer dans la scène.
// Tout est en temps réel (unscaled) pour continuer pendant le hitstop.
public class GameFeelRunner : MonoBehaviour
{
    private static GameFeelRunner instance;

    public static GameFeelRunner Instance
    {
        get
        {
            if (instance == null)
            {
                GameObject go = new GameObject("GameFeel");
                go.hideFlags = HideFlags.HideInHierarchy;
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GameFeelRunner>();
            }
            return instance;
        }
    }

    // ---------- Temps : hitstop et ralenti ----------

    // Pas 0 : les menus de pause testent Time.timeScale > 0 pour savoir si le jeu tourne déjà,
    // et une valeur à part permet de reconnaître notre propre gel.
    private const float FrozenTimeScale = 0.001f;
    // Dernière échelle de temps posée par GameFeel. Si Time.timeScale vaut autre chose (0 d'un menu de pause),
    // on n'y touche plus jusqu'à ce que le menu remette notre valeur (ou 1).
    private float appliedScale = 1f;
    private float hitStopEnd;
    private float slowStart;
    private float slowEnd;
    private float slowScale = 1f;

    private bool InControl => Time.timeScale == appliedScale || Time.timeScale == 1f;

    public void HitStop(float duration)
    {
        // En pause (inventaire, menu, coffre) : on ne touche pas au temps
        if (duration <= 0f || !InControl) return;
        // Un deuxième impact pendant le gel le prolonge sans le cumuler
        hitStopEnd = Mathf.Max(hitStopEnd, Time.unscaledTime + duration);
        UpdateTimeScale();
    }

    // Ralenti à scale, qui revient progressivement à la normale en duration secondes réelles.
    // Commence après le hitstop en cours, s'il y en a un.
    public void SlowMotion(float scale, float duration)
    {
        if (duration <= 0f || !InControl) return;
        slowStart = Mathf.Max(Time.unscaledTime, hitStopEnd);
        slowEnd = slowStart + duration;
        slowScale = Mathf.Clamp(scale, 0.05f, 1f);
        UpdateTimeScale();
    }

    private float TargetTimeScale()
    {
        float now = Time.unscaledTime;
        if (now < hitStopEnd) return FrozenTimeScale;
        if (now < slowEnd)
        {
            float t = Mathf.InverseLerp(slowStart, slowEnd, now);
            return Mathf.Lerp(slowScale, 1f, t * t); // reste lent longtemps, puis rattrape
        }
        return 1f;
    }

    private void UpdateTimeScale()
    {
        if (!InControl) return;
        float target = TargetTimeScale();
        if (Time.timeScale != target) Time.timeScale = target;
        appliedScale = target;
    }

    // ---------- Tremblement de caméra ----------

    private float shakePixels;
    private float shakeDuration;
    private float shakeEnd;
    private float nextShakeStep;
    private Vector2 shakeOffset; // en pixels de jeu, toujours entier pour rester sur la grille du Pixel Perfect Camera
    private Camera cachedCamera;
    private PixelPerfectCamera cachedPixelPerfect;

    public void Shake(float pixels, float duration)
    {
        if (pixels <= 0f || duration <= 0f || Time.timeScale == 0f) return;
        // Un petit tremblement n'écrase pas un plus fort en cours
        if (pixels < CurrentShakeStrength()) return;

        shakePixels = pixels;
        shakeDuration = duration;
        shakeEnd = Time.unscaledTime + duration;
        nextShakeStep = 0f;
    }

    private float CurrentShakeStrength()
    {
        float remaining = shakeEnd - Time.unscaledTime;
        if (remaining <= 0f) return 0f;
        return shakePixels * remaining / shakeDuration;
    }

    private void UpdateShake()
    {
        float strength = CurrentShakeStrength();
        if (strength <= 0f || Time.timeScale == 0f)
        {
            shakeOffset = Vector2.zero;
            return;
        }
        if (Time.unscaledTime < nextShakeStep) return;

        nextShakeStep = Time.unscaledTime + 1f / Mathf.Max(1f, GameFeel.Settings.shakeFrequency);
        Vector2 offset = Random.insideUnitCircle.normalized * strength;
        shakeOffset = new Vector2(Mathf.Round(offset.x), Mathf.Round(offset.y));
    }

    // Appelé par Cinemachine juste après avoir placé la caméra : le décalage ne s'accumule pas d'une frame à l'autre
    private void OnCameraUpdated(CinemachineBrain brain)
    {
        if (shakeOffset == Vector2.zero || brain == null) return;

        Camera cam = brain.OutputCamera;
        if (cam == null) return;
        if (cam != cachedCamera)
        {
            cachedCamera = cam;
            cachedPixelPerfect = cam.GetComponent<PixelPerfectCamera>();
        }

        float unit = cachedPixelPerfect != null ? 1f / cachedPixelPerfect.assetsPPU : 1f / 32f;
        cam.transform.position += (Vector3)(shakeOffset * unit);
    }

    // ---------- Sons ----------

    private const int SourceCount = 4;
    // Plusieurs ennemis touchés par le même coup : un seul son.
    // Le même clip à une autre hauteur passe quand même (coup + mort de l'ennemi sur la même frame).
    private const float SameClipInterval = 0.05f;
    private AudioSource[] sources;
    private int nextSource;
    private readonly Dictionary<(AudioClip, int), float> lastPlayed = new Dictionary<(AudioClip, int), float>();

    public void PlaySfx(AudioClip clip, float volume, float pitch)
    {
        if (clip == null) return;
        var key = (clip, Mathf.RoundToInt(pitch * 10f));
        if (lastPlayed.TryGetValue(key, out float last) && Time.unscaledTime - last < SameClipInterval) return;
        lastPlayed[key] = Time.unscaledTime;

        // Une source par son (pas PlayOneShot) : changer le pitch ne modifie pas un son déjà en cours
        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        source.clip = clip;
        source.volume = volume * SoundSettings.Get(SoundChannel.Effects);
        source.pitch = pitch * Random.Range(0.95f, 1.05f);
        source.Play();
    }

    // ---------- Délais ----------

    // Lance action après delay secondes de jeu (temps normal : calé sur les animations, mis en pause avec le jeu)
    public void After(float delay, System.Action action)
    {
        if (delay <= 0f) action();
        else StartCoroutine(AfterRoutine(delay, action));
    }

    private System.Collections.IEnumerator AfterRoutine(float delay, System.Action action)
    {
        yield return new WaitForSeconds(delay);
        action();
    }

    // Comme After, en secondes réelles : ni le hitstop ni la pause ne retardent l'action
    public void AfterRealtime(float delay, System.Action action)
    {
        if (delay <= 0f) action();
        else StartCoroutine(AfterRealtimeRoutine(delay, action));
    }

    private System.Collections.IEnumerator AfterRealtimeRoutine(float delay, System.Action action)
    {
        yield return new WaitForSecondsRealtime(delay);
        action();
    }

    // ---------- Calques plein écran ----------

    public ScreenOverlay Overlay { get; private set; }

    // ---------- Unity ----------

    private void Awake()
    {
        Overlay = gameObject.AddComponent<ScreenOverlay>();
        sources = new AudioSource[SourceCount];
        for (int i = 0; i < SourceCount; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].spatialBlend = 0f;
        }
    }

    private void OnEnable() => CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
    private void OnDisable() => CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);

    private void Update()
    {
        UpdateTimeScale();
        UpdateShake();
    }
}
