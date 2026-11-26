using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
public class ClaseEnemigo : MonoBehaviour
{
    public enum TipoClase { EnemigoActual, Scout, Heavy }
    [SerializeField] private TipoClase claseSeleccionada = TipoClase.EnemigoActual;
    [SerializeField] private ClasesEnemigo claseScout;
    [SerializeField] private ClasesEnemigo claseHeavy;
    private TipoClase claseAplicada = (TipoClase)(-1);
    private GameObject modeloInstanciado;
    private Renderer[] renderizadoresOriginales;
    private bool[] renderizadoresOriginalesActivos;
    private int cuadrosAlinearDespuesDeAnimar;
    private float desplazamientoModeloSuelo;
    private bool anclajeModeloListo;
    [SerializeField, HideInInspector] private bool colisionOriginalGuardada;
    [SerializeField, HideInInspector] private Vector3 centroCapsulaOriginal;
    [SerializeField, HideInInspector] private float radioCapsulaOriginal;
    [SerializeField, HideInInspector] private float alturaCapsulaOriginal;
    [SerializeField, HideInInspector] private float baseOffsetAgenteOriginal;

    public TipoClase ClaseSeleccionada => claseSeleccionada;

    private void Awake() => AplicarSeleccion();
    private void Start() => AplicarSeleccion();

    private void Update()
    {
        if (claseSeleccionada != claseAplicada) AplicarSeleccion();
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying || modeloInstanciado == null) return;
        if (cuadrosAlinearDespuesDeAnimar > 0)
        {
            cuadrosAlinearDespuesDeAnimar--;
            if (cuadrosAlinearDespuesDeAnimar == 0)
            {
                AlinearPiesAlSuelo(modeloInstanciado);
                AjustarColision(modeloInstanciado);
                GuardarDesplazamientoModelo();
            }
            return;
        }

        if (!anclajeModeloListo) GuardarDesplazamientoModelo();
        float suelo = ObtenerAlturaSuelo();
        Vector3 posicion = modeloInstanciado.transform.position;
        float yObjetivo = suelo + desplazamientoModeloSuelo;
        if (Mathf.Abs(posicion.y - yObjetivo) > 0.001f)
        {
            posicion.y = yObjetivo;
            modeloInstanciado.transform.position = posicion;
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying) return;
#if UNITY_EDITOR
        ResolverReferenciasEditor();
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && gameObject.scene.IsValid()) AplicarSeleccion();
        };
#endif
    }

#if UNITY_EDITOR
    private void ResolverReferenciasEditor()
    {
        const string scoutPath = "Assets/EnemiesTF2/Classes/ScoutRobot.asset";
        const string heavyPath = "Assets/EnemiesTF2/Classes/HeavyRobot.asset";
        bool cambiado = false;
        if (claseScout == null) { claseScout = AssetDatabase.LoadAssetAtPath<ClasesEnemigo>(scoutPath); cambiado |= claseScout != null; }
        if (claseHeavy == null) { claseHeavy = AssetDatabase.LoadAssetAtPath<ClasesEnemigo>(heavyPath); cambiado |= claseHeavy != null; }
        if (claseScout != null && claseScout.modelo == null)
        {
            claseScout.modelo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EnemiesTF2/MvM/Scout/Models/Robot_Scout.fbx");
            cambiado |= claseScout.modelo != null;
            if (claseScout.modelo != null) EditorUtility.SetDirty(claseScout);
        }
        if (claseHeavy != null && claseHeavy.modelo == null)
        {
            claseHeavy.modelo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EnemiesTF2/MvM/Heavy/Models/Robot_Heavy.fbx");
            cambiado |= claseHeavy.modelo != null;
            if (claseHeavy.modelo != null) EditorUtility.SetDirty(claseHeavy);
        }
        if (cambiado) EditorUtility.SetDirty(this);
    }
#endif

    public void SeleccionarClase(TipoClase nuevaClase)
    {
        claseSeleccionada = nuevaClase;
        AplicarSeleccion();
    }

    private void AplicarSeleccion()
    {
        if (claseAplicada == claseSeleccionada) return;
        GuardarColisionOriginal();
        GuardarRenderizadoresOriginales();
        RestaurarVisualOriginal();
        RestaurarColisionOriginal();
        Enemigo enemigo = GetComponent<Enemigo>();
        if (claseSeleccionada == TipoClase.EnemigoActual)
        {
            if (enemigo != null) enemigo.RestaurarEstadisticasOriginales();
            claseAplicada = claseSeleccionada;
            return;
        }

        ClasesEnemigo datos = claseSeleccionada == TipoClase.Scout ? claseScout : claseHeavy;
        if (datos == null || datos.modelo == null)
        {
            Debug.LogWarning($"Asigna los datos y modelo de {claseSeleccionada} en {name}.", this);
            claseAplicada = (TipoClase)(-1);
            return;
        }

        modeloInstanciado = Instantiate(datos.modelo, transform);
        modeloInstanciado.name = "__Modelo_" + claseSeleccionada;
        modeloInstanciado.SetActive(true);
        Transform modeloTransform = modeloInstanciado.transform;
        modeloTransform.localPosition = Vector3.zero;
        modeloTransform.localRotation = Quaternion.Euler(datos.rotacionModelo);
        modeloTransform.localScale = datos.escalaModelo;
        Renderer[] modeloRenderers = modeloInstanciado.GetComponentsInChildren<Renderer>(true);
        if (modeloRenderers.Length == 0)
        {
            DestruirModeloInstanciado();
            Debug.LogWarning($"El modelo de {claseSeleccionada} no contiene renderers; se conserva el modelo original de {name}.", this);
            claseAplicada = (TipoClase)(-1);
            return;
        }
        foreach (Renderer renderer in modeloRenderers) renderer.enabled = true;
        AlinearPiesAlSuelo(modeloInstanciado);
        GuardarDesplazamientoModelo();
        PrepararAnimacion(modeloInstanciado, datos);
        AjustarColision(modeloInstanciado);
        cuadrosAlinearDespuesDeAnimar = 2;
        OcultarRenderizadoresOriginales();
        AplicarMateriales(modeloInstanciado, datos.materiales);
        if (enemigo != null) enemigo.AplicarEstadisticas(datos);
        claseAplicada = claseSeleccionada;
    }

    private void GuardarColisionOriginal()
    {
        if (colisionOriginalGuardada) return;
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null)
        {
            centroCapsulaOriginal = capsule.center;
            radioCapsulaOriginal = capsule.radius;
            alturaCapsulaOriginal = capsule.height;
        }
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) baseOffsetAgenteOriginal = agent.baseOffset;
        colisionOriginalGuardada = true;
    }

    private void RestaurarColisionOriginal()
    {
        if (!colisionOriginalGuardada) return;
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule != null && alturaCapsulaOriginal > 0f)
        {
            capsule.center = centroCapsulaOriginal;
            capsule.radius = radioCapsulaOriginal;
            capsule.height = alturaCapsulaOriginal;
        }
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) agent.baseOffset = baseOffsetAgenteOriginal;
    }

    private void AlinearPiesAlSuelo(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        Bounds bounds = default;
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (found) model.transform.position += Vector3.up * (ObtenerAlturaSuelo() - bounds.min.y);
    }

    private float ObtenerAlturaSuelo()
    {
        NavMeshAgent agent = GetComponent<NavMeshAgent>();
        float maxDistance = agent != null ? Mathf.Max(agent.height + 1f, 3f) : 3f;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit navHit, maxDistance, agent != null ? agent.areaMask : NavMesh.AllAreas))
            return navHit.position.y;

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0)
        {
            Vector3 origin = new Vector3(transform.position.x, transform.position.y + 5f, transform.position.z);
            var hits = Physics.RaycastAll(origin, Vector3.down, 20f, 1 << groundLayer, QueryTriggerInteraction.Ignore);
            var floorHits = hits.Where(h => h.normal.y > 0.5f).ToArray();
            if (floorHits.Length > 0)
                return floorHits.OrderBy(h => Mathf.Abs(h.point.y - transform.position.y)).First().point.y;
        }
        return transform.position.y;
    }

    private void GuardarDesplazamientoModelo()
    {
        if (modeloInstanciado == null) return;
        desplazamientoModeloSuelo = modeloInstanciado.transform.position.y - ObtenerAlturaSuelo();
        anclajeModeloListo = true;
    }

    private void PrepararAnimacion(GameObject model, ClasesEnemigo datos)
    {
        if (datos.controladorAnimacion == null) return;
        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        if (datos.avatar != null) animator.avatar = datos.avatar;
        animator.runtimeAnimatorController = datos.controladorAnimacion;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    private void AjustarColision(GameObject model)
    {
        CapsuleCollider capsule = GetComponent<CapsuleCollider>();
        if (capsule == null) return;
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        Bounds bounds = default;
        foreach (Renderer renderer in renderers)
        {
            if (!renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (!found) return;

        Vector3 localCenter = transform.InverseTransformPoint(bounds.center);
        Vector3 scale = transform.lossyScale;
        float scaleX = Mathf.Max(Mathf.Abs(scale.x), 0.0001f);
        float scaleY = Mathf.Max(Mathf.Abs(scale.y), 0.0001f);
        float scaleZ = Mathf.Max(Mathf.Abs(scale.z), 0.0001f);
        float radius = Mathf.Max(bounds.extents.x / scaleX, bounds.extents.z / scaleZ);
        float height = Mathf.Max(bounds.size.y / scaleY, radius * 2f);
        capsule.direction = 1;
        capsule.center = localCenter;
        capsule.radius = radius;
        capsule.height = height;

        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null)
        {
            agent.baseOffset = 0f;
            agent.radius = radius * Mathf.Max(scaleX, scaleZ);
            agent.height = bounds.size.y;
        }
    }

    public void RefrescarSeleccion() => AplicarSeleccion();

    private void GuardarRenderizadoresOriginales()
    {
        if (renderizadoresOriginales != null) return;
        List<Renderer> lista = new List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            Transform t = r.transform;
            bool perteneceAlModeloSeleccionado = false;
            while (t != null && t != transform)
            {
                if (t.name.StartsWith("__Modelo_", StringComparison.Ordinal))
                {
                    perteneceAlModeloSeleccionado = true;
                    break;
                }
                t = t.parent;
            }
            if (!perteneceAlModeloSeleccionado) lista.Add(r);
        }
        renderizadoresOriginales = lista.ToArray();
        renderizadoresOriginalesActivos = new bool[renderizadoresOriginales.Length];
        for (int i = 0; i < renderizadoresOriginales.Length; i++) renderizadoresOriginalesActivos[i] = renderizadoresOriginales[i].enabled;
    }

    private void OcultarRenderizadoresOriginales()
    {
        if (renderizadoresOriginales == null) return;
        foreach (Renderer r in renderizadoresOriginales) if (r != null) r.enabled = false;
    }

    private void RestaurarVisualOriginal()
    {
        if (modeloInstanciado == null)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform hijo = transform.GetChild(i);
                if (hijo.name.StartsWith("__Modelo_")) { modeloInstanciado = hijo.gameObject; break; }
            }
        }
        if (modeloInstanciado != null)
            DestruirModeloInstanciado();
        if (renderizadoresOriginales == null) return;
        for (int i = 0; i < renderizadoresOriginales.Length; i++)
            if (renderizadoresOriginales[i] != null) renderizadoresOriginales[i].enabled = renderizadoresOriginalesActivos[i];
    }

    private void DestruirModeloInstanciado()
    {
        if (modeloInstanciado == null) return;
        if (Application.isPlaying) Destroy(modeloInstanciado);
        else DestroyImmediate(modeloInstanciado);
        modeloInstanciado = null;
        anclajeModeloListo = false;
        cuadrosAlinearDespuesDeAnimar = 0;
    }

    private static void AplicarMateriales(GameObject modelo, Material[] materiales)
    {
        if (materiales == null) return;
        foreach (Renderer r in modelo.GetComponentsInChildren<Renderer>(true))
        {
            Material[] slots = r.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                string nombre = slots[i].name.ToLowerInvariant();
                foreach (Material candidato in materiales)
                {
                    if (candidato == null) continue;
                    string clave = candidato.name.ToLowerInvariant();
                    if (nombre.EndsWith(clave, StringComparison.Ordinal) || clave.EndsWith(nombre, StringComparison.Ordinal))
                    { slots[i] = candidato; break; }
                }
            }
            r.sharedMaterials = slots;
        }
    }
}
