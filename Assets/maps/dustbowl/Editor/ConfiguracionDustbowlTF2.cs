using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class ConfiguracionDustbowlTF2
{
    const string Output = "Assets/maps/dustbowl";
    const string ScenePath = Output + "/Scenes/Dustbowl Playable.unity";
    const string ModelPath = Output + "/cp_dustbowl_Unity.fbx";

    [MenuItem("Tools/TF2/Dustbowl/Create Playable Scene with NavMesh")]
    public static void Crear()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Construir();
    }

    public static void Construir()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Detén Play Mode antes de crear la escena.");
        if (File.Exists(ScenePath)) throw new InvalidOperationException("La escena ya existe; no se sobrescribe: " + ScenePath);
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null) throw new InvalidOperationException("No se pudo cargar el FBX de Dustbowl.");
        int ground = LayerMask.NameToLayer("Ground");
        if (ground < 0) throw new InvalidOperationException("Falta la capa Ground usada por 2Fort.");

        Directory.CreateDirectory(Output + "/Scenes");
        Directory.CreateDirectory(Output + "/Collision");
        Directory.CreateDirectory(Output + "/Prefabs");
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Escena de prueba.unity");
        foreach (var stale in scene.GetRootGameObjects().Where(r => r.name == "Dustbowl_Geometry" || r.name == "Dustbowl_Gameplay" || r.name == "Dustbowl_NavMesh").ToArray())
            UnityEngine.Object.DestroyImmediate(stale);
        var player = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MovimientoJugador>(true)).FirstOrDefault();
        if (player == null) throw new InvalidOperationException("No se encontró MovimientoJugador en la escena de prueba.");
        foreach (var root in scene.GetRootGameObjects())
            if (root != player.transform.root.gameObject && root.GetComponentInChildren<GestorInterfaz>(true) == null &&
                root.GetComponentInChildren<GestorAudio>(true) == null && root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) == null)
                UnityEngine.Object.DestroyImmediate(root);

        var map = (GameObject)PrefabUtility.InstantiatePrefab(model, scene);
        map.name = "Dustbowl_Geometry";
        map.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        int colliderCount = BuildColliders(map, ground);
        Physics.SyncTransforms();

        var gameplay = new GameObject("Dustbowl_Gameplay");
        var spawn = new GameObject("Spawn_Exploration");
        spawn.transform.SetParent(gameplay.transform, false);
        spawn.transform.position = FindSpawn(map, player, ground);
        player.transform.position = spawn.transform.position;
        player.mascaraSuelo = 1 << ground;
        var classes = player.GetComponent<ClasesExploracionTF2>() ?? player.gameObject.AddComponent<ClasesExploracionTF2>();
        classes.claseScout = AssetDatabase.LoadAssetAtPath<ClasesJugador>("Assets/Classes/Scout.asset");
        classes.claseHeavy = AssetDatabase.LoadAssetAtPath<ClasesJugador>("Assets/Classes/Heavy.asset");
        var body = player.GetComponent<Rigidbody>();
        if (body != null) body.constraints |= RigidbodyConstraints.FreezeRotation;
        var respawn = player.GetComponent<ReaparicionMapaTF2>() ?? player.gameObject.AddComponent<ReaparicionMapaTF2>();
        respawn.puntoReaparicion = spawn.transform;
        respawn.alturaMinima = map.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y) - 15;

        var surfaceObject = new GameObject("Dustbowl_NavMesh");
        var surface = surfaceObject.AddComponent<NavMeshSurface>();
        surface.agentTypeID = 0;
        surface.collectObjects = CollectObjects.All;
        surface.layerMask = 1 << ground;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.defaultArea = 0;
        surface.minRegionArea = 2;
        surface.overrideVoxelSize = true;
        surface.voxelSize = 1f / 6f;
        surface.BuildNavMesh();
        if (surface.navMeshData == null) throw new InvalidOperationException("Unity no generó NavMeshData; revisa colliders y configuración del agente.");
        int navVertices = NavMesh.CalculateTriangulation().vertices.Length;
        if (navVertices == 0) throw new InvalidOperationException("El NavMesh se creó vacío; revisa la capa Ground y las superficies transitables.");

        var navPath = ScenePath.Replace(".unity", "/NavMesh-Dustbowl.asset");
        Directory.CreateDirectory(Path.GetDirectoryName(navPath));
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);
        PrefabUtility.SaveAsPrefabAsset(map, Output + "/Prefabs/Dustbowl_Map.prefab");
        PrefabUtility.SaveAsPrefabAsset(player.transform.root.gameObject, Output + "/Prefabs/Dustbowl_Player.prefab");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        string report = "Escena: " + ScenePath + "\nMesh colliders Ground: " + colliderCount + "\nNavMeshSurface: " + surface.name +
            "\nNavMeshData: " + navPath + "\nVértices NavMesh: " + navVertices + "\nJugador: " + player.name + "\nAgente: Humanoid (ID 0)\nGeometría: Physics Colliders, capa Ground\n";
        File.WriteAllText(Output + "/Dustbowl-audit.txt", report);
        Debug.Log(report);
    }

    static string Hierarchy(Transform t) => t.parent == null ? t.name : Hierarchy(t.parent) + "/" + t.name;
    static bool ExcludedPath(string path) => path.Contains("skybox") || path.Contains("template") || path.Contains("physics") ||
        path.Contains("/lights/") || path.Contains("/environment/") || path.Contains("/logic/") || path.Contains("sky_camera");
    static bool NonSolid(Material m)
    {
        if (m == null) return false;
        var n = m.name.ToLowerInvariant();
        return n.StartsWith("water_") || n.Contains("toolssky");
    }

    static int BuildColliders(GameObject map, int ground)
    {
        int count = 0;
        foreach (var filter in map.GetComponentsInChildren<MeshFilter>(true))
        {
            var renderer = filter.GetComponent<MeshRenderer>();
            var mesh = filter.sharedMesh;
            if (mesh == null || renderer == null || ExcludedPath(Hierarchy(filter.transform).ToLowerInvariant())) continue;
            var materials = renderer.sharedMaterials;
            var solid = Enumerable.Range(0, mesh.subMeshCount).Where(i => i >= materials.Length || !NonSolid(materials[i])).ToArray();
            if (solid.Length == 0) continue;
            if (solid.Length != mesh.subMeshCount)
            {
                var clone = UnityEngine.Object.Instantiate(mesh);
                clone.name = "Dustbowl_Solid_" + count;
                clone.subMeshCount = 1;
                clone.SetTriangles(solid.SelectMany(i => mesh.GetTriangles(i)).ToArray(), 0);
                var path = Output + "/Collision/" + clone.name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(clone, existing);
                    EditorUtility.SetDirty(existing);
                    UnityEngine.Object.DestroyImmediate(clone);
                    mesh = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(clone, path);
                    mesh = clone;
                }
            }
            // FBX model-instance nodes can reject added components. Put the collider on
            // a dedicated child that inherits the exact mesh transform instead.
            var colliderObject = new GameObject("Collision_" + count);
            colliderObject.transform.SetParent(filter.transform, false);
            colliderObject.layer = ground;
            var collider = colliderObject.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = false;
            count++;
        }
        if (count == 0) throw new InvalidOperationException("No se encontró geometría sólida para crear colliders.");
        return count;
    }

    static Vector3 FindSpawn(GameObject map, MovimientoJugador player, int ground)
    {
        var renderers = map.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("El FBX no contiene renderers.");
        var bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        var capsule = player.GetComponent<CapsuleCollider>();
        if (capsule == null || capsule.direction != 1) throw new InvalidOperationException("El jugador necesita una cápsula vertical.");
        float radius = capsule.radius * Mathf.Max(Mathf.Abs(player.transform.lossyScale.x), Mathf.Abs(player.transform.lossyScale.z));
        float half = Mathf.Max(radius, capsule.height * Mathf.Abs(player.transform.lossyScale.y) * .5f);
        Vector3 centerOffset = player.transform.TransformVector(capsule.center);
        for (int ring = 0; ring < 40; ring++) for (int step = 0; step < 16; step++)
        {
            float a = step * Mathf.PI / 8;
            var origin = new Vector3(bounds.center.x + Mathf.Cos(a) * ring * 2, bounds.max.y + 5, bounds.center.z + Mathf.Sin(a) * ring * 2);
            foreach (var hit in Physics.RaycastAll(origin, Vector3.down, bounds.size.y + 10, 1 << ground, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
            {
                if (hit.normal.y < .85f) continue;
                Vector3 center = hit.point + Vector3.up * (half + .08f), offset = Vector3.up * (half - radius);
                if (!Physics.CheckCapsule(center - offset, center + offset, radius, 1 << ground, QueryTriggerInteraction.Ignore)) return center - centerOffset;
            }
        }
        throw new InvalidOperationException("No se encontró un punto de aparición libre sobre el mapa.");
    }
}
