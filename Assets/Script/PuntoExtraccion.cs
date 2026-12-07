using UnityEngine;

/// <summary>Mission extraction point that accepts and places recovered dossiers.</summary>
[RequireComponent(typeof(BoxCollider))]
public sealed class PuntoExtraccion : MonoBehaviour
{
    private const int MaximoEnemigosIniciales = 2000;

    [Header("Punto de extracción")]
    [Range(0, MaximoEnemigosIniciales)]
    [Tooltip("Cantidad de enemigos que hay que eliminar para completar este objetivo.")]
    public int enemigosRequeridos = 25;
    [Range(0, 6)]
    [Tooltip("Cantidad de dosieres que se deben entregar en este punto de extracción.")]
    public int dosieresRequeridos = 4;
    [Tooltip("Cada punto es el espacio donde se coloca el siguiente dosier entregado.")]
    public Transform[] puntosEntrega = new Transform[4];
    [TextArea] [SerializeField] private string mensajeEntrega = "Dosier entregado";
    [Min(0f)] [SerializeField] private float duracionMensaje = 4f;
    [SerializeField] private bool mostrarDosierEntregado = true;
    [Min(0.1f)] [SerializeField] private float tamanoMarcador = 0.75f;
    private int siguientePuntoEntrega;
    private int enemigosEliminados;
    private bool victoriaActivada;
    private bool extraccionDesbloqueada;

    public static PuntoExtraccion Instancia { get; private set; }
    public PuntajeMision Puntaje { get; private set; }
    public int EnemigosRequeridos => enemigosRequeridos;
    public int EnemigosEliminados => enemigosEliminados;
    public int DosieresRequeridos => dosieresRequeridos;

    private void Awake()
    {
        dosieresRequeridos = Mathf.Clamp(dosieresRequeridos, 0, 6);
        enemigosRequeridos = Mathf.Clamp(enemigosRequeridos, 0, MaximoEnemigosIniciales);
        Puntaje = gameObject.AddComponent<PuntajeMision>();
        Instancia = this;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    private void Start()
    {
        if (GestorInterfaz.Instancia != null) GestorInterfaz.Instancia.ConfigurarObjetivos(enemigosRequeridos, dosieresRequeridos);
        EvaluarProgresoMision();
    }

    private void Reset()
    {
        BoxCollider activador = GetComponent<BoxCollider>();
        activador.isTrigger = true;
        activador.size = new Vector3(6f, 4f, 6f);
    }

    private void OnTriggerEnter(Collider otro)
    {
        IntentarEntregar(otro);
        ComprobarLlegadaExtraccion(otro);
    }

    private void OnTriggerStay(Collider otro)
    {
        IntentarEntregar(otro);
        ComprobarLlegadaExtraccion(otro);
    }

    private void IntentarEntregar(Collider otro)
    {
        if (dosieresRequeridos < 1 || extraccionDesbloqueada || victoriaActivada) return;
        if (otro.GetComponentInParent<MovimientoJugador>() == null) return;
        DosierRecogida dosier = DosierRecogida.DosierTransportado;
        if (dosier == null || !dosier.EstaTransportado) return;
        if (puntosEntrega == null || siguientePuntoEntrega >= dosieresRequeridos || siguientePuntoEntrega >= puntosEntrega.Length) return;
        Transform punto = puntosEntrega[siguientePuntoEntrega];
        if (punto == null) return;

        dosier.EntregarEn(punto.position, mostrarDosierEntregado);
        siguientePuntoEntrega++;
        if (GestorInterfaz.Instancia != null) GestorInterfaz.Instancia.RegistrarDosierRecuperado();
        Sprite icono = DosierIcono.Crear();
        bool mostradoPorInterfaz = GestorInterfaz.Instancia != null &&
            GestorInterfaz.Instancia.MostrarMensajeDosier(icono, mensajeEntrega, duracionMensaje);
        if (!mostradoPorInterfaz) DosierAvisoRecogida.Mostrar(icono, mensajeEntrega, duracionMensaje);
        EvaluarProgresoMision();
        ComprobarLlegadaExtraccion(otro);
    }

    public void RegistrarRefuerzos(int cantidad)
    {
        if (victoriaActivada || cantidad <= 0) return;
        enemigosRequeridos += cantidad;
        if (GestorInterfaz.Instancia != null)
            GestorInterfaz.Instancia.ConfigurarObjetivos(enemigosRequeridos, dosieresRequeridos);
        EvaluarProgresoMision();
    }

    public void RegistrarEnemigoEliminado()
    {
        if (victoriaActivada) return;
        enemigosEliminados = Mathf.Min(enemigosEliminados + 1, enemigosRequeridos);
        EvaluarProgresoMision();
        if (GestorInterfaz.Instancia != null) GestorInterfaz.Instancia.ActualizarListaObjetivos();
    }

    private void EvaluarProgresoMision()
    {
        bool enemigosListos = enemigosEliminados >= enemigosRequeridos;
        bool dosieresListos = dosieresRequeridos == 0 || siguientePuntoEntrega >= dosieresRequeridos;
        bool objetivosListos = enemigosListos && dosieresListos;
        extraccionDesbloqueada = objetivosListos;
    }

    private void ComprobarLlegadaExtraccion(Collider otro)
    {
        if (!extraccionDesbloqueada || victoriaActivada) return;
        if (otro.GetComponentInParent<MovimientoJugador>() == null) return;

        victoriaActivada = true;
        Puntaje.CompletarMision();
        if (GestorInterfaz.Instancia != null) GestorInterfaz.Instancia.MostrarInterfazVictoria();
        else Debug.LogWarning("No se encontró el gestor de interfaz para mostrar la pantalla de victoria.", this);
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarDosierEntregado || puntosEntrega == null) return;
        Gizmos.color = new Color(0.1f, 0.85f, 1f, 0.9f);
        Vector3 tamano = Vector3.one * tamanoMarcador;
        foreach (Transform punto in puntosEntrega)
            if (punto != null) Gizmos.DrawWireCube(punto.position, tamano);
    }
}
