using UnityEngine;
using UnityEngine.AI;
using System.Linq;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using Unity.Profiling;

public class Enemigo : MonoBehaviour
{
    public int vida = 100;

    [SerializeField] private GameObject prefabricadoProyectil;
    public Transform puntoGeneracionProyectil;
    [SerializeField] private GameObject fogonazoArma;
    [SerializeField] private float dispersion;
    public float frecuenciaDisparo;
    private float ultimoDisparoEn = 0f;
    private bool primerDisparo = true;
    [SerializeField] private Material materialImpacto;
    [Header("Botin")]
    [Range(0f, 1f)] [SerializeField] private float probabilidadSoltarCaja = 0.25f;

    public AudioClip sonidoDisparo;
    private Renderer renderizador;
    private Material materialOriginal;
    private float restaurarMaterialEn;

    [Header("Percepción y navegación")]
    [SerializeField] private int indicePuntoActual = 0;
    [SerializeField] private Vector3 objetivoActual;
    [SerializeField] private float distanciaCambioObjetivo;
    [SerializeField] private float tiempoInactivo = 5f;
    [SerializeField] private float distanciaAtaque = 11f;
    [SerializeField] private float distanciaMaximaVision = 23f;
    [SerializeField] private float vidaMinimaPersecucion = 30f;
    [SerializeField, Range(1f, 360f)] private float anguloVision = 120f;
    [SerializeField, Min(0f)] private float radioAlertaCercana = 2.5f;
    [SerializeField, Min(0f)] private float segundosBusqueda = 5f;
    [SerializeField, Min(0f)] private float preparacionDisparo = 0.25f;
    [SerializeField, Min(0f)] private float radioAvisoAliados = 14f;
    [SerializeField, Min(0f)] private float radioAlertaPorBaja = 12f;
    [SerializeField, Min(0f)] private float segundosInvestigarBaja = 8f;

    private const float IntervaloRuta = 0.2f;
    private const float IntervaloPercepcionCercana = 0.1f;
    private const float IntervaloPercepcionLejana = 0.25f;
    private const float IntervaloLineaDeTiro = 0.12f;
    private const float MargenDistanciaAtaque = 1f;
    private static readonly ProfilerMarker perfilPercepcion = new ProfilerMarker("Robots.Percepcion");
    private static readonly ProfilerMarker perfilLineaDeTiro = new ProfilerMarker("Robots.LineaDeTiro");
    private static readonly RaycastHit[] impactosVision = new RaycastHit[16];
    private static readonly Collider[] vecinosDeFlanqueo = new Collider[32];
    internal const int LimiteActivos = 20;
    private static readonly List<Enemigo> enemigos = new List<Enemigo>();
    private static readonly List<Enemigo> reservas = new List<Enemigo>();
    private static readonly List<Enemigo> candidatosAReserva = new List<Enemigo>();
    private const float IntervaloCupos = 0.2f;
    private const float DistanciaAnticipacion = 14f;
    private const float MargenIntercambio = 7f;
    private static float proximaRevisionCupos;
    private static int escenaRevisada = int.MinValue;
    private static bool hayReservas;
    private static bool cuposPendientes;
    private bool enReserva;
    private float alertaPorDisparoHasta;
    private float anguloFlanqueo;
    private const float MargenVision = 1.25f;

    [SerializeField] private Transform[] puntosPatrulla;
    private float contadorTiempoInactivo;
    private Transform transformacionJugador;
    private Collider colisionadorJugador;
    private VidaJugador vidaJugador;
    private bool puedeVerJugador;
    private float proximaPercepcion;
    private float desfasePercepcion;
    private float proximaLineaDeTiro;
    private bool lineaDeTiroDespejada;
    private Vector3 ultimaPosicionConocidaJugador;
    private float ultimaVezVisto = float.NegativeInfinity;
    private float disparoHabilitadoEn;
    private bool rutaPatrullaSolicitada;
    private float proximoAviso;
    private bool avisoAliadoActivo;
    private int ladoBusqueda;
    private Vector3 direccionFlanqueo;
    private Vector3 destinoBusquedaSolicitado;
    private Vector3 destinoPersecucionSolicitado;
    private Vector3 posicionBaja;
    private float investigarBajaHasta;

    private NavMeshAgent agenteNavegacion;
    private int sentidoLateral;
    private bool cuerpoOriginalmenteCinematico;
    private DosierRecogida dosierRastreado;
    private bool visionRegistrada;
    private int indiceRastro;
    private int versionRastro = -1;
    private float proximaRutaVisual;
    private bool siguiendoPunto;
    private NavMeshPath rutaRastro;
    private NavMeshPath rutaBusqueda;
    private bool estadisticasOriginalesGuardadas;
    private int vidaOriginal;
    private float velocidadOriginal, dispersionOriginal, frecuenciaOriginal, distanciaAtaqueOriginal, distanciaVisionOriginal, vidaPersecucionOriginal;
    private float danioDisparo = ClasesEnemigo.DanioEstandar;

    public enum EstadoEnemigo
    {
        EsperarInactivo, Patrullar, Perseguir, Atacar, RastrearDosier, BuscarUltimaPosicion, BuscarTiro, InvestigarBaja
    }
    [SerializeField] private EstadoEnemigo estado = EstadoEnemigo.EsperarInactivo;

    private Rigidbody cuerpoRigido;
    private float Dificultad => OpcionesJuego.Demonio ? 1f : PuntoExtraccion.Instancia != null
        ? PuntoExtraccion.Instancia.Puntaje.DificultadAdaptativa
        : 0f;

    private void Awake()
    {
        enemigos.Add(this);
        cuposPendientes = true;
    }

    private void OnDestroy()
    {
        enemigos.Remove(this);
        cuposPendientes = true;
    }

    internal static int ContarActivos(Scene escena)
    {
        int total = 0;
        foreach (Enemigo enemigo in enemigos)
            if (enemigo.gameObject.scene == escena && enemigo.isActiveAndEnabled && enemigo.vida > 0)
                total++;
        return total;
    }

    internal static void ActualizarCupos(Transform jugador, Camera vista = null, Vector3 velocidad = default)
    {
        if (OpcionesJuego.Demonio) return;

        Scene escena = jugador.gameObject.scene;
        bool primeraRevision = escena.handle != escenaRevisada;
        if (!primeraRevision && !cuposPendientes &&
            (!hayReservas || vista == null || Time.time < proximaRevisionCupos)) return;

        escenaRevisada = escena.handle;
        proximaRevisionCupos = Time.time + IntervaloCupos;
        cuposPendientes = false;
        Vector3 origen = jugador.position;
        Vector3 avance = Vector3.ProjectOnPlane(velocidad, Vector3.up);
        Vector3 zonaProxima = origen + Vector3.ClampMagnitude(avance * 1.8f, DistanciaAnticipacion);

        reservas.Clear();
        candidatosAReserva.Clear();
        foreach (Enemigo enemigo in enemigos)
        {
            if (enemigo.gameObject.scene != escena || enemigo.vida <= 0) continue;
            if (enemigo.enReserva) reservas.Add(enemigo);
            else if (enemigo.isActiveAndEnabled) candidatosAReserva.Add(enemigo);
        }

        int activos = candidatosAReserva.Count;
        if (activos > LimiteActivos || (reservas.Count > 0 && vista != null))
            candidatosAReserva.Sort((a, b) => DistanciaAlJugador(b, zonaProxima, origen)
                .CompareTo(DistanciaAlJugador(a, zonaProxima, origen)));

        int siguienteLejano = 0;
        while (activos > LimiteActivos)
        {
            Enemigo lejano = candidatosAReserva[siguienteLejano++];
            lejano.CambiarReserva(true);
            reservas.Add(lejano);
            activos--;
        }

        reservas.Sort((a, b) => DistanciaAlJugador(a, zonaProxima, origen)
            .CompareTo(DistanciaAlJugador(b, zonaProxima, origen)));
        hayReservas = false;
        foreach (Enemigo cercano in reservas)
        {
            if (vista != null && cercano.VisibleDesde(vista))
            {
                hayReservas = true;
                continue;
            }

            if (activos < LimiteActivos)
            {
                cercano.CambiarReserva(false);
                activos++;
                continue;
            }

            hayReservas = true;
            if (primeraRevision || vista == null || avance.sqrMagnitude < 0.25f) continue;

            float distanciaCercano = DistanciaAlJugador(cercano, zonaProxima, origen);
            while (siguienteLejano < candidatosAReserva.Count)
            {
                Enemigo lejano = candidatosAReserva[siguienteLejano];
                float distanciaLejano = DistanciaAlJugador(lejano, zonaProxima, origen);
                if (distanciaLejano - distanciaCercano < MargenIntercambio) break;

                siguienteLejano++;
                if ((lejano.transform.position - origen).sqrMagnitude < 12f * 12f ||
                    lejano.VisibleDesde(vista)) continue;

                lejano.CambiarReserva(true);
                cercano.CambiarReserva(false);
                break;
            }
        }

        reservas.Clear();
        candidatosAReserva.Clear();
    }

    private static float DistanciaAlJugador(Enemigo enemigo, Vector3 zonaProxima, Vector3 origen) =>
        Mathf.Min(Vector3.Distance(enemigo.transform.position, origen),
            Vector3.Distance(enemigo.transform.position, zonaProxima));

    private void CambiarReserva(bool reservar)
    {
        enReserva = reservar;
        gameObject.SetActive(!reservar);
    }

    private bool VisibleDesde(Camera vista)
    {
        // Comprueba torso y cabeza con margen alrededor de la imagen para evitar cambios en los bordes.
        return PuntoVisible(vista, transform.position + Vector3.up * 0.55f) ||
            PuntoVisible(vista, transform.position + Vector3.up * 1.5f);
    }

    private bool PuntoVisible(Camera vista, Vector3 punto)
    {
        Vector3 pantalla = vista.WorldToViewportPoint(punto);
        if (pantalla.z <= 0f || pantalla.x < -0.10f || pantalla.x > 1.10f ||
            pantalla.y < -0.10f || pantalla.y > 1.10f) return false;

        return !Physics.Linecast(vista.transform.position, punto, out RaycastHit impacto,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            impacto.transform == transform || impacto.transform.IsChildOf(transform);
    }

    void Start()
    {
        CapturarEstadisticasOriginales();
        cuerpoRigido = GetComponent<Rigidbody>();
        cuerpoOriginalmenteCinematico = cuerpoRigido != null && cuerpoRigido.isKinematic;
        renderizador = GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.enabled);

        agenteNavegacion = GetComponent<NavMeshAgent>();
        if (agenteNavegacion != null)
        {
            agenteNavegacion.avoidancePriority = Random.Range(20, 80);
            agenteNavegacion.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            if (TryGetComponent(out CapsuleCollider capsula))
                agenteNavegacion.radius = Mathf.Max(agenteNavegacion.radius, capsula.radius);
        }
        sentidoLateral = Random.value < 0.5f ? -1 : 1;
        anguloFlanqueo = Random.Range(25f, 85f) * sentidoLateral;
        ladoBusqueda = Random.Range(-1, 2);
        desfasePercepcion = Random.Range(0.95f, 1.05f);
        proximaPercepcion = Time.time + Random.Range(0f, IntervaloPercepcionCercana);
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null)
        {
            transformacionJugador = playerObject.transform;
            colisionadorJugador = playerObject.GetComponent<Collider>();
            vidaJugador = playerObject.GetComponent<VidaJugador>();
        }
        if (OpcionesJuego.Demonio) primerDisparo = false;
        contadorTiempoInactivo = Random.Range(0f, Mathf.Min(1f, tiempoInactivo));

        GameObject patrolPointParent = GameObject.FindWithTag("PatrolPoint");
        puntosPatrulla = patrolPointParent != null
            ? patrolPointParent.GetComponentsInChildren<Transform>().Where(t => t != patrolPointParent.transform).ToArray()
            : new Transform[0];
        if (puntosPatrulla.Length > 0)
        {
            indicePuntoActual = Mathf.Clamp(indicePuntoActual, 0, puntosPatrulla.Length - 1);
            objetivoActual = puntosPatrulla[indicePuntoActual].position;
        }
        if (agenteNavegacion == null) Debug.LogWarning($"Enemy '{name}' has no NavMeshAgent; AI movement is disabled.", this);
        if (transformacionJugador == null) Debug.LogWarning($"Enemy '{name}' could not find an object tagged Player.", this);

    }

    private void CapturarEstadisticasOriginales()
    {
        if (estadisticasOriginalesGuardadas) return;
        vidaOriginal = vida;
        dispersionOriginal = dispersion;
        frecuenciaOriginal = frecuenciaDisparo;
        distanciaAtaqueOriginal = distanciaAtaque;
        distanciaVisionOriginal = distanciaMaximaVision;
        vidaPersecucionOriginal = vidaMinimaPersecucion;
        agenteNavegacion = GetComponent<NavMeshAgent>();
        velocidadOriginal = agenteNavegacion != null ? agenteNavegacion.speed : 2.5f;
        estadisticasOriginalesGuardadas = true;
    }

    public void AplicarEstadisticas(ClasesEnemigo clase)
    {
        if (clase == null) return;
        CapturarEstadisticasOriginales();
        vida = clase.vidaMaxima;
        danioDisparo = Mathf.Clamp(clase.danioPorDisparo, ClasesEnemigo.DanioMinimo, ClasesEnemigo.DanioMaximo);
        dispersion = clase.dispersion;
        frecuenciaDisparo = clase.frecuenciaDisparo;
        distanciaAtaque = clase.distanciaAtaque;
        distanciaMaximaVision = clase.distanciaMaximaVision;
        vidaMinimaPersecucion = clase.vidaMinimaPersecucion;
        if (agenteNavegacion != null) agenteNavegacion.speed = clase.velocidadMovimiento;
    }

    public void RestaurarEstadisticasOriginales()
    {
        CapturarEstadisticasOriginales();
        vida = vidaOriginal;
        danioDisparo = ClasesEnemigo.DanioEstandar;
        dispersion = dispersionOriginal;
        frecuenciaDisparo = frecuenciaOriginal;
        distanciaAtaque = distanciaAtaqueOriginal;
        distanciaMaximaVision = distanciaVisionOriginal;
        vidaMinimaPersecucion = vidaPersecucionOriginal;
        if (agenteNavegacion != null) agenteNavegacion.speed = velocidadOriginal;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Damage")) return;
        if (collision.gameObject.TryGetComponent(out Proyectil proyectil) &&
            (proyectil.DisparadoPorEnemigo || proyectil.Danio == 0)) return;
        RecibirDanio(10);
    }

    public void RecibirDanio(int cantidad)
    {
        if (vida <= 0 || cantidad <= 0) return;
        if (transformacionJugador != null)
        {
            AlertarPorDisparo(transformacionJugador.position);
            if (!OpcionesJuego.Demonio) DifundirAvisoAliados(porBaja: false, porDisparo: true);
        }
        float dificultad = Dificultad;
        float multiplicador = dificultad < 0f ? 1f - 0.35f * dificultad : 1f - 0.15f * dificultad;
        vida -= Mathf.Max(1, Mathf.RoundToInt(cantidad * multiplicador));
        if (vida <= 0) Morir();
        else if (renderizador != null && materialImpacto != null)
        {
            if (restaurarMaterialEn == 0f)
            {
                materialOriginal = renderizador.sharedMaterial;
                renderizador.sharedMaterial = materialImpacto;
            }
            restaurarMaterialEn = Time.time + 0.1f;
        }
    }

    void Morir()
    {
        cuposPendientes = true;
        if (!OpcionesJuego.Demonio) DifundirAvisoAliados(porBaja: true);
        PuntoExtraccion extraccion = PuntoExtraccion.Instancia;
        if (extraccion != null)
        {
            extraccion.Puntaje.EliminarRobot();
            extraccion.RegistrarEnemigoEliminado();
        }
        else if (GestorInterfaz.Instancia != null)
            GestorInterfaz.Instancia.RegistrarEnemigoEliminado();
        SoltarBotin();
        Destroy(gameObject);
    }

    private void SoltarBotin()
    {
        VidaJugador jugador = vidaJugador != null ? vidaJugador : FindAnyObjectByType<VidaJugador>();
        float probabilidadSalud = jugador != null ? jugador.ProbabilidadBotinSalud() : 0f;
        DisparoJugador disparo = jugador != null ? jugador.GetComponent<DisparoJugador>() : null;
        float probabilidadMunicion = disparo != null ? disparo.ProbabilidadBotinMunicion() : 0f;

        bool soltarSalud;
        bool soltarMunicion;
        if (probabilidadSalud > 0f || probabilidadMunicion > 0f)
        {
            soltarSalud = probabilidadSalud > 0f && Random.value < probabilidadSalud;
            soltarMunicion = probabilidadMunicion > 0f && Random.value < probabilidadMunicion;
        }
        else
        {
            float probabilidadBotin = Mathf.Clamp01(probabilidadSoltarCaja + Mathf.Max(0f, -Dificultad) * 0.45f);
            if (Random.value >= probabilidadBotin) return;
            soltarSalud = Random.value < 0.5f;
            soltarMunicion = !soltarSalud;
        }

        Vector3 posicion = transform.position + Vector3.up * 0.35f;
        Vector3 separacion = soltarSalud && soltarMunicion ? transform.right * 0.24f : Vector3.zero;
        if (soltarSalud) CajaBotinEnemigo.Crear(posicion - separacion, salud: true);
        if (soltarMunicion) CajaBotinEnemigo.Crear(posicion + separacion, salud: false);
    }

    private void RestaurarMaterial()
    {
        if (restaurarMaterialEn == 0f) return;
        if (renderizador != null && renderizador.sharedMaterial == materialImpacto)
            renderizador.sharedMaterial = materialOriginal;
        restaurarMaterialEn = 0f;
    }

    void Update()
    {
        if (restaurarMaterialEn > 0f && Time.time >= restaurarMaterialEn) RestaurarMaterial();
        if (vida <= 0 || transformacionJugador == null || Time.timeScale <= 0f) return;
        ActualizarPercepcion();
        bool puedeNavegar = agenteNavegacion != null && agenteNavegacion.isOnNavMesh;
        // El agente dirige el movimiento sobre el NavMesh y la física actúa cuando queda fuera.
        if (cuerpoRigido != null && !cuerpoOriginalmenteCinematico && cuerpoRigido.isKinematic != puedeNavegar)
            cuerpoRigido.isKinematic = puedeNavegar;
        ActualizarDosier(puedeNavegar);

        if (OpcionesJuego.Demonio)
        {
            ultimaPosicionConocidaJugador = transformacionJugador.position;
            EnfrentarJugador(puedeNavegar);
        }
        else if (puedeVerJugador || Time.time < alertaPorDisparoHasta)
        {
            EnfrentarJugador(puedeNavegar);
        }
        else if (avisoAliadoActivo && Time.time - ultimaVezVisto < segundosBusqueda)
        {
            BuscarUltimaPosicion(puedeNavegar);
        }
        else if (Time.time < investigarBajaHasta && Time.time - ultimaVezVisto >= segundosBusqueda)
        {
            InvestigarBaja(puedeNavegar);
        }
        else if (puedeNavegar && dosierRastreado != null && dosierRastreado.PuntosRastro.Count > 0)
        {
            SeguirRastro();
        }
        else if (Time.time - ultimaVezVisto < segundosBusqueda)
        {
            BuscarUltimaPosicion(puedeNavegar);
        }
        else
        {
            ActualizarPatrulla(puedeNavegar);
        }
    }

    private void ActualizarPercepcion()
    {
        float tiempo = Time.time;
        if (tiempo < proximaPercepcion) return;

        using var medicion = perfilPercepcion.Auto();
        Vector3 origen = transform.position + Vector3.up * 0.35f;
        Vector3 direccion = PosicionParaApuntar - origen;
        float distanciaCuadrada = direccion.sqrMagnitude;
        float alcanceVision = distanciaMaximaVision * MargenVision;
        bool dentroDeAlcance = distanciaCuadrada <= alcanceVision * alcanceVision;
        float intervalo = dentroDeAlcance ? IntervaloPercepcionCercana : IntervaloPercepcionLejana;
        proximaPercepcion = tiempo + intervalo * desfasePercepcion;
        puedeVerJugador = dentroDeAlcance && DetectarJugador(origen, direccion, distanciaCuadrada);
        if (!puedeVerJugador)
        {
            proximaLineaDeTiro = 0f;
            return;
        }

        ultimaPosicionConocidaJugador = transformacionJugador.position;
        ultimaVezVisto = tiempo;
        avisoAliadoActivo = false;
        investigarBajaHasta = 0f;
        direccionFlanqueo = Vector3.zero;
        if (!OpcionesJuego.Demonio) AvisarAliados();
    }

    private void AvisarAliados()
    {
        if (radioAvisoAliados <= 0f || Time.time < proximoAviso) return;
        proximoAviso = Time.time + Random.Range(2f, 3f);
        DifundirAvisoAliados(porBaja: false);
    }

    private void DifundirAvisoAliados(bool porBaja, bool porDisparo = false)
    {
        float radio = porBaja ? radioAlertaPorBaja : radioAvisoAliados;
        if (radio <= 0f) return;

        Vector3 origen = transform.position;
        Vector3 lateral = Vector3.Cross(Vector3.up, ultimaPosicionConocidaJugador - origen).normalized;
        foreach (Enemigo aliado in enemigos)
        {
            if (aliado == this || !aliado.isActiveAndEnabled || aliado.vida <= 0 ||
                aliado.gameObject.scene != gameObject.scene ||
                (aliado.transform.position - origen).sqrMagnitude > radio * radio) continue;
            if (porDisparo) aliado.AlertarPorDisparo(ultimaPosicionConocidaJugador);
            else if (porBaja) aliado.RecibirAvisoBaja(origen);
            else aliado.RecibirAviso(ultimaPosicionConocidaJugador, lateral);
        }
    }

    private void AlertarPorDisparo(Vector3 posicion)
    {
        ultimaPosicionConocidaJugador = posicion;
        ultimaVezVisto = Time.time;
        alertaPorDisparoHasta = Time.time + segundosBusqueda;
        proximaPercepcion = 0f;
        proximaLineaDeTiro = 0f;
        disparoHabilitadoEn = Time.time;
        primerDisparo = false;
    }

    private void RecibirAviso(Vector3 posicion, Vector3 lateral)
    {
        if (puedeVerJugador) return;
        ultimaPosicionConocidaJugador = posicion;
        ultimaVezVisto = Time.time;
        avisoAliadoActivo = true;
        direccionFlanqueo = lateral * ladoBusqueda;
    }

    private void RecibirAvisoBaja(Vector3 posicion)
    {
        if (puedeVerJugador || segundosInvestigarBaja <= 0f) return;
        if (estado == EstadoEnemigo.InvestigarBaja && posicionBaja != posicion)
            proximaRutaVisual = 0f;
        posicionBaja = posicion;
        investigarBajaHasta = Time.time + segundosInvestigarBaja;
    }

    private void InvestigarBaja(bool puedeNavegar)
    {
        CambiarEstado(EstadoEnemigo.InvestigarBaja, puedeNavegar);
        if (puedeNavegar && proximaRutaVisual == 0f)
        {
            proximaRutaVisual = Time.time + IntervaloRuta;
            Vector3 lateral = Vector3.Cross(Vector3.up, posicionBaja - transform.position).normalized;
            if (ladoBusqueda == 0 || !SolicitarRutaBusqueda(posicionBaja + lateral * (2f * ladoBusqueda)))
                SolicitarRutaBusqueda(posicionBaja);
        }

        RevisarAlrededor(puedeNavegar);
    }

    private void ActualizarDosier(bool puedeNavegar)
    {
        DosierRecogida actual = DosierRecogida.DosierTransportado;
        if (dosierRastreado != actual)
        {
            if (dosierRastreado != null && visionRegistrada) dosierRastreado.RegistrarVision(this, false);
            dosierRastreado = actual;
            visionRegistrada = false;
            ReiniciarRastro(puedeNavegar);
            versionRastro = -1;
        }
        if (actual == null) return;

        if (visionRegistrada != puedeVerJugador)
        {
            actual.RegistrarVision(this, puedeVerJugador);
            visionRegistrada = puedeVerJugador;
        }
        if (versionRastro != actual.VersionRastro)
        {
            versionRastro = actual.VersionRastro;
            ReiniciarRastro(puedeNavegar);
        }
    }

    private void SeguirRastro()
    {
        CambiarEstado(EstadoEnemigo.RastrearDosier, true);

        if (siguiendoPunto)
        {
            if (agenteNavegacion.pathPending) return;
            if (agenteNavegacion.hasPath &&
                agenteNavegacion.pathStatus == NavMeshPathStatus.PathComplete &&
                agenteNavegacion.remainingDistance > Mathf.Max(0.7f, agenteNavegacion.stoppingDistance))
                return;

            agenteNavegacion.ResetPath();
            indiceRastro++;
            siguiendoPunto = false;
        }

        if (indiceRastro >= dosierRastreado.PuntosRastro.Count)
        {
            transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            return;
        }
        rutaRastro ??= new NavMeshPath();
        Vector3 objetivo = dosierRastreado.PuntosRastro[indiceRastro];
        if (agenteNavegacion.CalculatePath(objetivo, rutaRastro) &&
            rutaRastro.status == NavMeshPathStatus.PathComplete && agenteNavegacion.SetPath(rutaRastro))
            siguiendoPunto = true;
        else
            indiceRastro++;
    }

    private void ReiniciarRastro(bool puedeNavegar)
    {
        if (puedeNavegar && estado == EstadoEnemigo.RastrearDosier) agenteNavegacion.ResetPath();
        indiceRastro = 0;
        siguiendoPunto = false;
    }

    private void OnDisable()
    {
        if (dosierRastreado != null && visionRegistrada) dosierRastreado.RegistrarVision(this, false);
        visionRegistrada = false;
        puedeVerJugador = false;
        proximaPercepcion = 0f;
        proximaLineaDeTiro = 0f;
        RestaurarMaterial();
    }

    private Vector3 PosicionParaApuntar => colisionadorJugador != null
        ? colisionadorJugador.bounds.center
        : transformacionJugador.position;

    private bool DetectarJugador(Vector3 origen, Vector3 direccion, float distanciaCuadrada)
    {
        if (!OpcionesJuego.Demonio && Time.time >= alertaPorDisparoHasta && distanciaCuadrada > radioAlertaCercana * radioAlertaCercana &&
            Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(direccion, Vector3.up)) > Mathf.Min(360f, anguloVision + 30f) * 0.5f)
            return false;

        return TieneLineaAlJugador(origen, ignorarAliados: true);
    }

    private bool ComprobarLineaDeTiro()
    {
        using var medicion = perfilLineaDeTiro.Auto();
        return TieneLineaAlJugador(puntoGeneracionProyectil.position, ignorarAliados: false);
    }

    private bool TieneLineaAlJugador(Vector3 origen, bool ignorarAliados)
    {
        Vector3 direccion = PosicionParaApuntar - origen;
        float alcance = direccion.magnitude + 0.15f;
        const int capas = Physics.DefaultRaycastLayers;
        const QueryTriggerInteraction disparadores = QueryTriggerInteraction.Ignore;
        if (!Physics.Raycast(origen, direccion, out RaycastHit primero, alcance, capas, disparadores))
            return false;
        if (!IgnorarImpacto(primero, ignorarAliados)) return EsJugador(primero.transform);

        int cantidad = Physics.RaycastNonAlloc(origen, direccion, impactosVision, alcance, capas, disparadores);
        RaycastHit[] impactos = impactosVision;
        if (cantidad == impactos.Length)
        {
            impactos = Physics.RaycastAll(origen, direccion, alcance, capas, disparadores);
            cantidad = impactos.Length;
        }

        float masCercano = float.PositiveInfinity;
        Transform objetivo = null;
        for (int i = 0; i < cantidad; i++)
        {
            RaycastHit impacto = impactos[i];
            if (impacto.distance >= masCercano || IgnorarImpacto(impacto, ignorarAliados)) continue;
            masCercano = impacto.distance;
            objetivo = impacto.transform;
        }
        return EsJugador(objetivo);
    }

    private bool EsJugador(Transform objetivo) => objetivo != null &&
        (objetivo == transformacionJugador || objetivo.IsChildOf(transformacionJugador));

    private bool IgnorarImpacto(RaycastHit impacto, bool ignorarAliados)
    {
        if (impacto.transform == transform || impacto.transform.IsChildOf(transform)) return true;
        return ignorarAliados && impacto.collider.GetComponentInParent<Enemigo>() != null;
    }

    private void EnfrentarJugador(bool puedeNavegar)
    {
        Vector3 objetivo = puedeVerJugador ? transformacionJugador.position : ultimaPosicionConocidaJugador;
        float distanciaCuadrada = (objetivo - transform.position).sqrMagnitude;
        float alcance = distanciaAtaque + (estado == EstadoEnemigo.Atacar ? MargenDistanciaAtaque : 0f);
        if (distanciaCuadrada <= alcance * alcance)
        {
            if (puntoGeneracionProyectil != null && Time.time >= proximaLineaDeTiro)
            {
                proximaLineaDeTiro = Time.time + IntervaloLineaDeTiro * desfasePercepcion;
                lineaDeTiroDespejada = ComprobarLineaDeTiro();
            }
            if (puedeVerJugador && puntoGeneracionProyectil != null && !lineaDeTiroDespejada)
            {
                BuscarAnguloDeTiro(puedeNavegar);
                return;
            }
            if (lineaDeTiroDespejada)
            {
                AtacarJugador(puedeNavegar);
                return;
            }
        }

        PerseguirJugador(puedeNavegar, objetivo);
    }

    private void AtacarJugador(bool puedeNavegar)
    {
        if (estado != EstadoEnemigo.Atacar)
        {
            CambiarEstado(EstadoEnemigo.Atacar, puedeNavegar);
            disparoHabilitadoEn = Time.time;
            if (!OpcionesJuego.Demonio && Time.time >= alertaPorDisparoHasta)
                disparoHabilitadoEn += preparacionDisparo * (1f - 0.4f * Dificultad);
        }
        MirarHacia(PosicionParaApuntar, 540f);
        if (Time.time >= disparoHabilitadoEn) Disparar();
    }

    private void PerseguirJugador(bool puedeNavegar, Vector3 objetivo)
    {
        CambiarEstado(EstadoEnemigo.Perseguir, puedeNavegar);
        // Los robots dañados conservan su posición hasta que un disparo o un dosier los alerta.
        if (!puedeNavegar || MantienePosicion)
        {
            MirarHacia(PosicionParaApuntar, 540f);
            if (puedeNavegar && (agenteNavegacion.hasPath || agenteNavegacion.pathPending))
                agenteNavegacion.ResetPath();
            return;
        }

        if (Time.time >= proximaRutaVisual && !agenteNavegacion.pathPending)
        {
            bool seMovio = (objetivo - destinoPersecucionSolicitado).sqrMagnitude >= 0.5625f;
            bool necesitaRuta = proximaRutaVisual == 0f || seMovio || !agenteNavegacion.hasPath ||
                agenteNavegacion.pathStatus != NavMeshPathStatus.PathComplete;
            proximaRutaVisual = Time.time + (seMovio ? IntervaloRuta : 0.5f);
            if (!necesitaRuta) return;

            Vector3 radial = Vector3.ProjectOnPlane(transform.position - objetivo, Vector3.up).normalized;
            Vector3 flanco = Quaternion.AngleAxis(anguloFlanqueo, Vector3.up) * radial;
            float radio = Mathf.Clamp(distanciaAtaque * 0.55f, 2f, 5f);
            if (SolicitarRutaDeFlanqueo(objetivo, flanco, radio) || SolicitarRutaBusqueda(objetivo))
                destinoPersecucionSolicitado = objetivo;
        }
    }

    private bool MantienePosicion => !OpcionesJuego.Demonio && Time.time >= alertaPorDisparoHasta &&
        dosierRastreado == null && vida < vidaMinimaPersecucion;

    private void BuscarAnguloDeTiro(bool puedeNavegar)
    {
        CambiarEstado(EstadoEnemigo.BuscarTiro, puedeNavegar);
        if (!puedeNavegar || Time.time < proximaRutaVisual) return;
        proximaRutaVisual = Time.time + 0.5f;

        Vector3 lateral = Vector3.Cross(Vector3.up, PosicionParaApuntar - transform.position).normalized;
        float alturaSobreSuelo = puntoGeneracionProyectil.position.y - transform.position.y + agenteNavegacion.baseOffset;
        Vector3 alturaArma = Vector3.up * alturaSobreSuelo;
        var filtro = new NavMeshQueryFilter { agentTypeID = agenteNavegacion.agentTypeID, areaMask = agenteNavegacion.areaMask };
        if (agenteNavegacion.pathPending ||
            (agenteNavegacion.hasPath && agenteNavegacion.remainingDistance > 0.6f &&
                agenteNavegacion.velocity.sqrMagnitude > 0.04f)) return;

        for (int i = 0; i < 6; i++)
        {
            int lado = i % 2 == 0 ? sentidoLateral : -sentidoLateral;
            float desplazamiento = 1.5f + i / 2 * 1.5f;
            Vector3 candidato = agenteNavegacion.nextPosition + lateral * (desplazamiento * lado);
            if (NavMesh.SamplePosition(candidato, out NavMeshHit destino, 0.8f, filtro) &&
                EspacioParaFlanquear(destino.position) &&
                TieneLineaAlJugador(destino.position + alturaArma, ignorarAliados: false) &&
                SolicitarRutaBusqueda(destino.position))
            {
                sentidoLateral = lado;
                return;
            }
        }

        Vector3 radial = Vector3.ProjectOnPlane(transform.position - ultimaPosicionConocidaJugador, Vector3.up).normalized;
        Vector3 arco = Quaternion.AngleAxis(anguloFlanqueo, Vector3.up) * radial;
        SolicitarRutaDeFlanqueo(ultimaPosicionConocidaJugador, arco, Mathf.Clamp(distanciaAtaque * 0.6f, 2f, 6f));
    }

    private bool SolicitarRutaDeFlanqueo(Vector3 centro, Vector3 direccion, float radio)
    {
        Vector3 destino = centro + direccion * radio;
        if (EspacioParaFlanquear(destino) && SolicitarRutaBusqueda(destino)) return true;

        Vector3 alternativo = centro + Quaternion.AngleAxis(-2f * anguloFlanqueo, Vector3.up) * direccion * radio;
        return EspacioParaFlanquear(alternativo) && SolicitarRutaBusqueda(alternativo);
    }

    private bool EspacioParaFlanquear(Vector3 destino)
    {
        if (OpcionesJuego.Demonio)
        {
            // Las oleadas ilimitadas solo consultan el espacio cercano al destino.
            float radio = agenteNavegacion.radius + 0.5f;
            int vecinos = Physics.OverlapSphereNonAlloc(destino + Vector3.up * 0.5f, radio,
                vecinosDeFlanqueo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < vecinos; i++)
            {
                Enemigo cercano = vecinosDeFlanqueo[i].GetComponentInParent<Enemigo>();
                if (cercano != null && cercano != this && cercano.vida > 0) return false;
            }
            return true;
        }

        foreach (Enemigo aliado in enemigos)
        {
            if (aliado == this || !aliado.isActiveAndEnabled || aliado.vida <= 0 ||
                aliado.gameObject.scene != gameObject.scene) continue;
            NavMeshAgent agente = aliado.agenteNavegacion;
            float separacion = agenteNavegacion.radius + (agente != null ? agente.radius : 0.5f);
            if ((aliado.transform.position - destino).sqrMagnitude < separacion * separacion) return false;
            if ((aliado.estado == EstadoEnemigo.BuscarTiro || aliado.estado == EstadoEnemigo.Perseguir) &&
                agente != null && agente.isOnNavMesh &&
                (agente.hasPath || agente.pathPending) &&
                (agente.destination - destino).sqrMagnitude < separacion * separacion) return false;
        }
        return true;
    }

    private void BuscarUltimaPosicion(bool puedeNavegar)
    {
        CambiarEstado(EstadoEnemigo.BuscarUltimaPosicion, puedeNavegar);
        if (puedeNavegar && Time.time >= proximaRutaVisual &&
            (proximaRutaVisual == 0f || (ultimaPosicionConocidaJugador - destinoBusquedaSolicitado).sqrMagnitude > 1f))
        {
            destinoBusquedaSolicitado = ultimaPosicionConocidaJugador;
            proximaRutaVisual = Time.time + IntervaloRuta;
            if (direccionFlanqueo == Vector3.zero ||
                !SolicitarRutaBusqueda(destinoBusquedaSolicitado + direccionFlanqueo * 3f))
                SolicitarRutaBusqueda(destinoBusquedaSolicitado);
        }

        RevisarAlrededor(puedeNavegar);
    }

    private void RevisarAlrededor(bool puedeNavegar)
    {
        if (puedeNavegar && (agenteNavegacion.pathPending ||
            (agenteNavegacion.hasPath && agenteNavegacion.remainingDistance > 0.75f))) return;
        transform.Rotate(0f, 90f * Time.deltaTime, 0f);
    }

    private bool SolicitarRutaBusqueda(Vector3 objetivo)
    {
        var filtro = new NavMeshQueryFilter { agentTypeID = agenteNavegacion.agentTypeID, areaMask = agenteNavegacion.areaMask };
        rutaBusqueda ??= new NavMeshPath();
        return NavMesh.SamplePosition(objetivo, out NavMeshHit destino, 2.5f, filtro) &&
            agenteNavegacion.CalculatePath(destino.position, rutaBusqueda) &&
            rutaBusqueda.status == NavMeshPathStatus.PathComplete &&
            agenteNavegacion.SetPath(rutaBusqueda);
    }

    private void ActualizarPatrulla(bool puedeNavegar)
    {
        if (estado != EstadoEnemigo.EsperarInactivo && estado != EstadoEnemigo.Patrullar)
            CambiarEstado(EstadoEnemigo.Patrullar, puedeNavegar);
        if (estado == EstadoEnemigo.EsperarInactivo)
        {
            contadorTiempoInactivo -= Time.deltaTime;
            if (contadorTiempoInactivo > 0f) return;
            CambiarEstado(EstadoEnemigo.Patrullar, puedeNavegar);
        }

        if (!puedeNavegar || puntosPatrulla.Length == 0) return;
        if (!rutaPatrullaSolicitada)
        {
            Transform punto = puntosPatrulla[indicePuntoActual];
            if (punto != null && NavMesh.SamplePosition(punto.position, out NavMeshHit destino, 2f, agenteNavegacion.areaMask))
            {
                objetivoActual = destino.position;
                rutaPatrullaSolicitada = agenteNavegacion.SetDestination(objetivoActual);
            }
            if (!rutaPatrullaSolicitada) AvanzarPatrulla(puedeNavegar);
            return;
        }

        if (agenteNavegacion.pathPending) return;
        if (!agenteNavegacion.hasPath || agenteNavegacion.pathStatus != NavMeshPathStatus.PathComplete ||
            agenteNavegacion.remainingDistance <= Mathf.Max(0.75f, distanciaCambioObjetivo))
            AvanzarPatrulla(puedeNavegar);
    }

    private void AvanzarPatrulla(bool puedeNavegar)
    {
        indicePuntoActual = (indicePuntoActual + 1) % puntosPatrulla.Length;
        rutaPatrullaSolicitada = false;
        if (Random.value >= 0.1f) return;
        CambiarEstado(EstadoEnemigo.EsperarInactivo, puedeNavegar);
        contadorTiempoInactivo = tiempoInactivo;
    }

    private void CambiarEstado(EstadoEnemigo nuevo, bool puedeNavegar)
    {
        if (estado == nuevo) return;
        estado = nuevo;
        proximaRutaVisual = 0f;
        rutaPatrullaSolicitada = false;
        siguiendoPunto = false;
        if (puedeNavegar) agenteNavegacion.ResetPath();
    }

    private void MirarHacia(Vector3 punto, float velocidad)
    {
        Vector3 direccion = Vector3.ProjectOnPlane(punto - transform.position, Vector3.up);
        if (direccion.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direccion),
            velocidad * Time.deltaTime);
    }

    private void Disparar()
    {
        if (prefabricadoProyectil == null || puntoGeneracionProyectil == null) return;
        float dificultad = Dificultad;
        if (Time.time > ultimoDisparoEn + frecuenciaDisparo * (1f - 0.25f * dificultad))
        {
            lineaDeTiroDespejada = ComprobarLineaDeTiro();
            proximaLineaDeTiro = Time.time + IntervaloLineaDeTiro * desfasePercepcion;
            if (!lineaDeTiroDespejada) return;

            Vector3 direccionAlJugador = PosicionParaApuntar - puntoGeneracionProyectil.position;
            direccionAlJugador.Normalize();

            Quaternion rotacionProyectil = Quaternion.LookRotation(direccionAlJugador);

            float dispersionMaxima = 10f;
            float dispersionActual = dispersion + dispersionMaxima;
            bool disparoDeAviso = primerDisparo;
            float giroAleatorio = disparoDeAviso ? -20f : Random.Range(-dispersionActual, dispersionActual);
            float inclinacionAleatoria = disparoDeAviso ? 0f : Random.Range(-dispersionActual, dispersionActual);

            rotacionProyectil *= Quaternion.Euler(inclinacionAleatoria, giroAleatorio + 90, 0f);

            if (sonidoDisparo != null && GestorAudio.Instancia != null)
                GestorAudio.Instancia.ReproducirEfectoSonoro(sonidoDisparo, 0.5f);

            GameObject proyectilObjeto = Instantiate(prefabricadoProyectil, puntoGeneracionProyectil.position, rotacionProyectil);
            primerDisparo = false;
            Proyectil proyectil = proyectilObjeto.GetComponent<Proyectil>();
            if (proyectil != null)
            {
                int extremo = dificultad < 0f ? ClasesEnemigo.DanioMinimo : ClasesEnemigo.DanioMaximo;
                float danioAjustado = Mathf.Lerp(danioDisparo, extremo, Mathf.Abs(dificultad));
                proyectil.ConfigurarDisparo(danioAjustado, vidaJugador, colisionadorJugador, disparoDeAviso, this);
            }
            if (fogonazoArma != null) Instantiate(fogonazoArma, puntoGeneracionProyectil.position, puntoGeneracionProyectil.rotation);
            ultimoDisparoEn = Time.time;
        }
    }

}
