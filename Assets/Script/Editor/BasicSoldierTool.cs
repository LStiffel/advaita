using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Outil éditeur : prépare le prefab Basic Soldier pour le tutoriel.
// - Animator : triggers Attack / Hit / ApplyParry / Die, bools Stunned / Running et transitions propres
// - Run.anim : créé depuis Hero_Knight_2/Sprites/Run.png (soldats qui poursuivent le joueur)
// - Attack.anim : Animation Event OnAttackAnimationHit sur la frame du coup d'épée
// - Basic Soldier.prefab : TutorialEnemy (mannequin passif) + enfant AttackCheck
// - Tutorial Parry Soldier.prefab : variante qui attaque et peut être parée
// Relançable sans risque : tout est recréé à l'identique.
public static class BasicSoldierTool
{
    const string Folder = "Assets/Prefab/Characters/Enemies/Basic Soldier";
    const string ControllerPath = Folder + "/Basic Soldier Animator.controller";
    const string PrefabPath = Folder + "/Basic Soldier.prefab";
    const string VariantPath = Folder + "/Tutorial Parry Soldier.prefab";
    const string ParriedOldPath = "Assets/Prefab/Characters/Enemies/TestAttackEnemy/Parried.anim";
    const string ParriedPath = Folder + "/Parried.anim";
    const string RunPath = Folder + "/Run.anim";
    const string RunSpritesPath = "Assets/Hero_Knight_2/Sprites/Run.png";
    const float RunFrameRate = 12f;

    // Attack_4 (le coup d'épée) commence à 0.6 s ; Attack_0 à Attack_3 servent de préparation lisible pour parer
    const float AttackHitTime = 0.6f;
    static readonly Vector3 AttackCheckLocalPosition = new Vector3(0.3f, 0.1f, 0f);

    [MenuItem("Tools/Enemies/Setup Basic Soldier")]
    public static void Setup()
    {
        MoveParriedClip();
        CreateRunClip();
        SetupClips();
        SetupController();
        SetupPrefab();
        SetupParryVariant();
        AssetDatabase.SaveAssets();
        Debug.Log("Basic Soldier prêt : mannequin = Basic Soldier.prefab, soldat de parade = Tutorial Parry Soldier.prefab");
    }

    static void MoveParriedClip()
    {
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(ParriedPath) != null) return;
        string error = AssetDatabase.MoveAsset(ParriedOldPath, ParriedPath);
        if (!string.IsNullOrEmpty(error)) Debug.LogError($"Déplacement de Parried.anim impossible : {error}");
    }

    static void CreateRunClip()
    {
        Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(RunSpritesPath)
            .OfType<Sprite>()
            .OrderBy(sprite => int.Parse(sprite.name.Substring(sprite.name.LastIndexOf('_') + 1)))
            .ToArray();
        if (sprites.Length == 0) { Debug.LogError($"Sprites introuvables : {RunSpritesPath}"); return; }

        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(RunPath);
        if (clip == null)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, RunPath);
        }
        clip.frameRate = RunFrameRate;

        var keys = new ObjectReferenceKeyframe[sprites.Length + 1];
        for (int i = 0; i < sprites.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / RunFrameRate, value = sprites[i] };
        // Clé finale = dernière image, pour qu'elle dure autant que les autres avant de boucler
        keys[sprites.Length] = new ObjectReferenceKeyframe { time = sprites.Length / RunFrameRate, value = sprites[sprites.Length - 1] };

        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
    }

    static void SetupClips()
    {
        // Idle et Parried bouclent (Parried dure tant que l'ennemi est étourdi) ;
        // les autres doivent se terminer pour que les transitions à exit time fonctionnent
        foreach (string name in new[] { "Attack", "Take_Hit", "Death", "Parried" })
        {
            AnimationClip clip = LoadClip(name);
            if (clip == null) continue;
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = name == "Parried";
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
        }

        AnimationClip attack = LoadClip("Attack");
        if (attack != null)
        {
            AnimationUtility.SetAnimationEvents(attack, new[]
            {
                new AnimationEvent { functionName = nameof(TutorialEnemy.OnAttackAnimationHit), time = AttackHitTime }
            });
            EditorUtility.SetDirty(attack);
        }
    }

    static void SetupController()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) { Debug.LogError($"Animator introuvable : {ControllerPath}"); return; }

        foreach (string trigger in new[] { "Attack", "Hit", "ApplyParry", "Die" })
            if (!controller.parameters.Any(p => p.name == trigger))
                controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
        foreach (string flag in new[] { "Stunned", "Running" })
            if (!controller.parameters.Any(p => p.name == flag))
                controller.AddParameter(flag, AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idle = FindState(sm, "Idle");
        AnimatorState attack = FindState(sm, "Attack");
        AnimatorState takeHit = FindState(sm, "Take_Hit");
        AnimatorState parried = FindState(sm, "Parried");
        AnimatorState death = FindState(sm, "Death");
        if (new[] { idle, attack, takeHit, parried, death }.Any(s => s == null)) return;
        AnimatorState run = sm.states.Select(c => c.state).FirstOrDefault(s => s.name == "Run")
            ?? sm.AddState("Run", new Vector3(300f, 120f, 0f));

        // Repartir de zéro (l'ancien Idle partait tout seul vers Take_Hit et Death)
        foreach (ChildAnimatorState child in sm.states)
            foreach (AnimatorStateTransition t in child.state.transitions)
                child.state.RemoveTransition(t);
        foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            sm.RemoveAnyStateTransition(t);

        sm.defaultState = idle;
        idle.motion = LoadClip("Idle");
        parried.motion = LoadClip("Parried");
        run.motion = LoadClip("Run");

        AddTriggerTransition(idle.AddTransition(attack), "Attack");
        AddTriggerTransition(run.AddTransition(attack), "Attack");
        AddBoolTransition(idle.AddTransition(run), "Running", true);
        AddBoolTransition(run.AddTransition(idle), "Running", false);
        AddExitTransition(attack.AddTransition(idle));
        AddExitTransition(takeHit.AddTransition(idle));
        // Parried ne se termine pas avec le clip : TutorialEnemy remet Stunned à false à la fin de l'étourdissement
        AnimatorStateTransition recover = parried.AddTransition(idle);
        recover.AddCondition(AnimatorConditionMode.IfNot, 0f, "Stunned");
        recover.hasExitTime = false;
        recover.duration = 0f;

        // Ordre = priorité : la mort passe avant la parade, qui passe avant le coup reçu
        AddTriggerTransition(sm.AddAnyStateTransition(death), "Die");
        AddTriggerTransition(sm.AddAnyStateTransition(parried), "ApplyParry");
        AnimatorStateTransition hit = sm.AddAnyStateTransition(takeHit);
        AddTriggerTransition(hit, "Hit");
        hit.canTransitionToSelf = true; // des coups rapprochés relancent l'animation

        EditorUtility.SetDirty(controller);
    }

    static void SetupPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            // Retire l'ancien script par son nom (et les scripts manquants), pour que cet outil
            // compile encore une fois PassiveTutorialEnemy.cs supprimé
            foreach (MonoBehaviour old in root.GetComponents<MonoBehaviour>())
                if (old != null && old.GetType().Name == "PassiveTutorialEnemy")
                    Object.DestroyImmediate(old);
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);

            var enemy = root.GetComponent<TutorialEnemy>();
            if (enemy == null) enemy = root.AddComponent<TutorialEnemy>();

            Transform attackCheck = root.transform.Find("AttackCheck");
            if (attackCheck == null)
            {
                attackCheck = new GameObject("AttackCheck").transform;
                attackCheck.SetParent(root.transform, false);
            }
            attackCheck.localPosition = AttackCheckLocalPosition;

            enemy.attackCheck = attackCheck;
            enemy.canAttack = false;
            enemy.canBeParried = false;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void SetupParryVariant()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(VariantPath) == null)
        {
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            try
            {
                instance.name = "Tutorial Parry Soldier";
                ConfigureParrySoldier(instance.GetComponent<TutorialEnemy>());
                PrefabUtility.SaveAsPrefabAsset(instance, VariantPath);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(VariantPath);
        try
        {
            ConfigureParrySoldier(root.GetComponent<TutorialEnemy>());
            PrefabUtility.SaveAsPrefabAsset(root, VariantPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void ConfigureParrySoldier(TutorialEnemy enemy)
    {
        enemy.canAttack = true;
        enemy.canBeParried = true;
    }

    static void AddTriggerTransition(AnimatorStateTransition transition, string trigger)
    {
        transition.AddCondition(AnimatorConditionMode.If, 0f, trigger);
        transition.hasExitTime = false;
        transition.duration = 0f;
        transition.canTransitionToSelf = false;
    }

    static void AddBoolTransition(AnimatorStateTransition transition, string parameter, bool value)
    {
        transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
        transition.hasExitTime = false;
        transition.duration = 0f;
    }

    static void AddExitTransition(AnimatorStateTransition transition)
    {
        transition.hasExitTime = true;
        transition.exitTime = 1f;
        transition.duration = 0f;
    }

    static AnimatorState FindState(AnimatorStateMachine sm, string name)
    {
        AnimatorState state = sm.states.Select(c => c.state).FirstOrDefault(s => s.name == name);
        if (state == null) Debug.LogError($"État \"{name}\" introuvable dans {ControllerPath}");
        return state;
    }

    static AnimationClip LoadClip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Folder}/{name}.anim");
        if (clip == null) Debug.LogError($"Animation introuvable : {Folder}/{name}.anim");
        return clip;
    }
}
