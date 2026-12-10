using UnityEngine;

public class VidaJugador : MonoBehaviour
{
    public int vida = 100;
    public int VidaMaxima { get; private set; } = 100;
    private ClaseJugador controladorClase;
    private CajaBotinEnemigo.AyudaCondicional ayudaSalud;
    private ClasesJugador ClaseActual => controladorClase != null ? controladorClase.ClaseActual : null;
    internal float ProbabilidadRecibirBalaCercana => ClaseActual?.probabilidadRecibirBalaCercana ?? 0f;

    private void Awake()
    {
        TryGetComponent(out controladorClase);
    }

    internal float ProbabilidadBotinSalud() => ayudaSalud.Evaluar(vida > 0 && vida <= VidaMaxima * 0.2f);

    internal void RegistrarCajaSalud()
    {
        ProbabilidadBotinSalud();
        ayudaSalud.RegistrarCaja();
    }

    public void AplicarVidaMaxima(int valor, float proporcion = 1f)
    {
        VidaMaxima = Mathf.Max(1, valor);
        vida = Mathf.Clamp(Mathf.RoundToInt(VidaMaxima * proporcion), 1, VidaMaxima);
        ProbabilidadBotinSalud();
        if (GestorInterfaz.Instancia != null) GestorInterfaz.Instancia.ActualizarVida(vida, VidaMaxima);
    }

    public void Curar(int cantidad)
    {
        if (cantidad <= 0 || vida <= 0) return;
        vida = Mathf.Min(VidaMaxima, vida + cantidad);
        ProbabilidadBotinSalud();
        if (GestorInterfaz.Instancia != null) GestorInterfaz.Instancia.ActualizarVida(vida, VidaMaxima);
    }

    private float proximaRegeneracion;

    private void Update()
    {
        if (!OpcionesJuego.Regeneracion || vida <= 0 || vida >= VidaMaxima ||
            Time.timeScale <= 0f || Time.time < proximaRegeneracion) return;
        proximaRegeneracion = Time.time + 1f;
        Curar(Mathf.Max(1, Mathf.RoundToInt(VidaMaxima * 0.05f)));
    }

    [SerializeField] private AudioClip sonidoImpacto;

    private void OnCollisionEnter(Collision collision)
    {
        if(collision.gameObject.tag == "Damage")
        {
            Proyectil proyectil = collision.gameObject.GetComponent<Proyectil>();
            if (proyectil != null) proyectil.Impactar(this);
            else RestarVida(10);
        }
    }

    internal bool RecibirBala(int danio, bool pasoCerca)
    {
        if (OpcionesJuego.Dios || vida <= 0 || danio <= 0) return false;
        if (pasoCerca)
        {
            float probabilidad = ProbabilidadRecibirBalaCercana;
            if (probabilidad <= 0f || (probabilidad < 1f && Random.value >= probabilidad)) return false;
        }
        else
        {
            float probabilidad = ClaseActual?.probabilidadEsquivarBala ?? 0f;
            if (probabilidad >= 1f || (probabilidad > 0f && Random.value < probabilidad)) return false;
        }

        RestarVida(danio);
        return true;
    }

    private void RestarVida(int cantidadARestar)
    {
        if (OpcionesJuego.Dios || vida <= 0) return;
        vida -= cantidadARestar;
        proximaRegeneracion = Time.time + 3f;
        ProbabilidadBotinSalud();
        MiradaJugador.Instancia.AplicarTemblor(0.1f, 0.25f);
        GestorInterfaz.Instancia.MostrarIndicadorImpacto();
        GestorAudio.Instancia.ReproducirEfectoSonoro(sonidoImpacto);
        GestorInterfaz.Instancia.ActualizarVida(vida, VidaMaxima);

        if(vida <= 0)
        {
            Morir();
        }
    }

    private void Morir()
    {
        PuntoExtraccion.Instancia?.Puntaje.RegistrarDerrota();
        Time.timeScale = 0f;
        GestorInterfaz.Instancia.MostrarInterfazMuerte();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
