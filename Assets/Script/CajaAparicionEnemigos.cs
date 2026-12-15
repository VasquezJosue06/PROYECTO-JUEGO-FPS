using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(BoxCollider))]
[DisallowMultipleComponent]
public sealed class CajaAparicionEnemigos : MonoBehaviour
{
    private enum ModoActivacion
    {
        DosierEspecifico,
        CualquierDosier
    }

    [SerializeField] private GameObject enemigo;
    [SerializeField] private ModoActivacion activarCon = ModoActivacion.DosierEspecifico;
    [Tooltip("Asigna el dosier de la escena cuando Activar Con está en Dosier Específico.")]
    [SerializeField] private DosierRecogida dosierActivador;
    [SerializeField, Min(0), Tooltip("Usa 0 para seguir generando refuerzos hasta entregar el dosier.")] private int totalEnemigos = 6;
    [SerializeField, Min(1)] private int minimoPorTanda = 2;
    [SerializeField, Min(1)] private int maximoPorTanda = 4;
    [SerializeField, Min(0.1f)] private float segundosEntreTandas = 5f;
    [SerializeField, Min(0f), Tooltip("Distancia adicional sobre y bajo la caja para buscar suelo navegable, en unidades locales.")] private float margenVertical = 3f;

    private BoxCollider volumen;
    private bool activada;

    private void Awake()
    {
        volumen = GetComponent<BoxCollider>();
        volumen.enabled = false;
    }

    private void OnEnable()
    {
        DosierRecogida.CualquierDosierRecogido += Activar;
    }

    private void OnDisable()
    {
        DosierRecogida.CualquierDosierRecogido -= Activar;
    }

    internal static void IniciarDemonio(MonoBehaviour jugador)
    {
        var escena = jugador.gameObject.scene;
        var cajas = FindObjectsByType<CajaAparicionEnemigos>(FindObjectsSortMode.None);
        bool hayCajas = false;
        foreach (CajaAparicionEnemigos caja in cajas)
        {
            if (caja.gameObject.scene != escena || caja.enemigo == null || !caja.isActiveAndEnabled) continue;
            caja.StartCoroutine(caja.AparecerPorTandas(null, demonio: true));
            hayCajas = true;
        }
        if (hayCajas) return;

        var puntos = new List<(Vector3 Posicion, Quaternion Rotacion)>();
        Enemigo modelo = null;
        foreach (Enemigo robot in FindObjectsByType<Enemigo>(FindObjectsSortMode.None))
        {
            if (robot.gameObject.scene != escena || !robot.isActiveAndEnabled) continue;
            if (modelo == null) modelo = robot;
            puntos.Add((robot.transform.position, robot.transform.rotation));
        }
        if (modelo == null) return;

        var plantilla = new GameObject("Plantilla de refuerzos");
        plantilla.transform.SetParent(jugador.transform, false);
        plantilla.SetActive(false);
        GameObject copia = Instantiate(modelo.gameObject, plantilla.transform);
        copia.SetActive(false);
        jugador.StartCoroutine(AparecerEnPosicionesIniciales(copia, puntos));
    }

    private static IEnumerator AparecerEnPosicionesIniciales(GameObject plantilla,
        List<(Vector3 Posicion, Quaternion Rotacion)> puntos)
    {
        var intervalo = new WaitForSeconds(5f);
        while (plantilla != null)
        {
            yield return intervalo;
            for (int i = 0; i < 3; i++)
            {
                var punto = puntos[Random.Range(0, puntos.Count)];
                Instantiate(plantilla, punto.Posicion, punto.Rotacion).SetActive(true);
            }
        }
    }

    public void AsociarDosier(DosierRecogida dosier)
    {
        dosierActivador = dosier;
        activarCon = ModoActivacion.DosierEspecifico;
    }

    private void Activar(DosierRecogida dosier)
    {
        if (OpcionesJuego.Demonio || activada || enemigo == null) return;
        if (activarCon == ModoActivacion.DosierEspecifico && dosier != dosierActivador) return;
        activada = true;
        StartCoroutine(AparecerPorTandas(dosier));
    }

    private IEnumerator AparecerPorTandas(DosierRecogida dosier, bool demonio = false)
    {
        int minimo = Mathf.Max(1, minimoPorTanda);
        int maximo = Mathf.Max(minimo, maximoPorTanda);
        int generados = 0;
        enemigo.TryGetComponent(out NavMeshAgent agente);
        float altura = agente != null ? agente.baseOffset : 0f;
        var filtro = new NavMeshQueryFilter
        {
            agentTypeID = agente != null ? agente.agentTypeID : 0,
            areaMask = agente != null ? agente.areaMask : NavMesh.AllAreas
        };
        var espera = new WaitForSeconds(Mathf.Max(0.1f, segundosEntreTandas));
        bool avisoEmitido = false;

        if (demonio) yield return new WaitForSeconds(5f);
        while (demonio || (dosier != null && dosier.EstaTransportado &&
               (totalEnemigos == 0 || generados < totalEnemigos)))
        {
            int cantidad = Random.Range(minimo, maximo + 1);
            if (!demonio && totalEnemigos > 0) cantidad = Mathf.Min(cantidad, totalEnemigos - generados);
            if (!demonio && MiradaJugador.Instancia != null)
                MiradaJugador.Instancia.RevisarCuposEnemigos();
            int antesDeLaTanda = generados;
            for (int i = 0; i < cantidad; i++)
            {
                if (!demonio && Enemigo.ContarActivos(gameObject.scene) >= Enemigo.LimiteActivos) break;
                if (!BuscarPosicion(filtro, out Vector3 posicion))
                {
                    if (!avisoEmitido)
                        Debug.LogWarning($"La caja '{name}' no encontró suelo en el NavMesh. Volverá a buscar en la siguiente tanda.", this);
                    avisoEmitido = true;
                    break;
                }
                avisoEmitido = false;
                Instantiate(enemigo, posicion + Vector3.up * altura,
                    Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                if (!demonio) generados++;
            }
            if (!demonio) PuntoExtraccion.Instancia?.RegistrarRefuerzos(generados - antesDeLaTanda);
            yield return espera;
        }
    }

    private bool BuscarPosicion(NavMeshQueryFilter filtro, out Vector3 posicion)
    {
        Vector3 mitad = volumen.size * 0.5f;
        mitad.y += Mathf.Max(0f, margenVertical);
        float radio = Mathf.Max(2f, transform.TransformVector(Vector3.up * mitad.y).magnitude);

        for (int i = 0; i < 16; i++)
        {
            Vector3 muestra = volumen.center + new Vector3(
                Random.Range(-mitad.x, mitad.x), 0f, Random.Range(-mitad.z, mitad.z));
            if (ProyectarAlNavMesh(muestra, mitad, radio, filtro, out posicion)) return true;
        }

        // Las muestras fijas cubren el centro y los bordes aunque fallen los intentos aleatorios.
        for (int z = -1; z <= 1; z++)
        for (int x = -1; x <= 1; x++)
        {
            Vector3 muestra = volumen.center + new Vector3(x * mitad.x * 0.9f, 0f, z * mitad.z * 0.9f);
            if (ProyectarAlNavMesh(muestra, mitad, radio, filtro, out posicion)) return true;
        }

        posicion = default;
        return false;
    }

    private bool ProyectarAlNavMesh(Vector3 muestra, Vector3 mitad, float radio, NavMeshQueryFilter filtro,
        out Vector3 posicion)
    {
        posicion = default;
        if (!NavMesh.SamplePosition(transform.TransformPoint(muestra), out NavMeshHit punto, radio, filtro))
            return false;

        Vector3 local = transform.InverseTransformPoint(punto.position) - volumen.center;
        if (Mathf.Abs(local.x) > mitad.x || Mathf.Abs(local.y) > mitad.y || Mathf.Abs(local.z) > mitad.z)
            return false;

        posicion = punto.position;
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider caja = GetComponent<BoxCollider>();
        if (caja == null) return;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(caja.center, caja.size);
    }
}
