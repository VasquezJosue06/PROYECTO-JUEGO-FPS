using UnityEngine;
using UnityEngine.InputSystem;

public class DisparoJugador : MonoBehaviour
{
    // PlayerClass aplica la clase; este script no modifica su asset.
    private ClasesJugador claseActual;
    [Header("Arma equipada")]
    public Arma armaActual;
    public Transform soporteArma;
    // Compatibilidad con escenas que aun no tienen una clase asignada.
    [SerializeField, HideInInspector] private Arma armaInicial;
    [SerializeField, HideInInspector] private Arma armaSecundaria;
    private bool iniciado;
    private readonly Arma[] armas = new Arma[2];
    private CajaBotinEnemigo.AyudaCondicional ayudaMunicion;
    private int espacioActivo;
    private int espacioAnterior = -1;
    private bool mantieneDisparo;
    private VidaJugador vidaJugador;
    private bool PuedeUsarArmas => isActiveAndEnabled &&
        (vidaJugador == null || vidaJugador.vida > 0);
    private InputAction cambioTeclado;
    private InputAction cambioRaton;
    private InputAction cambioAnterior;
    private InputAction accionGiro;
    private InputAction accionDisparo;
    private bool disparoReasignado;
    private Camera camaraJugador;
    private readonly Vector3[] municionPendiente = { Vector3.one, Vector3.one };

    private void Awake()
    {
        vidaJugador = GetComponent<VidaJugador>();
        camaraJugador = GetComponentInChildren<Camera>();
    }

    internal float ProbabilidadBotinMunicion()
    {
        Arma primaria = armas[0];
        Arma secundaria = armas[1];
        bool necesitaMunicion = PuedeUsarArmas && primaria != null && primaria.SinMunicion &&
            secundaria != null && secundaria.CapacidadMunicionUtilizable > 0 &&
            secundaria.MunicionUtilizable <= secundaria.CapacidadMunicionUtilizable * 0.5f;
        return ayudaMunicion.Evaluar(necesitaMunicion);
    }

    internal void RegistrarCajaMunicion()
    {
        ProbabilidadBotinMunicion();
        ayudaMunicion.RegistrarCaja();
    }

    void Start()
    {
        iniciado = true;
        // Si hay una clase, PlayerClass se encarga de equipar las armas.
        ClaseJugador controladorClase = GetComponent<ClaseJugador>();
        if (controladorClase != null && controladorClase.isActiveAndEnabled && controladorClase.ClaseSeleccionada != null)
        {
            VincularEntradasCambioArma();
            return;
        }
        armas[0] = armaActual;
        if (armas[0] == null && armaInicial != null && soporteArma != null)
            armas[0] = Instantiate(armaInicial, soporteArma);
        armaActual = armas[0];
        if (armaActual == null) SeleccionarArma(1);
        VincularEntradasCambioArma();
    }

    private void VincularEntradasCambioArma()
    {
        DesvincularEntradasCambioArma();
        UnityEngine.InputSystem.PlayerInput input = GetComponent<UnityEngine.InputSystem.PlayerInput>();
        if (input == null || input.actions == null) return;
        accionDisparo = input.actions.FindAction("OnFoot/Shoot", false);
        disparoReasignado = OpcionesJuego.Tecla("Shoot", 0).Length != 0;
        cambioTeclado = input.actions.FindAction("OnFoot/Change_K", false);
        cambioRaton = input.actions.FindAction("OnFoot/change_M", false);
        cambioAnterior = input.actions.FindAction("OnFoot/Change_Q", false);
        if (cambioAnterior != null) cambioAnterior.performed += CambiarAlAnterior;
        if (cambioTeclado != null) cambioTeclado.performed += CambiarConTeclado;
        if (cambioRaton != null) cambioRaton.performed += CambiarConRaton;
        string teclaGiro = OpcionesJuego.Tecla("MinigunSpin", 0);
        accionGiro = new InputAction("MinigunSpin", InputActionType.Button,
            teclaGiro.Length == 0 ? "<Mouse>/rightButton" : "<Keyboard>/" + teclaGiro);
        accionGiro.AddBinding("<Gamepad>/leftTrigger");
        accionGiro.Enable();
    }

    public void AplicarClase(ClasesJugador configuracion, bool conservarMunicion = false)
    {
        mantieneDisparo = false;
        // Guarda el arma anterior y cancela su recarga antes de cambiar de clase.
        if (armaActual != null && armaActual != armas[0] && armaActual != armas[1])
        {
            armaActual.gameObject.SetActive(false);
            Destroy(armaActual.gameObject);
        }
        for (int posicionArreglo = 0; posicionArreglo < armas.Length; posicionArreglo++)
        {
            Arma equipada = armas[posicionArreglo];
            if (!conservarMunicion) municionPendiente[posicionArreglo] = Vector3.one;
            else if (equipada != null) municionPendiente[posicionArreglo] = equipada.ProporcionesMunicion;
            else if (!TieneArma(posicionArreglo)) municionPendiente[posicionArreglo] = Vector3.zero;
            if (armas[posicionArreglo] != null)
            {
                armas[posicionArreglo].gameObject.SetActive(false);
                Destroy(armas[posicionArreglo].gameObject);
                armas[posicionArreglo] = null;
            }
        }
        armaActual = null;
        espacioActivo = 0;
        espacioAnterior = -1;
        claseActual = configuracion;
        armaInicial = configuracion.armaPrincipal;
        armaSecundaria = configuracion.armaSecundaria;
        ayudaMunicion = default;
        SeleccionarArma(armaInicial != null ? 0 : 1);
        if (armaActual == null && GestorInterfaz.Instancia != null && GestorInterfaz.Instancia.textoMunicion != null)
            GestorInterfaz.Instancia.textoMunicion.text = "";
    }

    private void DesvincularEntradasCambioArma()
    {
        accionGiro?.Dispose();
        accionGiro = null;
        if (cambioAnterior != null) cambioAnterior.performed -= CambiarAlAnterior;
        if (cambioTeclado != null) cambioTeclado.performed -= CambiarConTeclado;
        if (cambioRaton != null) cambioRaton.performed -= CambiarConRaton;
    }

    private void OnEnable()
    {
        // La primera vez se enlazan los controles en Start.
        if (iniciado) VincularEntradasCambioArma();
    }

    private void OnDisable()
    {
        if (armaActual != null) armaActual.ActualizarEntradaMinigun(false, false);
        DesvincularEntradasCambioArma();
        mantieneDisparo = false;
    }

    private void CambiarConTeclado(InputAction.CallbackContext context)
    {
        for (int i = 0; i < 2; i++)
            if (InputControlPath.Matches(context.action.bindings[i].effectivePath, context.control))
            {
                SeleccionarArma(i);
                return;
            }
    }

    private void CambiarConRaton(InputAction.CallbackContext context)
    {
        float scroll = context.ReadValue<float>();
        if (Mathf.Approximately(scroll, 0f)) return;
        int direccion = scroll > 0f ? -1 : 1;
        for (int step = 1; step <= armas.Length; step++)
        {
            int posicionArreglo = (espacioActivo + direccion * step + armas.Length) % armas.Length;
            if (TieneArma(posicionArreglo))
            {
                SeleccionarArma(posicionArreglo);
                return;
            }
        }
    }

    private void CambiarAlAnterior(InputAction.CallbackContext context)
    {
        if (espacioAnterior >= 0) SeleccionarArma(espacioAnterior);
    }

    private bool TieneArma(int posicionArreglo)
    {
        return armas[posicionArreglo] != null || (posicionArreglo == 0 ? armaInicial != null : armaSecundaria != null);
    }

    public void SeleccionarArma(int posicionArreglo)
    {
        if (!PuedeUsarArmas) return;
        if (armaActual != null && !armaActual.PuedeCambiarArma) return;
        if (posicionArreglo < 0 || posicionArreglo >= armas.Length || !TieneArma(posicionArreglo)) return;
        if (armaActual != null && armaActual == armas[posicionArreglo]) return;
        if (armas[posicionArreglo] == null)
        {
            if (soporteArma == null) return;
            // Start se ejecuta antes del primer disparo; no hace falta un objeto temporal.
            Arma prefabricado = posicionArreglo == 0 ? armaInicial : armaSecundaria;
            armas[posicionArreglo] = Instantiate(prefabricado, soporteArma);
            armas[posicionArreglo].ProporcionesMunicion = municionPendiente[posicionArreglo];
        }
        // Guardar el arma limpia su camara, efectos y recarga pendiente.
        if (armaActual != null)
        {
            espacioAnterior = espacioActivo;
            armaActual.gameObject.SetActive(false);
        }
        espacioActivo = posicionArreglo;
        armaActual = armas[posicionArreglo];
        armaActual.gameObject.SetActive(true);
    }

    void OnShoot()
    {
        mantieneDisparo = PuedeUsarArmas;
    }
    void OnShootRelease()
    {
        mantieneDisparo = false;
    }
    void OnReload()
    {
        if (!PuedeUsarArmas) return;
        if (armaActual != null && !armaActual.PuedeCambiarArma) return;
        if (armaActual != null) armaActual.IntentarRecargar();
    }

    void Update()
    {
        ProbabilidadBotinMunicion();
        // Al morir se ignoran los controles aunque Update siga ejecutandose.
        if (!PuedeUsarArmas)
        {
            mantieneDisparo = false;
            if (armaActual != null) armaActual.ActualizarEntradaMinigun(false, false);
            return;
        }
        if (armaActual == null) return;

        Keyboard teclado = Keyboard.current;
        bool controlPresionado = teclado != null && (teclado.leftCtrlKey.isPressed || teclado.rightCtrlKey.isPressed);
#if UNITY_WEBGL && !UNITY_EDITOR
        bool disparando = Time.timeScale > 0f && !MenuPrincipal.CargandoMision &&
            (disparoReasignado ? accionDisparo?.IsPressed() == true :
                controlPresionado || (MiradaJugador.Instancia != null && MiradaJugador.Instancia.DisparoRatonPresionado));
#else
        bool disparando = disparoReasignado ? accionDisparo?.IsPressed() == true : mantieneDisparo || controlPresionado;
#endif
        armaActual.ActualizarEntradaMinigun(disparando, accionGiro != null && accionGiro.IsPressed());
        if (disparando) armaActual.Disparar();
    }

    private void OnPickUp()
    {
        if (!PuedeUsarArmas || camaraJugador == null) return;
        var vista = camaraJugador.transform;
        if (Physics.Raycast(vista.position, vista.forward, out RaycastHit impacto, 3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            impacto.collider.GetComponentInParent<RecogerArma>()?.OnPickUp();
    }

    public void OnDrop()
    {
        if (!PuedeUsarArmas) return;
        if (armaActual != null && !armaActual.PuedeCambiarArma) return;
        if (armaActual == null || !armaActual.SoltarArma()) return;
        armas[espacioActivo] = null;
        if (espacioActivo == 0) armaInicial = null;
        else armaSecundaria = null;
        armaActual = null;
        ProbabilidadBotinMunicion();
    }

    public bool PuedeRecogerArma(Arma prefabricado)
    {
        return PuedeUsarArmas && soporteArma != null && prefabricado != null &&
            (claseActual == null || claseActual.PermiteArma(prefabricado));
    }

    internal void ReabastecerAmbasArmas(int porcentajeReserva)
    {
        if (!PuedeUsarArmas) return;
        foreach (Arma arma in armas)
            if (arma != null) arma.ReabastecerDesdeCaja(porcentajeReserva);
        ProbabilidadBotinMunicion();
    }

    public bool EquiparArmaRecogida(Arma armaNueva, Arma prefabricadoOrigen)
    {
        if (armaNueva == null || !PuedeRecogerArma(prefabricadoOrigen)) return false;
        armas[espacioActivo] = armaNueva;
        armaActual = armaNueva;
        ProbabilidadBotinMunicion();
        return true;
    }
}
