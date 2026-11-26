using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrepararAnimacionesRobotsTF2
{
    const string ScoutModel = "Assets/EnemiesTF2/MvM/Scout/Models/Robot_Scout.fbx";
    const string HeavyModel = "Assets/EnemiesTF2/MvM/Heavy/Models/Robot_Heavy.fbx";
    const string ScoutAnimations = "Assets/EnemiesTF2/MvM/Scout/Animations/Robot_Scout_Animations.fbx";
    const string HeavyAnimations = "Assets/EnemiesTF2/MvM/Heavy/Animations/Robot_Heavy_Animations.fbx";
    const string ScenePath = "Assets/maps/2fort/Scenes/2Fort Playable.unity";

    [MenuItem("Tools/TF2/Robots/Configure Animations and Fit Colliders")]
    public static void Preparar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detén Play Mode antes de configurar los robots.");
        var report = new StringBuilder();
        PrepararRobot("Scout", ScoutModel, ScoutAnimations,
            "Assets/EnemiesTF2/Classes/ScoutRobot.asset",
            "Assets/EnemiesTF2/MvM/Scout/Animations/RobotScout.controller", report);
        PrepararRobot("Heavy", HeavyModel, HeavyAnimations,
            "Assets/EnemiesTF2/Classes/HeavyRobot.asset",
            "Assets/EnemiesTF2/MvM/Heavy/Animations/RobotHeavy.controller", report);

        ActualizarEscena(report);
        AssetDatabase.SaveAssets();
        File.WriteAllText("Temp/RobotAnimationBuild.result", report.ToString());
        Debug.Log(report.ToString());
    }

    static void PrepararRobot(string label, string modelPath, string animationPath, string classPath, string controllerPath, StringBuilder report)
    {
        var modelImporter = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (modelImporter == null) throw new InvalidOperationException("No se encontró ModelImporter para " + modelPath);
        modelImporter.animationType = ModelImporterAnimationType.Generic;
        modelImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        modelImporter.importAnimation = false;
        modelImporter.SaveAndReimport();

        var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault(a => a.isValid);
        if (avatar == null) throw new InvalidOperationException("Unity no generó un Avatar válido para " + label + ". Revisa el rig del FBX de modelo.");

        var animationImporter = AssetImporter.GetAtPath(animationPath) as ModelImporter;
        if (animationImporter == null) throw new InvalidOperationException("No se encontró ModelImporter para " + animationPath);
        animationImporter.animationType = ModelImporterAnimationType.Generic;
        animationImporter.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        animationImporter.sourceAvatar = avatar;
        animationImporter.importAnimation = true;
        var clipSettings = animationImporter.defaultClipAnimations;
        foreach (var setting in clipSettings) setting.loopTime = true;
        animationImporter.clipAnimations = clipSettings;
        animationImporter.SaveAndReimport();

        var clip = AssetDatabase.LoadAllAssetsAtPath(animationPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__", StringComparison.OrdinalIgnoreCase) && c.length > 0.2f)
            .OrderByDescending(c => c.length).FirstOrDefault();
        if (clip == null) throw new InvalidOperationException("El FBX de animaciones de " + label + " no importó ningún clip reproducible.");

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(controllerPath));
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        }
        var stateMachine = controller.layers[0].stateMachine;
        var state = stateMachine.states.Select(s => s.state).FirstOrDefault(s => s.name == "MvM Loop");
        if (state == null) state = stateMachine.AddState("MvM Loop");
        state.motion = clip;
        state.speed = 1f;
        stateMachine.defaultState = state;
        EditorUtility.SetDirty(controller);

        var data = AssetDatabase.LoadAssetAtPath<ClasesEnemigo>(classPath);
        if (data == null) throw new InvalidOperationException("Faltan datos de clase " + classPath);
        data.modelo = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
        data.avatar = avatar;
        data.controladorAnimacion = controller;
        EditorUtility.SetDirty(data);
        report.AppendLine(label + ": Avatar válido; clip " + clip.name + " (" + clip.length.ToString("0.00") + " s); Animator Controller asignado.");
    }

    static void ActualizarEscena(StringBuilder report)
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        Scene previous = SceneManager.GetActiveScene();
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var enemies = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ClaseEnemigo>(true)).ToArray();
            int refreshed = 0;
            foreach (var enemy in enemies)
            {
                if (enemy.ClaseSeleccionada == ClaseEnemigo.TipoClase.EnemigoActual) continue;
                enemy.RefrescarSeleccion();
                EditorUtility.SetDirty(enemy.gameObject);
                PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
                var capsule = enemy.GetComponent<CapsuleCollider>();
                var agent = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (capsule != null) PrefabUtility.RecordPrefabInstancePropertyModifications(capsule);
                if (agent != null) PrefabUtility.RecordPrefabInstancePropertyModifications(agent);

                string modelName = "__Modelo_" + enemy.ClaseSeleccionada;
                Transform model = enemy.transform.Find(modelName);
                if (model == null) throw new InvalidOperationException(enemy.name + ": no se creó " + modelName + ".");
                var renderers = model.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled).ToArray();
                if (renderers.Length == 0) throw new InvalidOperationException(enemy.name + ": el modelo no tiene renderers visibles.");
                var animator = model.GetComponent<Animator>();
                if (animator == null || animator.runtimeAnimatorController == null || animator.avatar == null)
                    throw new InvalidOperationException(enemy.name + ": falta Animator, Avatar o controlador.");
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
                float groundY = enemy.transform.position.y;
                if (UnityEngine.AI.NavMesh.SamplePosition(enemy.transform.position, out var hit, 4f, UnityEngine.AI.NavMesh.AllAreas)) groundY = hit.position.y;
                report.AppendLine(enemy.name + ": renderers visibles=" + renderers.Length + ", Animator=" + animator.runtimeAnimatorController.name +
                    ", pieY=" + bounds.min.y.ToString("0.000") + ", sueloY=" + groundY.ToString("0.000") +
                    ", cápsula=" + (capsule != null ? capsule.height.ToString("0.00") + "m" : "ninguna") + ".");
                refreshed++;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            report.AppendLine("Escena actualizada: " + refreshed + " enemigos con clase Scout/Heavy; los pies se alinean con el suelo Ground y la cápsula/NavMeshAgent se ajustan al modelo animado.");
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }
}

[InitializeOnLoad]
public static class SolicitudPrepararAnimacionesRobotsTF2
{
    static SolicitudPrepararAnimacionesRobotsTF2() { EditorApplication.update += Revisar; }
    static void Revisar()
    {
        const string request = "Temp/RobotAnimationBuild.v4.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        Directory.CreateDirectory("Temp");
        File.Move(request, "Temp/RobotAnimationBuild.consumed." + DateTime.UtcNow.Ticks);
        try
        {
            PrepararAnimacionesRobotsTF2.Preparar();
        }
        catch (Exception e)
        {
            File.WriteAllText("Temp/RobotAnimationBuild.result", e.ToString());
            UnityEngine.Debug.LogException(e);
        }
    }
}
