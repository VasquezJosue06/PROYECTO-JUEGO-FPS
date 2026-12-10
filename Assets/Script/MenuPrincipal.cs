using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public partial class MenuPrincipal : MonoBehaviour
{
    public const string ClaveEscenaMision = "MisionSeleccionada";
    public const string ClaveClaseJugador = "ClaseJugadorSeleccionada";
    internal const string Escena2Fort = "2Fort Playable";
    internal const string EscenaDustbowl = "Dustbowl Playable";

    internal static string SiguienteMision(string escena) => escena switch
    {
        Escena2Fort => EscenaDustbowl,
        EscenaDustbowl => MisionOriginal.Pasarelas,
        MisionOriginal.Pasarelas => MisionOriginal.Aserradero,
        _ => null
    };

    private static MenuPrincipal controladorCarga;
    private const float IntervaloFondos = 120f;
    private const float DuracionFundido = 1.5f;

    [SerializeField] private Canvas lienzoInicio;
    [SerializeField] private Texture2D[] fondosInicio;
    [SerializeField] private Texture2D fondoCargaPasarelas;
    [SerializeField] private Texture2D fondoCargaAserradero;

    private Coroutine transicion;
    private GameObject selector;
    private string escenaElegida;
    internal static bool CargandoMision { get; private set; }

    private void Start()
    {
        AudioListener.volume = Mathf.Clamp01(OpcionesJuego.Leer("Volumen", 1f));
#if !UNITY_WEBGL || UNITY_EDITOR
        if (PlayerPrefs.HasKey(OpcionesJuego.Prefijo + "Pantalla"))
            OpcionesJuego.Pantalla(OpcionesJuego.Activa("Pantalla"));
#endif
        CrearBotonesInicio();
        if (lienzoInicio != null && fondosInicio != null && fondosInicio.Length >= 2)
            StartCoroutine(AlternarFondos());
    }

    private void CrearBotonesInicio()
    {
        if (lienzoInicio == null) return;
        var iniciar = lienzoInicio.transform.Find("StartMissionButton") as RectTransform;
        var salir = lienzoInicio.transform.Find("ExitButton") as RectTransform;
        if (iniciar == null || salir == null) return;

        AgregarBotonInicio(iniciar, salir, "Cómo jugar", "HowToPlayButton", -12f, MostrarControles);
        AgregarBotonInicio(iniciar, salir, "Opciones", "OptionsButton", -86f, MostrarOpciones);
        iniciar.anchoredPosition = new Vector2(iniciar.anchoredPosition.x, 62f);
        salir.anchoredPosition = new Vector2(salir.anchoredPosition.x, -160f);
    }

    private static void AgregarBotonInicio(RectTransform iniciar, RectTransform salir, string etiqueta,
        string nombre, float y, UnityEngine.Events.UnityAction accion)
    {
        RectTransform nuevo = Instantiate(iniciar, iniciar.parent);
        nuevo.name = nombre;
        nuevo.SetSiblingIndex(salir.GetSiblingIndex());
        nuevo.anchoredPosition = new Vector2(iniciar.anchoredPosition.x, y);
        nuevo.GetComponentInChildren<TMP_Text>().text = etiqueta;
        Button boton = nuevo.GetComponent<Button>();
        boton.onClick = new Button.ButtonClickedEvent();
        boton.onClick.AddListener(accion);
    }

    private void MostrarControles()
    {
        if (selector != null) return;
        selector = CrearPanel("CÓMO JUGAR", "Elimina robots y cumple los objetivos de cada misión.");
        selector.GetComponent<Image>().color = new Color(0.035f, 0.05f, 0.07f, 0.98f);
        var izquierda = new System.Collections.Generic.List<string>();
        var derecha = new System.Collections.Generic.List<string>();
        foreach (var control in OpcionesJuego.Controles)
        {
            if (!OpcionesJuego.MostrarControl(control.Accion)) continue;

            string tecla = NombreTecla(control.Accion, control.Indice, control.Original);
            if (control.Accion == "Shoot" && OpcionesJuego.Tecla("Shoot", 0).Length == 0)
                tecla += " o Ctrl";

            var columna = control.Accion is "Move" or "Jump" ? izquierda : derecha;
            columna.Add(control.Etiqueta + " · " + tecla);
        }
        izquierda.Add("Mirar y apuntar · Ratón o flechas");
        derecha.Add("Cambiar arma · Rueda");
        if (OpcionesJuego.CambioClase)
        {
            izquierda.Add("Scout · F1");
            derecha.Add("Heavy · F2");
        }

        CrearColumnaControles(izquierda, 0.12f, 0.47f, TextAlignmentOptions.MidlineLeft);
        CrearColumnaControles(derecha, 0.53f, 0.88f, TextAlignmentOptions.MidlineRight);

        var separador = new GameObject("Separador de controles", typeof(RectTransform), typeof(Image));
        var linea = (RectTransform)separador.transform;
        linea.SetParent(selector.transform, false);
        Marco(linea, 0.5f, 0.27f, 0.5f, 0.60f);
        linea.sizeDelta = new Vector2(2f, 0f);
        var imagen = separador.GetComponent<Image>();
        imagen.color = new Color(0.56f, 0.79f, 0.98f, 0.55f);
        imagen.raycastTarget = false;

        AgregarBoton(selector.transform, "VOLVER", CerrarSelector);
        var volver = (RectTransform)selector.GetComponentInChildren<Button>().transform;
        volver.anchorMin = new Vector2(0.28f, 0.12f);
        volver.anchorMax = new Vector2(0.72f, 0.20f);
    }

    private void CrearColumnaControles(System.Collections.Generic.List<string> filas,
        float izquierda, float derecha, TextAlignmentOptions alineacion)
    {
        TextMeshProUGUI texto = CrearTexto(selector.transform, string.Join("\n", filas), 23f,
            new Vector2(izquierda, 0.24f), new Vector2(derecha, 0.63f));
        texto.alignment = alineacion;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 13f;
        texto.fontSizeMax = 23f;
    }

    private IEnumerator AlternarFondos()
    {
        var contenedor = new GameObject("Fondos del menú", typeof(RectTransform), typeof(Image));
        var marco = (RectTransform)contenedor.transform;
        marco.SetParent(lienzoInicio.transform, false);
        marco.SetAsFirstSibling();
        marco.anchorMin = Vector2.zero;
        marco.anchorMax = Vector2.one;
        marco.offsetMin = Vector2.zero;
        marco.offsetMax = Vector2.zero;
        Image baseOscura = contenedor.GetComponent<Image>();
        baseOscura.color = new Color(0.025f, 0.035f, 0.05f);
        baseOscura.raycastTarget = false;

        RawImage fondo = CrearCapaFondo(marco, "Fondo del menú");
        RawImage fundido = CrearCapaFondo(marco, "Transición de fondo");
        MostrarFondo(fondo, fondosInicio[0]);
        fondo.color = Color.white;
        fundido.color = Color.clear;

        int indice = 0;
        double proximoCambio = Time.unscaledTimeAsDouble + IntervaloFondos;
        while (fondo != null)
        {
            while (fondo != null && Time.unscaledTimeAsDouble < proximoCambio) yield return null;
            if (fondo == null) yield break;

            indice = (indice + 1) % fondosInicio.Length;
            MostrarFondo(fundido, fondosInicio[indice]);
            double inicio = Time.unscaledTimeAsDouble;
            proximoCambio = inicio + IntervaloFondos;
            for (float progreso = 0f; progreso < 1f; progreso = (float)((Time.unscaledTimeAsDouble - inicio) / DuracionFundido))
            {
                if (fondo == null) yield break;
                float opacidad = Mathf.SmoothStep(0f, 1f, progreso);
                fundido.color = new Color(1f, 1f, 1f, opacidad);
                yield return null;
            }

            if (fondo == null) yield break;
            MostrarFondo(fondo, fondosInicio[indice]);
            fundido.color = Color.clear;
        }
    }

    private RawImage CrearCapaFondo(RectTransform marco, string nombre)
    {
        var capa = new GameObject(nombre, typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        capa.transform.SetParent(marco, false);
        RawImage imagen = capa.GetComponent<RawImage>();
        imagen.raycastTarget = false;
        capa.GetComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        return imagen;
    }

    private static void MostrarFondo(RawImage capa, Texture2D textura)
    {
        capa.texture = textura;
        capa.GetComponent<AspectRatioFitter>().aspectRatio = (float)textura.width / textura.height;
    }

    // Mantiene la entrada usada por el boton existente del menu.
    public void IniciarMisionPrueba() => MostrarSelectorMisiones();

    public void MostrarSelectorMisiones()
    {
        if (selector != null) return;
        selector = CrearPanel("ELEGIR MISIÓN", "Selecciona el contrato que quieres aceptar.");
        AgregarBotonMision("NIVEL 1  ·  2FORT", Escena2Fort);
        AgregarBotonMision("NIVEL 2  ·  DUSTBOWL", EscenaDustbowl);
        AgregarBotonMision("NIVEL 3  ·  PASARELAS", MisionOriginal.Pasarelas);
        AgregarBotonMision("NIVEL 4  ·  ASERRADERO", MisionOriginal.Aserradero);
        AgregarBoton(selector.transform, "VOLVER", CerrarSelector);
        TextMeshProUGUI puntajes = CrearTexto(selector.transform,
            "ÚLTIMOS PUNTAJES\n" + string.Join("\n",
                ResumirPuntaje("2Fort", Escena2Fort),
                ResumirPuntaje("Dustbowl", EscenaDustbowl),
                ResumirPuntaje("Pasarelas", MisionOriginal.Pasarelas),
                ResumirPuntaje("Aserradero", MisionOriginal.Aserradero)),
            18f, new Vector2(0.72f, 0.76f), new Vector2(0.98f, 0.96f));
        puntajes.alignment = TextAlignmentOptions.TopRight;
        puntajes.enableAutoSizing = true;
        puntajes.fontSizeMin = 11f;
        puntajes.fontSizeMax = 18f;
    }

    private static string ResumirPuntaje(string nombre, string escena)
    {
        int puntaje = PuntajeMision.LeerUltimoPuntaje(escena);
        return puntaje >= 0 ? $"{nombre}  {puntaje} pts" : $"{nombre}  —";
    }

    private void MostrarSelectorPersonaje(string escena)
    {
        escenaElegida = escena;
        DestruirSelector();
        selector = CrearPanel("ELIGE TU CLASE", "Selecciona el personaje con el que iniciarás la misión.");
        AgregarBoton(selector.transform, "SCOUT", () => IniciarMision("Scout"));
        AgregarBoton(selector.transform, "HEAVY", () => IniciarMision("Heavy"));
        AgregarBoton(selector.transform, "VOLVER A MISIONES", () => { DestruirSelector(); MostrarSelectorMisiones(); });
    }

    private void IniciarMision(string clase)
    {
        if (CargandoMision) return;
        PuntajeMision.IniciarRacha();
        PlayerPrefs.SetString(ClaveEscenaMision, escenaElegida);
        PlayerPrefs.SetString(ClaveClaseJugador, clase);
        PlayerPrefs.Save();
        DestruirSelector();
        CargarMision(escenaElegida, this);
    }

    internal static void CargarMision(string escena, MenuPrincipal origen = null)
    {
        if (CargandoMision) return;
        if (controladorCarga == null)
        {
            var objeto = new GameObject("Carga de misiones");
            controladorCarga = objeto.AddComponent<MenuPrincipal>();
            DontDestroyOnLoad(objeto);
        }
        if (origen != null)
        {
            controladorCarga.fondosInicio = origen.fondosInicio;
            controladorCarga.fondoCargaPasarelas = origen.fondoCargaPasarelas;
            controladorCarga.fondoCargaAserradero = origen.fondoCargaAserradero;
        }
        controladorCarga.transicion = controladorCarga.StartCoroutine(controladorCarga.PrepararMision(escena));
    }

    public void SalirDelJuego() => Application.Quit();

    private GameObject CrearPanel(string titulo, string subtitulo)
    {
        var panel = new GameObject("MissionSelection", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;
        Canvas canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = panel.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1024, 768);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
        CrearTexto(panel.transform, titulo, 42, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.86f));
        CrearTexto(panel.transform, subtitulo, 21, new Vector2(0.12f, 0.64f), new Vector2(0.88f, 0.72f));
        return panel;
    }

    private TextMeshProUGUI CrearTexto(Transform padre, string contenido, float tamano, Vector2 min, Vector2 max)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var texto = go.GetComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset; texto.text = contenido; texto.fontSize = tamano;
        texto.color = Color.white; texto.alignment = TextAlignmentOptions.Center; texto.raycastTarget = false;
        return texto;
    }

    private void AgregarBotonMision(string etiqueta, string escena)
    {
        int record = PuntajeMision.LeerMejorPuntaje(escena);
        string detalle = record >= 0 ? $"Mejor puntaje: {record} pts" : "Mejor puntaje: —";
        AgregarBoton(selector.transform, etiqueta, () => MostrarSelectorPersonaje(escena), detalle);
    }

    private void AgregarBoton(Transform padre, string etiqueta, UnityEngine.Events.UnityAction accion, string detalle = null)
    {
        int indice = padre.GetComponentsInChildren<Button>(true).Length;
        var go = new GameObject("Option_" + indice, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(padre, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0.28f, 0.51f - indice * 0.105f);
        rect.anchorMax = new Vector2(0.72f, 0.59f - indice * 0.105f);
        rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        Image imagen = go.GetComponent<Image>(); imagen.color = new Color(0.22f, 0.29f, 0.36f, 1f);
        Button boton = go.GetComponent<Button>(); boton.targetGraphic = imagen; boton.onClick.AddListener(accion);
        if (detalle == null)
        {
            CrearTexto(go.transform, etiqueta, 24, Vector2.zero, Vector2.one);
            return;
        }

        CrearTexto(go.transform, etiqueta, 22f, new Vector2(0f, 0.45f), Vector2.one);
        CrearTexto(go.transform, detalle, 17f, Vector2.zero, new Vector2(1f, 0.48f));
    }

    private void CerrarSelector() { DestruirSelector(); }
    private void DestruirSelector()
    {
        if (selector != null) Destroy(selector);
        selector = null;
    }

    private IEnumerator PrepararMision(string escena)
    {
        CargandoMision = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var panel = new GameObject("MissionBriefing", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image), typeof(CanvasGroup));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.SetParent(transform, false);
        panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;
        Canvas canvas = panel.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 1000;
        CanvasScaler scaler = panel.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1024, 768);
        panel.GetComponent<Image>().color = Color.black;
        var textoObjeto = new GameObject("BriefingText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textoObjeto.transform.SetParent(panel.transform, false);
        RectTransform textoRect = (RectTransform)textoObjeto.transform;
        textoRect.anchorMin = new Vector2(0.12f, 0.2f); textoRect.anchorMax = new Vector2(0.88f, 0.8f); textoRect.offsetMin = Vector2.zero; textoRect.offsetMax = Vector2.zero;
        TextMeshProUGUI texto = textoObjeto.GetComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset; texto.fontSize = 30; texto.color = Color.white; texto.alignment = TextAlignmentOptions.Left;
        texto.textWrappingMode = TextWrappingModes.Normal;
        string mensaje = escena switch
        {
            EscenaDustbowl => "Mercenario,\n\nHas sido contratado para limpiar la zona de Dustbowl. Asegura el terreno para tu cliente y elimina cualquier resistencia que encuentres.\n\nEl trabajo empieza ahora. No lo decepciones.",
            MisionOriginal.Pasarelas => "Mercenario,\n\nRecupera los dosieres de las plataformas de relevo. Limpia los caminos inferiores de robots y entrega los documentos en la extracción del extremo norte.\n\nSe te pagará por cada robot que elimines. Derriba a todos los que puedas.",
            MisionOriginal.Aserradero => "Mercenario,\n\nLos robots controlan el patio y el taller. Recupera el dosier de los patios laterales y entrégalo en la extracción al norte.\n\nSe te pagará por cada robot que elimines. Derriba a todos los que puedas.",
            _ => "Mercenario,\n\nMis informantes confirman que los enemigos esconden dos dosieres en la zona. Elimínalos a todos y recupera ambos documentos.\n\nCumple el encargo y tu recompensa será generosa. No me decepciones."
        };
        texto.text = mensaje; texto.maxVisibleCharacters = 0;
        TextMeshProUGUI avisoSaltar = CrearTexto(panel.transform, "Presiona cualquier tecla para saltar", 19f,
            new Vector2(0.20f, 0.025f), new Vector2(0.97f, 0.10f));
        avisoSaltar.alignment = TextAlignmentOptions.BottomRight;

        // Deja pasar la entrada que activó el botón y garantiza que se vea el encargo.
        yield return null;
        float duracion = Mathf.Clamp(mensaje.Length * 0.045f, 6f, 14f), transcurrido = 0f;
        while (transcurrido < duracion + 1.6f)
        {
            if (transcurrido >= 0.35f && Keyboard.current?.anyKey.wasPressedThisFrame == true) break;
            transcurrido += Time.unscaledDeltaTime;
            texto.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt(mensaje.Length * transcurrido / duracion), 0, mensaje.Length);
            yield return null;
        }
        textoObjeto.SetActive(false);
        avisoSaltar.gameObject.SetActive(false);
        RectTransform indicadorCarga = MostrarPantallaCarga(panelRect, escena, out Texture2D texturaIndicador);
        CanvasGroup grupo = panel.GetComponent<CanvasGroup>(); grupo.alpha = 1f;
        // Deja que la pantalla de carga se dibuje antes de activar la escena.
        yield return null;
        AsyncOperation carga = SceneManager.LoadSceneAsync(escena);
        while (!carga.isDone)
        {
            GirarIndicadorCarga(indicadorCarga);
            yield return null;
        }

        double activacion = Time.unscaledTimeAsDouble;
        GestorInterfaz interfaz = GestorInterfaz.Instancia;
        while (Time.unscaledTimeAsDouble < activacion + 0.5d ||
               (Time.unscaledTimeAsDouble < activacion + 4d &&
                (Texture.streamingTexturePendingLoadCount > 0 || interfaz == null || !interfaz.TableroObjetivosListo)))
        {
            GirarIndicadorCarga(indicadorCarga);
            yield return null;
        }

        transcurrido = 0f;
        while (transcurrido < 0.8f)
        {
            transcurrido += Time.unscaledDeltaTime;
            grupo.alpha = 1f - Mathf.Clamp01(transcurrido / 0.8f);
            GirarIndicadorCarga(indicadorCarga);
            yield return null;
        }
        Destroy(texturaIndicador);
        Destroy(panel);
        transicion = null;
        CargandoMision = false;
    }

    private void OnDestroy()
    {
        if (transicion != null) CargandoMision = false;
    }

    private RectTransform MostrarPantallaCarga(RectTransform panel, string escena, out Texture2D texturaIndicador)
    {
        Texture2D texturaFondo = escena switch
        {
            MisionOriginal.Pasarelas => fondoCargaPasarelas,
            MisionOriginal.Aserradero => fondoCargaAserradero,
            Escena2Fort when fondosInicio != null && fondosInicio.Length > 0 => fondosInicio[0],
            EscenaDustbowl when fondosInicio != null && fondosInicio.Length > 1 => fondosInicio[1],
            _ => null
        };
        if (texturaFondo != null)
        {
            RawImage fondo = CrearCapaFondo(panel, "Fondo de carga");
            MostrarFondo(fondo, texturaFondo);
            fondo.color = new Color(0.65f, 0.65f, 0.65f);
        }

        var estado = new GameObject("Estado de carga", typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)estado.transform;
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-24f, 24f);
        rect.sizeDelta = new Vector2(170f, 54f);
        Image placa = estado.GetComponent<Image>();
        placa.color = new Color(0.025f, 0.035f, 0.05f, 0.85f);
        placa.raycastTarget = false;

        TextMeshProUGUI etiqueta = CrearTexto(rect, "Cargando", 22f,
            new Vector2(0.32f, 0f), Vector2.one);
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;

        var indicador = new GameObject("Círculo de carga", typeof(RectTransform), typeof(RawImage));
        RectTransform circulo = (RectTransform)indicador.transform;
        circulo.SetParent(rect, false);
        circulo.anchorMin = circulo.anchorMax = new Vector2(0f, 0.5f);
        circulo.anchoredPosition = new Vector2(28f, 0f);
        circulo.sizeDelta = new Vector2(28f, 28f);
        texturaIndicador = CrearTexturaIndicador();
        RawImage imagen = indicador.GetComponent<RawImage>();
        imagen.texture = texturaIndicador;
        imagen.raycastTarget = false;
        return circulo;
    }

    private static void GirarIndicadorCarga(RectTransform indicador)
    {
        indicador.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
    }

    private static Texture2D CrearTexturaIndicador()
    {
        const int lado = 64;
        var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false);
        var pixeles = new Color32[lado * lado];
        for (int y = 0; y < lado; y++)
        {
            for (int x = 0; x < lado; x++)
            {
                var punto = new Vector2(x + 0.5f - lado / 2f, y + 0.5f - lado / 2f);
                float borde = Mathf.Clamp01(3.5f - Mathf.Abs(punto.magnitude - 25f));
                float angulo = (Mathf.Atan2(punto.y, punto.x) + Mathf.PI) / (2f * Mathf.PI);
                pixeles[y * lado + x] = new Color32(255, 255, 255, (byte)(255f * borde * angulo));
            }
        }
        textura.SetPixels32(pixeles);
        textura.Apply(false, true);
        return textura;
    }
}
