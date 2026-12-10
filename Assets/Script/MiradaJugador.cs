using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#endif

[DefaultExecutionOrder(-10)]
public class MiradaJugador : MonoBehaviour
{
    public static MiradaJugador Instancia;
    [Tooltip("Grados por píxel del mouse. El delta del Input System ya depende del cuadro.")]
    [FormerlySerializedAs("SensibilidadRaton"), SerializeField] private float sensibilidadRaton = 0.12f;
    [SerializeField] private Transform camara;

    private float rotacionX = 0f;
    private bool invertirEjeY;
    private const float LimiteVertical = 89f;
    private const float VelocidadGiroTeclado = 100f;

    private float duracionTemblor = 0f;
    private float magnitudTemblor = 0.1f;
    private float velocidadDesvanecimientoTemblor = 1.5f;
    private Vector3 posicionInicialCamara;
    private Rigidbody cuerpoRigido;
    private Camera camaraVista;
    private float giroHorizontal;
#if UNITY_WEBGL && !UNITY_EDITOR
    private bool capturaHabilitada;
    private const int CapturaReal = 1;
    private const int CapturaAlternativa = 2;
    private const int DisparoRaton = 4;
    private int modoRaton;
    private float ocultarAvisoAlternativoEn;
    private GUIStyle estiloAvisoCaptura;
    internal bool DisparoRatonPresionado { get; private set; }

    [DllImport("__Internal")]
    private static extern void FPS_WebHabilitarCaptura(int habilitar);

    [DllImport("__Internal")]
    private static extern int FPS_WebLeerMirada(out float x, out float y, float segundos);
#endif

    private void Awake()
    {
        Instancia = this;
        cuerpoRigido = GetComponent<Rigidbody>();
    }
    void Start()
    {
        OpcionesJuego.AplicarControles(GetComponent<UnityEngine.InputSystem.PlayerInput>());
        sensibilidadRaton = Mathf.Clamp(OpcionesJuego.Leer("Sensibilidad", sensibilidadRaton), 0.02f, 0.5f);
        invertirEjeY = OpcionesJuego.Activa("InvertirEjeY");
        Enemigo.ActualizarCupos(transform);
        if (OpcionesJuego.Demonio) CajaAparicionEnemigos.IniciarDemonio(this);
        if (camara == null)
        {
            Debug.LogError("PlayerLoock necesita una cámara asignada en el campo Cam.", this);
            enabled = false;
            return;
        }
#if !UNITY_WEBGL || UNITY_EDITOR
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
#else
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
            pipeline.renderScale = Mathf.Min(pipeline.renderScale, 0.7f);
#endif
        if (camara.TryGetComponent(out camaraVista))
            camaraVista.fieldOfView = PlayerPrefs.HasKey(OpcionesJuego.Prefijo + "Fov")
                ? Mathf.Clamp(OpcionesJuego.Leer("Fov", 100f), 90f, 120f)
                : camaraVista.fieldOfView;
        posicionInicialCamara = camara.localPosition;
        rotacionX = NormalizeAngle(camara.localEulerAngles.x);
        giroHorizontal = cuerpoRigido != null ? cuerpoRigido.rotation.eulerAngles.y : transform.eulerAngles.y;
    }

    void Update()
    {
        Vector2 movimientoRaton = LeerMovimientoRaton();
        if (Time.timeScale <= 0f) return;
        AplicarMirada(movimientoRaton);
        RevisarCuposEnemigos();
        ActualizarTemblor();
    }

    internal void RevisarCuposEnemigos()
    {
        Vector3 velocidad = cuerpoRigido != null ? cuerpoRigido.linearVelocity : Vector3.zero;
        Enemigo.ActualizarCupos(transform, camaraVista, velocidad);
    }

    private Vector2 LeerMovimientoRaton()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        bool habilitar = Time.timeScale > 0f && !MenuPrincipal.CargandoMision;
        if (habilitar != capturaHabilitada)
        {
            capturaHabilitada = habilitar;
            FPS_WebHabilitarCaptura(habilitar ? 1 : 0);
        }
        float x = 0f, y = 0f;
        int estado = habilitar ? FPS_WebLeerMirada(out x, out y, Mathf.Min(Time.unscaledDeltaTime, 0.05f)) : 0;
        int modo = estado & (CapturaReal | CapturaAlternativa);
        if (modo == CapturaAlternativa && modoRaton != CapturaAlternativa)
            ocultarAvisoAlternativoEn = Time.unscaledTime + 7f;
        modoRaton = modo;
        DisparoRatonPresionado = (estado & DisparoRaton) != 0;
        return new Vector2(x, y);
#else
        // El Input System ya acumula los eventos del ratón entre fotogramas.
        return Cursor.lockState == CursorLockMode.Locked && Mouse.current != null
            ? Mouse.current.delta.ReadValue()
            : Vector2.zero;
#endif
    }

    private void AplicarMirada(Vector2 movimientoRaton)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!capturaHabilitada) return;
#endif
        Vector2 giro = movimientoRaton * sensibilidadRaton;
        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            Vector2 direccion = new Vector2(
                (teclado.rightArrowKey.isPressed ? 1f : 0f) - (teclado.leftArrowKey.isPressed ? 1f : 0f),
                (teclado.upArrowKey.isPressed ? 1f : 0f) - (teclado.downArrowKey.isPressed ? 1f : 0f));
            giro += direccion.normalized * VelocidadGiroTeclado * Time.deltaTime;
        }

        rotacionX += invertirEjeY ? giro.y : -giro.y;
        // Avoid the exact pole where the view direction becomes numerically
        // unstable, while allowing a near full vertical look in every build.
        rotacionX = Mathf.Clamp(rotacionX, -LimiteVertical, LimiteVertical);

        giroHorizontal = Mathf.Repeat(giroHorizontal + giro.x, 360f);
        if (cuerpoRigido == null) transform.rotation = Quaternion.Euler(0f, giroHorizontal, 0f);
#if UNITY_WEBGL && !UNITY_EDITOR
        camara.rotation = Quaternion.Euler(rotacionX, giroHorizontal, 0f);
#else
        camara.localRotation = Quaternion.Euler(rotacionX, 0f, 0f);
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private void LateUpdate()
    {
        // La vista responde al ratón aunque la rotación del cuerpo aún esté interpolándose.
        if (capturaHabilitada)
            camara.rotation = Quaternion.Euler(rotacionX, giroHorizontal, 0f);
    }

    private void OnGUI()
    {
        if (!capturaHabilitada || modoRaton == CapturaReal) return;
        bool alternativo = modoRaton == CapturaAlternativa;
        if (alternativo && Time.unscaledTime >= ocultarAvisoAlternativoEn) return;
        estiloAvisoCaptura ??= new GUIStyle(GUI.skin.box)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true
        };
        float ancho = Mathf.Min(520f, Screen.width - 24f);
        GUI.Box(new Rect((Screen.width - ancho) * 0.5f, Screen.height * 0.82f, ancho, 44f),
            alternativo
                ? "Acerca el ratón a cualquier borde para seguir moviendo la cámara.\nClic central para reintentar la captura."
                : "Haz clic en el juego para capturar el ratón. También puedes mirar con las flechas.",
            estiloAvisoCaptura);
    }

    private void OnDisable()
    {
        if (capturaHabilitada) FPS_WebHabilitarCaptura(0);
        capturaHabilitada = false;
        modoRaton = 0;
        DisparoRatonPresionado = false;
    }
#endif

    private static float NormalizeAngle(float angle)
    {
        return angle > 180f ? angle - 360f : angle;
    }

    void FixedUpdate()
    {
        if (cuerpoRigido != null) cuerpoRigido.MoveRotation(Quaternion.Euler(0f, giroHorizontal, 0f));
    }

    private void ActualizarTemblor()
    {
        if(duracionTemblor > 0)
        {
            camara.localPosition = posicionInicialCamara + Random.insideUnitSphere * magnitudTemblor;
            duracionTemblor -= Time.deltaTime * velocidadDesvanecimientoTemblor;
        }
        else
        {
            camara.localPosition = posicionInicialCamara;
        }
    }

    public void AplicarTemblor(float duracion, float magnitud)
    {
        duracionTemblor = duracion;
        magnitudTemblor = magnitud;
    }
}
