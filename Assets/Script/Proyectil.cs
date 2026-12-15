using UnityEngine;

public class Proyectil : MonoBehaviour
{
    private const float MargenBalaCercana = 0.4f;
    [SerializeField] private float velocidad = 15f;
    [SerializeField] private float duracion = 4f;
    [SerializeField, Min(0)] private int danio = ClasesEnemigo.DanioEstandar;
    public int Danio => danio;
    internal bool DisparadoPorEnemigo { get; private set; }

    private Rigidbody cuerpoRigido;
    private VidaJugador objetivo;
    private Collider colisionadorObjetivo;
    private Vector3 posicionAnterior;
    private bool impactoResuelto;
    private bool pasoCercanoEvaluado;

    public void ConfigurarDisparo(float cantidad, VidaJugador jugador, Collider colisionador, bool disparoDeAviso, Enemigo tirador)
    {
        DisparadoPorEnemigo = true;
        if (TryGetComponent(out Collider bala))
        {
            foreach (Collider propio in tirador.GetComponentsInChildren<Collider>())
                Physics.IgnoreCollision(bala, propio);
        }

        if (disparoDeAviso)
        {
            danio = 0;
            impactoResuelto = true;
            if (colisionador != null && bala != null)
                Physics.IgnoreCollision(bala, colisionador);
            return;
        }

        danio = Mathf.Max(0, Mathf.RoundToInt(cantidad));
        objetivo = jugador;
        colisionadorObjetivo = colisionador;
    }

    void Start()
    {
        cuerpoRigido = GetComponent<Rigidbody>();
        posicionAnterior = cuerpoRigido.position;
        cuerpoRigido.linearVelocity = -transform.right * velocidad;
        Destroy(gameObject, duracion);
    }

    private void FixedUpdate()
    {
        if (cuerpoRigido == null || impactoResuelto || pasoCercanoEvaluado || objetivo == null || colisionadorObjetivo == null)
            return;

        Vector3 anterior = posicionAnterior;
        posicionAnterior = cuerpoRigido.position;
        if (objetivo.ProbabilidadRecibirBalaCercana <= 0f) return;

        // Examina el tramo ya recorrido para dar prioridad a los impactos físicos.
        Vector3 tramo = posicionAnterior - anterior;
        float largoCuadrado = tramo.sqrMagnitude;
        if (largoCuadrado <= 0f) return;
        Vector3 centro = colisionadorObjetivo.bounds.center;
        float avance = Vector3.Dot(centro - anterior, tramo) / largoCuadrado;
        if (avance < 0f || avance > 1f) return;

        Vector3 paso = anterior + tramo * avance;
        Vector3 superficie = colisionadorObjetivo.ClosestPoint(paso);
        float distanciaCuadrada = (superficie - paso).sqrMagnitude;
        if (distanciaCuadrada <= 0f || distanciaCuadrada > MargenBalaCercana * MargenBalaCercana) return;
        if (Physics.Linecast(paso, centro, out RaycastHit impacto, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && impacto.collider != colisionadorObjetivo)
            return;

        pasoCercanoEvaluado = true;
        if (!objetivo.RecibirBala(danio, pasoCerca: true)) return;
        impactoResuelto = true;
        Destroy(gameObject);
    }

    internal void Impactar(VidaJugador jugador)
    {
        if (impactoResuelto) return;
        impactoResuelto = true;
        jugador.RecibirBala(danio, pasoCerca: false);
    }

    void OnCollisionEnter(Collision collision)
    {
        Destroy(gameObject);
    }
}
