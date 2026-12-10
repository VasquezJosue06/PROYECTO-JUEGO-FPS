using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(VidaJugador), typeof(MovimientoJugador), typeof(DisparoJugador))]
public class ClaseJugador : MonoBehaviour
{
    [SerializeField, Tooltip("Estadisticas y armas del jugador. Cambiar durante Play reinicia vida y arsenal.")]
    private ClasesJugador claseSeleccionada;

    public ClasesJugador ClaseSeleccionada => claseSeleccionada;
    public ClasesJugador ClaseActual { get; private set; }
    private VidaJugador vida;
    private MovimientoJugador movimiento;
    private DisparoJugador disparo;
    private float ultimaProporcionVida = 1f;
    private int vidaAlCambiar;

    private void Awake()
    {
        vida = GetComponent<VidaJugador>();
        movimiento = GetComponent<MovimientoJugador>();
        disparo = GetComponent<DisparoJugador>();
    }

    private void Start()
    {
        if (claseSeleccionada != null) SeleccionarClase(claseSeleccionada);
        string claseGuardada = PlayerPrefs.GetString(MenuPrincipal.ClaveClaseJugador, "");
        if (string.IsNullOrEmpty(claseGuardada)) return;
        ClasesExploracionTF2 exploracion = GetComponent<ClasesExploracionTF2>();
        ClasesJugador clase = exploracion == null ? null : claseGuardada == "Heavy" ? exploracion.claseHeavy : exploracion.claseScout;
        if (clase != null) SeleccionarClase(clase);
    }

    private void Update()
    {
        // Aplica los cambios del Inspector durante el juego.
        if (claseSeleccionada != ClaseActual && !SeleccionarClase(claseSeleccionada))
            claseSeleccionada = ClaseActual;
    }

    // Un solo punto para cambiar vida, movimiento y armas de la clase.
    public bool SeleccionarClase(ClasesJugador nuevaClase, bool conservarRecursos = false)
    {
        if (nuevaClase == null || !isActiveAndEnabled || vida == null || vida.vida <= 0)
            return false;
        if ((nuevaClase.armaPrincipal != null || nuevaClase.armaSecundaria != null) && disparo.soporteArma == null)
        {
            Debug.LogError("Asigna Gun Holder antes de seleccionar una clase.", this);
            return false;
        }
        if (nuevaClase == ClaseActual)
        {
            claseSeleccionada = nuevaClase;
            return true;
        }

        if (!conservarRecursos) ultimaProporcionVida = 1f;
        else if (vida.vida != vidaAlCambiar) ultimaProporcionVida = (float)vida.vida / vida.VidaMaxima;
        vida.AplicarVidaMaxima(nuevaClase.vidaMaxima, ultimaProporcionVida);
        vidaAlCambiar = vida.vida;
        movimiento.AplicarClase(nuevaClase);
        disparo.AplicarClase(nuevaClase, conservarRecursos);
        ClaseActual = nuevaClase;
        claseSeleccionada = nuevaClase;
        return true;
    }
}
