using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

[InitializeOnLoad]
public static class AnimatorSetup
{
    private const string PrefKey = "Fastag_AnimatorSetup_v2";

    private struct ConfigPersonagem
    {
        public string ControllerPath;
        public string PrefabPath;
        public string MaskPath;
    }

    private static readonly ConfigPersonagem[] Configs =
    {
        new ConfigPersonagem
        {
            ControllerPath = "Assets/Projeto/Prefabs/(FB)AnimatorCharacter.controller",
            PrefabPath = "Assets/Projeto/Prefabs/Fortão.prefab",
            MaskPath = "Assets/Projeto/Prefabs/Mask_Braco_FB.mask"
        },
        new ConfigPersonagem
        {
            ControllerPath = "Assets/Projeto/Prefabs/(FM)AnimatorCharacter.controller",
            PrefabPath = "Assets/Projeto/Prefabs/FortãoDoMal.prefab",
            MaskPath = "Assets/Projeto/Prefabs/Mask_Braco_FM.mask"
        },
        new ConfigPersonagem
        {
            ControllerPath = "Assets/Projeto/Prefabs/(LB)AnimatorCharacter.controller",
            PrefabPath = "Assets/Projeto/Prefabs/lawrence.prefab",
            MaskPath = "Assets/Projeto/Prefabs/Mask_Braco_LB.mask"
        },
        new ConfigPersonagem
        {
            ControllerPath = "Assets/Projeto/Prefabs/(LM)AnimatorCharacter.controller",
            PrefabPath = "Assets/Projeto/Prefabs/lawrence do mal.prefab",
            MaskPath = "Assets/Projeto/Prefabs/Mask_Braco_LM.mask"
        },
        new ConfigPersonagem
        {
            ControllerPath = "Assets/Projeto/Prefabs/(MB)AnimatorCharacter.controller",
            PrefabPath = "Assets/Projeto/Prefabs/Macabea.prefab",
            MaskPath = "Assets/Projeto/Prefabs/Mask_Braco_MB.mask"
        },
        new ConfigPersonagem
        {
            ControllerPath = "Assets/Projeto/Prefabs/(MM)AnimatorCharacter.controller",
            PrefabPath = "Assets/Projeto/Prefabs/MacabeaDoMal.prefab",
            MaskPath = "Assets/Projeto/Prefabs/Mask_Braco_MM.mask"
        }
    };

    static AnimatorSetup()
    {
        EditorApplication.delayCall += ConfigurarSeNecessario;
    }

    private static void ConfigurarSeNecessario()
    {
        if (EditorPrefs.GetBool(PrefKey, false))
            return;

        ConfigurarTodosAnimators();
        EditorPrefs.SetBool(PrefKey, true);
    }

    [MenuItem("Fastag/Configurar Animators (Interact + Morrer)")]
    public static void ConfigurarTodosAnimators()
    {
        CorrigirDirecaoLawrenceDoMal();

        foreach (ConfigPersonagem cfg in Configs)
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(cfg.ControllerPath);
            if (controller == null)
            {
                Debug.LogWarning($"[AnimatorSetup] Controller não encontrado: {cfg.ControllerPath}");
                continue;
            }

            AvatarMask mask = CriarOuAtualizarAvatarMask(cfg.MaskPath, cfg.PrefabPath);
            ConfigurarController(controller, mask);
            EditorUtility.SetDirty(controller);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorPrefs.SetBool(PrefKey, true);
        Debug.Log("[AnimatorSetup] Animators e direção do Lawrence do Mal configurados!");
    }

    private static void CorrigirDirecaoLawrenceDoMal()
    {
        const string lawrenceBemPath = "Assets/Projeto/Prefabs/lawrence.prefab";
        const string lawrenceMalPath = "Assets/Projeto/Prefabs/lawrence do mal.prefab";

        GameObject bemRoot = PrefabUtility.LoadPrefabContents(lawrenceBemPath);
        GameObject malRoot = PrefabUtility.LoadPrefabContents(lawrenceMalPath);

        if (bemRoot != null && malRoot != null)
        {
            Transform armBem = EncontrarArmature(bemRoot.transform);
            Transform armMal = EncontrarArmature(malRoot.transform);

            if (armBem != null && armMal != null)
            {
                armMal.localRotation = armBem.localRotation;
                PrefabUtility.SaveAsPrefabAsset(malRoot, lawrenceMalPath);
                Debug.Log($"[AnimatorSetup] Rotação da Armature do Lawrence do Mal sincronizada: {armMal.localEulerAngles}");
            }
        }

        if (bemRoot != null) PrefabUtility.UnloadPrefabContents(bemRoot);
        if (malRoot != null) PrefabUtility.UnloadPrefabContents(malRoot);
    }

    private static Transform EncontrarArmature(Transform raiz)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t != raiz && t.name.ToLowerInvariant().Contains("armature"))
                return t;
        }
        return null;
    }

    private static AvatarMask CriarOuAtualizarAvatarMask(string maskPath, string prefabPath)
    {
        AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(maskPath);
        if (mask == null)
        {
            mask = new AvatarMask();
            AssetDatabase.CreateAsset(mask, maskPath);
        }

        for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);

        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
        mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            Animator anim = prefab.GetComponentInChildren<Animator>(true);
            Transform raizAnim = anim != null ? anim.transform : prefab.transform;
            mask.AddTransformPath(raizAnim, true);

            for (int i = 0; i < mask.transformCount; i++)
            {
                string caminho = mask.GetTransformPath(i);
                mask.SetTransformActive(i, EhOssoDeBracoOuMao(caminho));
            }
        }

        EditorUtility.SetDirty(mask);
        return mask;
    }

    private static bool EhOssoDeBracoOuMao(string caminho)
    {
        if (string.IsNullOrEmpty(caminho))
            return false;

        int ultimaBarra = caminho.LastIndexOf('/');
        string osso = (ultimaBarra >= 0 ? caminho.Substring(ultimaBarra + 1) : caminho).ToLowerInvariant();

        if (osso == "armature" || osso == "bone" || osso == "bone.001" || osso == "bone.002" ||
            osso.Contains("leg") || osso.Contains("foot") || osso.Contains("toe") ||
            osso.Contains("thigh") || osso.Contains("calf") || osso.Contains("hip") ||
            osso.Contains("pelvis") || osso.Contains("perna") || osso.Contains("pe"))
            return false;

        // Ossos dos braços no rig genérico do Lawrence (Bone.003..006 e Bone.009..012)
        if (osso.StartsWith("bone.003") || osso.StartsWith("bone.004") ||
            osso.StartsWith("bone.005") || osso.StartsWith("bone.006") ||
            osso.StartsWith("bone.009") || osso.StartsWith("bone.010") ||
            osso.StartsWith("bone.011") || osso.StartsWith("bone.012"))
            return true;

        return osso.Contains("arm") || osso.Contains("hand") || osso.Contains("shoulder") ||
               osso.Contains("clavicle") || osso.Contains("forearm") || osso.Contains("wrist") ||
               osso.Contains("finger") || osso.Contains("thumb") || osso.Contains("index") ||
               osso.Contains("middle") || osso.Contains("ring") || osso.Contains("pinky") ||
               osso.Contains("braco") || osso.Contains("mao") || osso.Contains("ombro") ||
               osso.Contains("dedo") || osso.Contains("pulso") || osso.Contains("clavicula");
    }

    private static void ConfigurarController(AnimatorController controller, AvatarMask mask)
    {
        GarantirParametro(controller, "Interact", AnimatorControllerParameterType.Trigger);
        GarantirParametro(controller, "Morrer", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
        Motion interactMotion = ExtrairERemoverInteractDaBase(baseSm);

        AnimatorControllerLayer[] layers = controller.layers;
        int indiceLayer = -1;
        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].name == "BracoInteract")
            {
                indiceLayer = i;
                break;
            }
        }

        if (indiceLayer < 0)
        {
            AnimatorControllerLayer novaLayer = new AnimatorControllerLayer
            {
                name = "BracoInteract",
                defaultWeight = 0f,
                blendingMode = AnimatorLayerBlendingMode.Override,
                avatarMask = mask,
                stateMachine = new AnimatorStateMachine { name = "BracoInteract", hideFlags = HideFlags.HideInHierarchy }
            };
            AssetDatabase.AddObjectToAsset(novaLayer.stateMachine, controller);
            controller.AddLayer(novaLayer);
            layers = controller.layers;
            indiceLayer = layers.Length - 1;
        }
        else
        {
            layers[indiceLayer].defaultWeight = 0f;
            layers[indiceLayer].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[indiceLayer].avatarMask = mask;
            controller.layers = layers;
        }

        AnimatorStateMachine smBraco = controller.layers[indiceLayer].stateMachine;
        AnimatorState vazio = EncontrarOuCriarEstado(smBraco, "Vazio");
        smBraco.defaultState = vazio;

        AnimatorState interactState = EncontrarOuCriarEstado(smBraco, "Interact");
        if (interactMotion != null)
            interactState.motion = interactMotion;

        for (int i = smBraco.anyStateTransitions.Length - 1; i >= 0; i--)
        {
            if (smBraco.anyStateTransitions[i].destinationState == interactState)
                smBraco.RemoveAnyStateTransition(smBraco.anyStateTransitions[i]);
        }

        AnimatorStateTransition paraInteract = smBraco.AddAnyStateTransition(interactState);
        paraInteract.hasExitTime = false;
        paraInteract.duration = 0.08f;
        paraInteract.canTransitionToSelf = false;
        paraInteract.AddCondition(AnimatorConditionMode.If, 0f, "Interact");

        if (interactState.transitions.Length == 0)
        {
            AnimatorStateTransition voltaVazio = interactState.AddTransition(vazio);
            voltaVazio.hasExitTime = true;
            voltaVazio.exitTime = 0.9f;
            voltaVazio.duration = 0.1f;
        }
    }

    private static void GarantirParametro(AnimatorController controller, string nome, AnimatorControllerParameterType tipo)
    {
        foreach (AnimatorControllerParameter p in controller.parameters)
        {
            if (p.name == nome)
                return;
        }
        controller.AddParameter(nome, tipo);
    }

    private static Motion ExtrairERemoverInteractDaBase(AnimatorStateMachine baseSm)
    {
        Motion motionEncontrada = null;
        ChildAnimatorState[] states = baseSm.states;
        AnimatorState estadoInteract = null;

        for (int i = 0; i < states.Length; i++)
        {
            if (states[i].state.name == "Interact")
            {
                estadoInteract = states[i].state;
                motionEncontrada = estadoInteract.motion;
                break;
            }
        }

        if (estadoInteract != null)
        {
            for (int i = baseSm.anyStateTransitions.Length - 1; i >= 0; i--)
            {
                if (baseSm.anyStateTransitions[i].destinationState == estadoInteract)
                    baseSm.RemoveAnyStateTransition(baseSm.anyStateTransitions[i]);
            }
            baseSm.RemoveState(estadoInteract);
        }

        return motionEncontrada;
    }

    private static AnimatorState EncontrarOuCriarEstado(AnimatorStateMachine sm, string nome)
    {
        foreach (ChildAnimatorState s in sm.states)
        {
            if (s.state.name == nome)
                return s.state;
        }
        return sm.AddState(nome);
    }
}
