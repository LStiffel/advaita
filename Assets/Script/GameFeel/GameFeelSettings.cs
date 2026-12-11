using UnityEngine;

// Réglages du game feel, lus par GameFeel depuis Resources/GameFeel/GameFeelSettings.asset.
// Si l'asset manque, les valeurs par défaut ci-dessous sont utilisées (et les sons sont muets).
// Les durées sont en secondes réelles, les tremblements en pixels de jeu (32 PPU).
[CreateAssetMenu(menuName = "Game Feel/Settings", fileName = "GameFeelSettings")]
public class GameFeelSettings : ScriptableObject
{
    [Header("Coup porté par le joueur")]
    [Tooltip("Gel de l'image à l'impact")]
    public float hitStop = 0.06f;
    public float hitShakePixels = 1f;
    public float hitShakeDuration = 0.12f;
    [Tooltip("Silhouette blanche sur l'ennemi touché")]
    public float hitFlashDuration = 0.1f;
    public Color hitFlashColor = Color.white;
    public int hitSparkCount = 6;
    public Color hitSparkColor = new Color(1f, 0.85f, 0.55f);
    public AudioClip hitClip;
    [Range(0f, 1f)] public float hitVolume = 0.6f;

    [Header("Parade réussie")]
    public float parryStop = 0.14f;
    public float parryShakePixels = 3f;
    public float parryShakeDuration = 0.25f;
    public float parryFlashDuration = 0.18f;
    public Color parryEnemyFlashColor = Color.white;
    public Color parryPlayerFlashColor = new Color(1f, 0.95f, 0.7f, 0.8f);
    [Tooltip("Étincelles en anneau autour du point de parade")]
    public int parryRingCount = 12;
    [Tooltip("Gerbe d'étincelles projetée vers l'attaquant")]
    public int parrySparkCount = 8;
    public Color parrySparkColor = new Color(1f, 0.95f, 0.6f);
    public AudioClip parryClip;
    [Range(0f, 1f)] public float parryVolume = 0.8f;
    [Tooltip("Hauteur du son de parade (au-dessus de 1 = plus aigu, plus métallique)")]
    public float parryPitch = 1.5f;

    [Header("Saut")]
    [Tooltip("Étirement du sprite au départ du saut (x = largeur, y = hauteur)")]
    public Vector2 jumpStretch = new Vector2(0.8f, 1.25f);
    public Vector2 doubleJumpStretch = new Vector2(0.85f, 1.15f);
    [Tooltip("Durée du retour à la forme normale (squash and stretch)")]
    public float squashDuration = 0.18f;
    public int jumpDustCount = 6;
    public AudioClip jumpClip;
    [Range(0f, 1f)] public float jumpVolume = 0.4f;

    [Header("Atterrissage")]
    [Tooltip("Vitesse de chute en dessous de laquelle l'atterrissage ne fait rien")]
    public float landMinSpeed = 4f;
    [Tooltip("Vitesse de chute qui donne l'atterrissage le plus fort")]
    public float landMaxSpeed = 20f;
    [Tooltip("Écrasement à la vitesse min et à la vitesse max (0.3 = 30 % plus bas et plus large)")]
    public float landSquashMin = 0.1f;
    public float landSquashMax = 0.3f;
    public int landDustMin = 4;
    public int landDustMax = 12;
    [Tooltip("Au-dessus de cette force (0 à 1), l'atterrissage secoue la caméra d'un pixel")]
    [Range(0f, 1f)] public float landShakeThreshold = 0.75f;
    public AudioClip landClip;
    [Range(0f, 1f)] public float landVolume = 0.5f;

    [Header("Mort d'un ennemi")]
    public float enemyDeathStop = 0.12f;
    public float enemyDeathShakePixels = 2f;
    public float enemyDeathShakeDuration = 0.25f;
    public float enemyDeathFlashDuration = 0.25f;
    public int enemyDeathSparkCount = 14;
    public Color enemyDeathSparkColor = new Color(1f, 0.85f, 0.55f);
    [Tooltip("Clignotement du corps avant qu'il parte en poussière")]
    public float enemyVanishBlink = 0.3f;
    public AudioClip enemyDeathClip;
    [Range(0f, 1f)] public float enemyDeathVolume = 0.8f;
    [Tooltip("En dessous de 1 = plus grave, plus lourd que le son de coup")]
    public float enemyDeathPitch = 0.6f;
    [Tooltip("Étirement du butin qui apparaît")]
    public Vector2 lootPopStretch = new Vector2(0.6f, 1.4f);
    public Color lootSparkColor = new Color(1f, 0.85f, 0.4f);

    [Header("Joueur touché")]
    public float hurtStop = 0.08f;
    public float hurtShakePixels = 2f;
    public float hurtShakeDuration = 0.2f;
    public float hurtFlashDuration = 0.15f;
    public Color hurtFlashColor = new Color(1f, 0.2f, 0.2f, 0.9f);
    public int hurtSparkCount = 6;
    public Color hurtSparkColor = new Color(1f, 0.3f, 0.25f);
    [Tooltip("Bords de l'écran teintés (alpha = intensité)")]
    public Color hurtVignetteColor = new Color(0.75f, 0f, 0f, 0.5f);
    public float hurtVignetteDuration = 0.4f;
    [Tooltip("Clignotements par seconde pendant l'invincibilité")]
    public float hurtBlinkRate = 20f;
    public AudioClip hurtClip;
    [Range(0f, 1f)] public float hurtVolume = 0.7f;
    public float hurtPitch = 0.75f;

    [Header("Coup bloqué (garde, sans parade)")]
    public float blockStop = 0.04f;
    public float blockShakePixels = 1f;
    public float blockShakeDuration = 0.1f;
    public int blockSparkCount = 6;
    public Color blockSparkColor = new Color(0.85f, 0.9f, 1f);
    [Range(0f, 1f)] public float blockVolume = 0.5f;
    public float blockPitch = 1.25f;

    [Header("Mort du joueur")]
    public float playerDeathStop = 0.2f;
    public float playerDeathShakePixels = 3f;
    public float playerDeathShakeDuration = 0.4f;
    [Tooltip("Ralenti juste après le coup fatal, qui revient à la normale en playerDeathSlowDuration secondes")]
    [Range(0.05f, 1f)] public float playerDeathSlowScale = 0.3f;
    public float playerDeathSlowDuration = 1f;
    public float playerDeathVignetteDuration = 1.2f;
    public float playerDeathPitch = 0.55f;
    [Tooltip("Fondu au noir avant le rechargement de la scène (il se rouvre tout seul après)")]
    public float deathFadeOutDuration = 0.4f;

    [Header("Dash")]
    public Vector2 dashStretch = new Vector2(1.25f, 0.85f);
    [Tooltip("Temps entre deux images fantômes")]
    public float dashGhostInterval = 0.035f;
    public float dashGhostLifetime = 0.2f;
    public Color dashGhostColor = new Color(0.55f, 0.75f, 1f, 0.55f);
    public int dashDustCount = 6;
    public AudioClip dashClip;
    [Range(0f, 1f)] public float dashVolume = 0.5f;

    [Header("Coffre")]
    [Tooltip("Temps entre le début de l'ouverture et le couvercle qui saute (frame 0.1 s de AM Chest Wooden - Open)")]
    public float chestLidDelay = 0.1f;
    public float chestStop = 0.05f;
    public float chestShakePixels = 1f;
    public float chestShakeDuration = 0.12f;
    public Color chestFlashColor = new Color(1f, 0.9f, 0.55f, 0.7f);
    public float chestFlashDuration = 0.12f;
    public int chestSparkCount = 12;
    public Color chestSparkColor = new Color(1f, 0.85f, 0.4f);
    [Tooltip("Paillettes qui montent du coffre ouvert")]
    public int chestGlintCount = 14;
    public float chestGlintLifetime = 1.1f;
    [Tooltip("Son au début de l'ouverture (bois)")]
    public AudioClip chestOpenClip;
    [Range(0f, 1f)] public float chestOpenVolume = 0.6f;
    public float chestOpenPitch = 0.7f;
    [Tooltip("Son quand le couvercle saute (récompense)")]
    public AudioClip chestRewardClip;
    [Range(0f, 1f)] public float chestRewardVolume = 0.5f;
    public float chestRewardPitch = 1.8f;

    [Header("Activation d'un checkpoint")]
    [Tooltip("Souffle pendant que les flammes se rassemblent")]
    public AudioClip checkpointChargeClip;
    [Range(0f, 1f)] public float checkpointChargeVolume = 0.35f;
    public float checkpointChargePitch = 0.55f;
    [Tooltip("Au moment où les flammes explosent et passent au bleu")]
    public float checkpointStop = 0.07f;
    public float checkpointShakePixels = 2f;
    public float checkpointShakeDuration = 0.25f;
    public Color checkpointColor = new Color(0.55f, 0.85f, 1f);
    [Tooltip("Silhouette bleue sur le checkpoint et le joueur")]
    public Color checkpointFlashColor = new Color(0.75f, 0.93f, 1f, 0.8f);
    public float checkpointFlashDuration = 0.18f;
    public int checkpointSparkCount = 16;
    public int checkpointGlintCount = 18;
    public float checkpointGlintLifetime = 1.6f;
    public Color checkpointVignetteColor = new Color(0.55f, 0.85f, 1f, 0.25f);
    public float checkpointVignetteDuration = 0.6f;
    [Tooltip("Coup sourd de l'explosion")]
    public AudioClip checkpointBurstClip;
    [Range(0f, 1f)] public float checkpointBurstVolume = 0.6f;
    public float checkpointBurstPitch = 0.5f;
    [Tooltip("Carillon : une note par pitch, en temps réel")]
    public AudioClip checkpointChimeClip;
    [Range(0f, 1f)] public float checkpointChimeVolume = 0.45f;
    public float[] checkpointChimePitches = { 1.2f, 1.5f, 1.8f };
    public float checkpointChimeInterval = 0.09f;
    [Tooltip("Repos au checkpoint (le jeu se met en pause juste après) : flash du joueur et une note")]
    public float checkpointRestFlashDuration = 0.25f;
    public float checkpointRestPitch = 1f;

    [Header("Ramassage de butin")]
    [Tooltip("Durée du vol de la copie du butin jusqu'au joueur")]
    public float pickupFlyDuration = 0.22f;
    public int pickupSparkCount = 8;
    public int pickupGlintCount = 6;
    public Color pickupFlashColor = new Color(1f, 0.9f, 0.55f, 0.6f);
    public float pickupFlashDuration = 0.1f;
    public AudioClip pickupClip;
    [Range(0f, 1f)] public float pickupVolume = 0.45f;
    [Tooltip("Note au ramassage, puis note plus aiguë quand le butin atteint le joueur")]
    public float pickupPitch = 1.6f;
    public float pickupArrivePitch = 2.2f;

    [Header("Montée de niveau")]
    public float levelUpStop = 0.1f;
    public float levelUpShakePixels = 2f;
    public float levelUpShakeDuration = 0.3f;
    public Color levelUpColor = new Color(1f, 0.84f, 0.36f);
    [Tooltip("Silhouette dorée sur le joueur")]
    public Color levelUpFlashColor = new Color(1f, 0.9f, 0.5f, 0.85f);
    public float levelUpFlashDuration = 0.25f;
    public int levelUpSparkCount = 20;
    [Tooltip("Colonne de paillettes qui monte autour du joueur")]
    public int levelUpGlintCount = 26;
    public float levelUpGlintLifetime = 1.8f;
    public Color levelUpVignetteColor = new Color(1f, 0.8f, 0.3f, 0.3f);
    public float levelUpVignetteDuration = 0.8f;
    [Tooltip("Coup sourd au moment de la montée")]
    public AudioClip levelUpBurstClip;
    [Range(0f, 1f)] public float levelUpBurstVolume = 0.6f;
    public float levelUpBurstPitch = 0.6f;
    [Tooltip("Fanfare : une note par pitch, en temps réel")]
    public AudioClip levelUpChimeClip;
    [Range(0f, 1f)] public float levelUpChimeVolume = 0.5f;
    public float[] levelUpChimePitches = { 1f, 1.26f, 1.5f, 2f };
    public float levelUpChimeInterval = 0.08f;

    [Header("Poussière")]
    public Color dustColor = new Color(179f / 255f, 184f / 255f, 212f / 255f); // palette du SlideDust du Hero Knight
    public Color dustShadeColor = new Color(126f / 255f, 128f / 255f, 143f / 255f);

    [Header("Tremblement")]
    [Tooltip("Changements de position par seconde : plus bas = secousses plus lisibles en pixel art")]
    public float shakeFrequency = 30f;
}
