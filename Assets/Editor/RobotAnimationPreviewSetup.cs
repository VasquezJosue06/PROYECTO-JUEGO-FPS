using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class RobotAnimationPreviewSetup
{
    private const string ScenePath = "Assets/Scenes/Vista Robots Heavy y Scout.unity";
    private static bool _isBuilding;

    private sealed class RobotAssets
    {
        public string ClassName;
        public string ModelPath;
        public string BodyMaterialPath;
        public string HeadMaterialPath;
        public int ExpectedComplete;
        public int ExpectedAuxiliary;
        public string Root;
        public string ControllerPath;
    }

    private static readonly RobotAssets[] Robots =
    {
        new RobotAssets
        {
            ClassName = "Heavy", ExpectedComplete = 95, ExpectedAuxiliary = 38,
            ModelPath = "Assets/EnemiesTF2/MvM/Heavy/Models/Robot_Heavy.fbx",
            BodyMaterialPath = "Assets/EnemiesTF2/MvM/Heavy/Materials/heavy_bot_red.mat",
            HeadMaterialPath = "Assets/EnemiesTF2/MvM/Heavy/Materials/heavy_bot_head.mat",
            Root = "Assets/EnemiesTF2/MvM/Heavy/Animations/Exportadas",
            ControllerPath = "Assets/EnemiesTF2/MvM/Heavy/Animations/Exportadas/Robot_Heavy_Preview.controller"
        },
        new RobotAssets
        {
            ClassName = "Scout", ExpectedComplete = 236, ExpectedAuxiliary = 74,
            ModelPath = "Assets/EnemiesTF2/MvM/Scout/Models/Robot_Scout.fbx",
            BodyMaterialPath = "Assets/EnemiesTF2/MvM/Scout/Materials/bot_scout_red.mat",
            HeadMaterialPath = "Assets/EnemiesTF2/MvM/Scout/Materials/bot_scout_head_red.mat",
            Root = "Assets/EnemiesTF2/MvM/Scout/Animations/Exportadas",
            ControllerPath = "Assets/EnemiesTF2/MvM/Scout/Animations/Exportadas/Robot_Scout_Preview.controller"
        }
    };

    static RobotAnimationPreviewSetup()
    {
        EditorApplication.delayCall += BuildIfReady;
    }

    [MenuItem("Tools/Robots/Separar clips y preparar vista previa")]
    [MenuItem("Tools/Preparar vista previa de robots")]
    private static void BuildFromMenu()
    {
        BuildIfReady();
    }

    internal static void BuildIfReady()
    {
        if (_isBuilding)
            return;

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= ResumeBuildAfterPlayMode;
            EditorApplication.playModeStateChanged += ResumeBuildAfterPlayMode;
            return;
        }

        foreach (var robot in Robots)
        {
            foreach (var group in new[] { "Completa", "Auxiliar" })
            {
                var fbxPath = $"{robot.Root}/{group}/Robot_{robot.ClassName}_{group}.fbx";
                var expected = group == "Completa" ? robot.ExpectedComplete : robot.ExpectedAuxiliary;
                var found = LoadSourceClips(fbxPath).Count;
                if (found != expected)
                {
                    Debug.Log($"Vista de robots: esperando la importación de {fbxPath} ({found}/{expected} clips). La herramienta se ejecutará al terminar la importación.");
                    return;
                }
            }
        }

        _isBuilding = true;
        try
        {
            var controllerByClass = new Dictionary<string, AnimatorController>();
            foreach (var robot in Robots)
            {
                var clips = new List<AnimationClip>();
                foreach (var group in new[] { "Completa", "Auxiliar" })
                    clips.AddRange(SplitSourceClips(robot, group));

                clips = clips.OrderBy(clip => clip.name, StringComparer.OrdinalIgnoreCase).ToList();
                controllerByClass[robot.ClassName] = CreateController(robot, clips);
            }

            var configured = AssignControllersToPreviewScene(controllerByClass);
            AssetDatabase.SaveAssets();
            if (configured)
                Debug.Log("Vista de animaciones preparada: modelos desempaquetados con materiales y Animator. Entra en Play y usa ←/→ para cambiar de animación.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            _isBuilding = false;
        }
    }

    private static void ResumeBuildAfterPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        EditorApplication.playModeStateChanged -= ResumeBuildAfterPlayMode;
        EditorApplication.delayCall += BuildIfReady;
    }

    private static List<AnimationClip> LoadSourceClips(string fbxPath)
    {
        if (!File.Exists(Path.GetFullPath(fbxPath)))
            return new List<AnimationClip>();

        return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
            .OfType<AnimationClip>()
            .Where(clip => Regex.IsMatch(clip.name, "^\\d{3}_"))
            .ToList();
    }

    private static List<AnimationClip> SplitSourceClips(RobotAssets robot, string group)
    {
        var fbxPath = $"{robot.Root}/{group}/Robot_{robot.ClassName}_{group}.fbx";
        var destination = $"{robot.Root}/{group}/Clips";
        EnsureFolder(destination);

        var result = new List<AnimationClip>();
        foreach (var source in LoadSourceClips(fbxPath).OrderBy(clip => clip.name, StringComparer.OrdinalIgnoreCase))
        {
            var assetPath = $"{destination}/{source.name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
            if (clip == null)
            {
                clip = UnityEngine.Object.Instantiate(source);
                clip.name = source.name;
                AssetDatabase.CreateAsset(clip, assetPath);
            }
            result.Add(clip);
        }

        var expectedNames = new HashSet<string>(result.Select(clip => clip.name + ".anim"), StringComparer.OrdinalIgnoreCase);
        if (Directory.Exists(Path.GetFullPath(destination)))
        {
            foreach (var file in Directory.GetFiles(Path.GetFullPath(destination), "*.anim"))
            {
                var relativePath = destination + "/" + Path.GetFileName(file);
                if (!expectedNames.Contains(Path.GetFileName(file)))
                    AssetDatabase.DeleteAsset(relativePath);
            }
        }

        return result;
    }

    private static AnimatorController CreateController(RobotAssets robot, List<AnimationClip> clips)
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(robot.ControllerPath);
        if (ControllerMatches(controller, clips))
            return controller;

        if (controller != null)
            AssetDatabase.DeleteAsset(robot.ControllerPath);

        var controllerFolder = Path.GetDirectoryName(robot.ControllerPath)?.Replace('\\', '/') ?? robot.Root;
        EnsureFolder(controllerFolder);
        controller = AnimatorController.CreateAnimatorControllerAtPath(robot.ControllerPath);
        var stateMachine = controller.layers[0].stateMachine;
        AnimatorState preferredDefault = null;

        var usedStateNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var clip in clips)
        {
            var baseName = clip.name.Replace('.', '_');
            var stateName = baseName;
            var duplicateIndex = 2;
            while (!usedStateNames.Add(stateName))
                stateName = baseName + "_" + duplicateIndex++;

            var state = stateMachine.AddState(stateName);
            state.motion = clip;
            if (preferredDefault == null && clip.name.IndexOf("Stand_PRIMARY", StringComparison.OrdinalIgnoreCase) >= 0)
                preferredDefault = state;
        }

        if (stateMachine.states.Length > 0)
            stateMachine.defaultState = preferredDefault ?? stateMachine.states[0].state;

        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static bool ControllerMatches(AnimatorController controller, List<AnimationClip> clips)
    {
        if (controller == null)
            return false;

        var states = controller.layers[0].stateMachine.states;
        if (states.Length != clips.Count)
            return false;

        var assignedClips = new HashSet<Motion>(states.Select(item => item.state.motion));
        return clips.All(clip => assignedClips.Contains(clip));
    }

    private static bool AssignControllersToPreviewScene(Dictionary<string, AnimatorController> controllers)
    {
        if (!File.Exists(Path.GetFullPath(ScenePath)))
        {
            Debug.LogError($"No se encontró la escena de vista previa: {ScenePath}");
            return false;
        }

        var scene = SceneManager.GetSceneByPath(ScenePath);
        var openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            var configuredNames = new HashSet<string>();
            foreach (var root in scene.GetRootGameObjects())
            {
                var prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root);
                var robotAssets = Robots.FirstOrDefault(item => prefabPath == item.ModelPath);
                if (robotAssets == null)
                {
                    var robotName = root.name;
                    robotAssets = Robots.FirstOrDefault(item =>
                        robotName == item.ClassName + " Robot" ||
                        robotName.IndexOf(item.ClassName, StringComparison.OrdinalIgnoreCase) >= 0);
                }

                var robotClass = robotAssets?.ClassName;
                if (robotClass == null)
                    continue;

                // Animator/components added to a model prefab instance can fail to persist reliably.
                // Unpack the preview copies so setup changes are saved into this scene.
                if (PrefabUtility.IsPartOfPrefabInstance(root))
                    PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);

                root.name = robotClass + " Robot";
                ConfigureRobot(root, robotAssets, controllers[robotClass]);
                configuredNames.Add(robotClass);
            }

            if (configuredNames.Count != Robots.Length)
                Debug.LogError($"La escena debe tener las raíces 'Heavy Robot' y 'Scout Robot'. Encontradas: {string.Join(", ", configuredNames)}.");

            if (configuredNames.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            return configuredNames.Count == Robots.Length;
        }
        finally
        {
            if (openedHere)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void ConfigureRobot(GameObject robot, RobotAssets assets, AnimatorController controller)
    {
        var animator = robot.GetComponent<Animator>();
        if (animator == null)
            animator = robot.AddComponent<Animator>();

        animator.runtimeAnimatorController = controller;
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(assets.ModelPath).OfType<Avatar>().FirstOrDefault();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var body = AssetDatabase.LoadAssetAtPath<Material>(assets.BodyMaterialPath);
        var head = AssetDatabase.LoadAssetAtPath<Material>(assets.HeadMaterialPath);
        foreach (var renderer in robot.GetComponentsInChildren<Renderer>(true))
        {
            var slots = renderer.sharedMaterials;
            var sourceNames = slots.Select(material => material != null ? material.name : "").ToArray();
            for (var i = 0; i < slots.Length; i++)
            {
                var name = (sourceNames[i] + " " + renderer.name).ToLowerInvariant();
                slots[i] = name.Contains("head") ? head : body;
            }
            renderer.sharedMaterials = slots;
        }

        if (robot.GetComponent<RobotAnimationPreviewCycler>() == null)
            robot.AddComponent<RobotAnimationPreviewCycler>();
    }

    private static void EnsureFolder(string path)
    {
        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }
}

internal sealed class RobotAnimationPreviewPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        if (importedAssets.Any(path => path.Contains("/Animations/Exportadas/") && path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)))
            EditorApplication.delayCall += RobotAnimationPreviewSetup.BuildIfReady;
    }
}
