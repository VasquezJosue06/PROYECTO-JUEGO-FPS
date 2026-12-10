using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public class GestorInterfaz : MonoBehaviour
{
    internal const float EscalaHud = 0.8f;
    public static GestorInterfaz Instancia;

    [SerializeField] private GameObject interfazImpacto;

    [SerializeField] private GameObject interfazMuerte;
    [Tooltip("Se crea automáticamente copiando la pantalla de Game Over para reutilizar su diseño y botón de reinicio.")]
    [SerializeField] private GameObject interfazVictoria;

    public TextMeshProUGUI textoMunicion;

    [SerializeField] private Image barraVida;
    [SerializeField] private Gradient gradienteVida;
    private TMP_Text porcentajeVida;

    [Header("Dosier")]
    [SerializeField] private Image iconoDosier;
    [SerializeField] private TextMeshProUGUI mensajeDosier;

    [Header("Objetivos de misión")]
    private int enemigosEliminados;
    private int dosieresRecuperados;
    private TextMeshProUGUI textoObjetivos;
    private InterfazPuntaje interfazPuntaje;
    private bool resultadoVisible;
    private RectTransform efectosImpacto;
    private int enemigosRequeridos = 25;
    private int dosieresRequeridos = 2;

    public bool ResultadoVisible => resultadoVisible;
    public bool TableroObjetivosListo { get; private set; }
    public int EnemigosEliminados => PuntoExtraccion.Instancia != null
        ? PuntoExtraccion.Instancia.EnemigosEliminados
        : enemigosEliminados;

    private Transform ContenedorVida
    {
        get
        {
            if (barraVida == null) return null;
            Transform padre = barraVida.transform.parent;
            return padre != null && padre != transform ? padre : barraVida.transform;
        }
    }

    private void Awake()
    {
        Time.timeScale = 1.0f;

        Instancia = this;
        ReducirElementoHud(ContenedorVida);
        if (barraVida != null)
        {
            porcentajeVida = CrearTextoSelector(barraVida.transform, "100%", 24f, Vector2.zero, Vector2.one);
            porcentajeVida.name = "Porcentaje de vida";
            porcentajeVida.fontStyle = FontStyles.Bold;
            porcentajeVida.outlineColor = Color.black;
            porcentajeVida.outlineWidth = 0.20f;
            porcentajeVida.enableAutoSizing = true;
            porcentajeVida.fontSizeMin = 8f;
            porcentajeVida.fontSizeMax = 24f;
        }
        ReducirElementoHud(textoMunicion != null ? textoMunicion.transform : null);
        ReducirElementoHud(transform.Find("CrossHair"));
        ReducirElementoHud(iconoDosier != null ? iconoDosier.transform : null);
        ReducirElementoHud(mensajeDosier != null ? mensajeDosier.transform : null);
        string nombreEscena = SceneManager.GetActiveScene().name;
        bool escena2Fort = nombreEscena == "2Fort Playable";
        bool escenaMision = escena2Fort || nombreEscena == MenuPrincipal.EscenaDustbowl ||
            nombreEscena == MisionOriginal.Pasarelas || nombreEscena == MisionOriginal.Aserradero;
        if (escenaMision)
        {
            CrearInterfazVictoria();
            CrearBotonMenuPrincipal(interfazMuerte);
            CrearBotonCambiarPersonaje(interfazMuerte);
            CrearBotonMenuPrincipal(interfazVictoria);
            CrearListaObjetivos();
            PuntoExtraccion extraccion = FindAnyObjectByType<PuntoExtraccion>();
            if (extraccion != null) ConfigurarObjetivos(extraccion.EnemigosRequeridos, extraccion.DosieresRequeridos);
        }
        if (iconoDosier != null) iconoDosier.gameObject.SetActive(false);
        if (mensajeDosier != null) mensajeDosier.gameObject.SetActive(false);
    }

    private void Start()
    {
        TableroObjetivosListo = textoObjetivos != null && !string.IsNullOrEmpty(textoObjetivos.text);
        PuntoExtraccion extraccion = PuntoExtraccion.Instancia;
        if (extraccion == null) return;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject panel = new GameObject("Puntaje", typeof(RectTransform), typeof(InterfazPuntaje));
        panel.transform.SetParent(canvas.transform, false);
        ReducirElementoHud(panel.transform);
        interfazPuntaje = panel.GetComponent<InterfazPuntaje>();
        interfazPuntaje.Vincular(extraccion.Puntaje);
    }

    public void ActualizarListaObjetivos()
    {
        RefrescarObjetivos();
    }

    public void ConfigurarObjetivos(int enemigos, int dosieres)
    {
        enemigosRequeridos = Mathf.Max(0, enemigos);
        dosieresRequeridos = Mathf.Max(0, dosieres);
        enemigosEliminados = Mathf.Min(enemigosEliminados, enemigosRequeridos);
        dosieresRecuperados = Mathf.Min(dosieresRecuperados, dosieresRequeridos);
        RefrescarObjetivos();
    }

    private void CrearListaObjetivos()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject panel = new GameObject("MissionObjectives", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        ReducirElementoHud(panel.transform);
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(24f, -24f);
        panelRect.sizeDelta = new Vector2(390f, 86f);
        Image fondo = panel.GetComponent<Image>();
        fondo.color = new Color(0.035f, 0.045f, 0.06f, 0.35f);
        fondo.raycastTarget = false;

        GameObject textoObjeto = new GameObject("ObjectiveListText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textoObjeto.transform.SetParent(panel.transform, false);
        RectTransform textoRect = (RectTransform)textoObjeto.transform;
        textoRect.anchorMin = Vector2.zero;
        textoRect.anchorMax = Vector2.one;
        textoRect.offsetMin = new Vector2(14f, 9f);
        textoRect.offsetMax = new Vector2(-10f, -8f);
        textoObjetivos = textoObjeto.GetComponent<TextMeshProUGUI>();
        textoObjetivos.font = TMP_Settings.defaultFontAsset;
        textoObjetivos.fontSize = 20f;
        textoObjetivos.color = Color.white;
        textoObjetivos.alignment = TextAlignmentOptions.Left;
        textoObjetivos.textWrappingMode = TextWrappingModes.NoWrap;
        RefrescarObjetivos();
    }

    public void RegistrarEnemigoEliminado()
    {
        if (PuntoExtraccion.Instancia != null)
        {
            PuntoExtraccion.Instancia.RegistrarEnemigoEliminado();
            return;
        }
        if (enemigosRequeridos <= 0) return;
        enemigosEliminados = Mathf.Min(enemigosEliminados + 1, enemigosRequeridos);
        RefrescarObjetivos();
    }

    public void RegistrarDosierRecuperado()
    {
        dosieresRecuperados = Mathf.Min(dosieresRecuperados + 1, dosieresRequeridos);
        RefrescarObjetivos();
    }

    private void RefrescarObjetivos()
    {
        if (textoObjetivos == null) return;
        int eliminados = EnemigosEliminados;
        bool enemigosCompletados = eliminados >= enemigosRequeridos;
        bool dosieresCompletados = dosieresRecuperados >= dosieresRequeridos;
        if (enemigosCompletados && dosieresCompletados)
        {
            textoObjetivos.text = "<color=#7DE38D>• Ve al punto de extracción</color>";
            return;
        }

        string colorEnemigos = enemigosCompletados ? "#7DE38D" : "#FFFFFF";
        string colorDosieres = dosieresCompletados ? "#7DE38D" : "#FFFFFF";
        string objetivos = "";
        if (enemigosRequeridos > 0)
            objetivos = $"<color={colorEnemigos}>• Eliminar a todos los Enemigos {eliminados}/{enemigosRequeridos}</color>";
        if (dosieresRequeridos > 0)
        {
            if (!string.IsNullOrEmpty(objetivos)) objetivos += "\n";
            objetivos += $"<color={colorDosieres}>• Recuperar los Dosier {dosieresRecuperados}/{dosieresRequeridos}</color>";
        }
        textoObjetivos.text = objetivos;
        RectTransform panelRect = textoObjetivos.transform.parent as RectTransform;
        if (panelRect != null) panelRect.sizeDelta = new Vector2(panelRect.sizeDelta.x, objetivos.Contains("\n") ? 86f : 54f);
    }

    public void MostrarIndicadorImpacto()
    {
        if (resultadoVisible || interfazImpacto == null) return;
        if (efectosImpacto == null)
        {
            efectosImpacto = new GameObject("Efectos de impacto", typeof(RectTransform)).GetComponent<RectTransform>();
            efectosImpacto.SetParent(transform, false);
            UbicarEnPanel(efectosImpacto, 0f, 0f, 1f, 1f);
        }
        Instantiate(interfazImpacto, efectosImpacto);
    }

    public void Reiniciar()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VolverAlMenuPrincipal()
    {
        Time.timeScale = 1.0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Menu Principal");
    }

    public void IniciarMisionPrueba()
    {
        Time.timeScale = 1.0f;
        string escena = PlayerPrefs.GetString(MenuPrincipal.ClaveEscenaMision, "2Fort Playable");
        SceneManager.LoadScene(escena);
    }

    public void SalirDelJuego()
    {
        Application.Quit();
    }

    public void MostrarInterfazMuerte() => MostrarResultado(interfazMuerte, false);

    public void MostrarInterfazVictoria()
    {
        if (resultadoVisible) return;
        if (interfazVictoria == null)
        {
            CrearInterfazVictoria();
            CrearBotonMenuPrincipal(interfazVictoria);
        }
        if (SceneManager.GetActiveScene().name == MisionOriginal.Aserradero)
            CrearBotonCreditos();
        else
            CrearBotonSiguienteMision();
        MostrarResultado(interfazVictoria, true);
    }

    private void CrearBotonCreditos()
    {
        if (interfazVictoria == null) return;
        Button referencia = interfazVictoria.GetComponentInChildren<Button>(true);
        if (referencia == null) return;

        Button boton = Instantiate(referencia, referencia.transform.parent);
        boton.name = "CreditsButton";
        boton.GetComponentInChildren<TMP_Text>(true).text = "CRÉDITOS";
        boton.onClick = new Button.ButtonClickedEvent();
        boton.onClick.AddListener(MostrarCreditos);
    }

    private void MostrarCreditos()
    {
        interfazVictoria.SetActive(false);
        PantallaCreditos.Mostrar("MENÚ PRINCIPAL", VolverAlMenuPrincipal);
    }

    private void CrearBotonSiguienteMision()
    {
        if (interfazVictoria == null) return;
        string siguiente = MenuPrincipal.SiguienteMision(SceneManager.GetActiveScene().name);
        PuntajeMision puntaje = PuntoExtraccion.Instancia?.Puntaje;
        if (siguiente == null || puntaje == null || !Application.CanStreamedLevelBeLoaded(siguiente)) return;

        Button referencia = interfazVictoria.GetComponentInChildren<Button>(true);
        if (referencia == null) return;
        Button boton = Instantiate(referencia, referencia.transform.parent);
        boton.name = "NextMissionBTN";
        TMP_Text texto = boton.GetComponentInChildren<TMP_Text>(true);
        if (texto != null) texto.text = "SIGUIENTE MISIÓN";
        boton.onClick = new Button.ButtonClickedEvent();
        boton.onClick.AddListener(() =>
        {
            if (MenuPrincipal.CargandoMision) return;
            foreach (Button opcion in interfazVictoria.GetComponentsInChildren<Button>())
                opcion.interactable = false;
            puntaje.GuardarDificultadPara(siguiente);
            PlayerPrefs.SetString(MenuPrincipal.ClaveEscenaMision, siguiente);
            PlayerPrefs.Save();
            MenuPrincipal.CargarMision(siguiente);
        });
    }

    private void MostrarResultado(GameObject panel, bool victoria)
    {
        if (resultadoVisible) return;
        resultadoVisible = true;
        OcultarInterfazJuego();
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (panel == null) return;

        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        if (panel.TryGetComponent(out Image fondo)) fondo.color = new Color(0f, 0f, 0f, 0.5f);

        TMP_Text titulo = panel.GetComponentInChildren<TMP_Text>(true);
        if (titulo != null)
        {
            titulo.text = victoria ? "VICTORIA" : "DERROTA";
            titulo.alignment = TextAlignmentOptions.Center;
            titulo.fontSize = 54f;
            UbicarEnPanel(titulo.rectTransform, 0.12f, 0.72f, 0.88f, 0.94f);
        }

        Button[] botones = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < botones.Length; i++)
        {
            float ancho = 0.78f / botones.Length;
            float izquierda = 0.11f + ancho * i;
            UbicarEnPanel((RectTransform)botones[i].transform, izquierda + 0.012f, 0.055f,
                izquierda + ancho - 0.012f, 0.17f);
            TMP_Text etiqueta = botones[i].GetComponentInChildren<TMP_Text>(true);
            if (etiqueta != null)
            {
                if (i == 0) etiqueta.text = "REINTENTAR";
                etiqueta.enableAutoSizing = true;
                etiqueta.fontSizeMin = 11f;
                etiqueta.fontSizeMax = 20f;
            }
        }

        PuntajeMision puntaje = PuntoExtraccion.Instancia?.Puntaje;
        if (puntaje == null) return;

        long centesimas = (long)(puntaje.SegundosTranscurridos * 100d);
        CrearTextoSelector(panel.transform, $"Tiempo de misión  {InterfazPuntaje.FormatearTiempo(centesimas)}", 25f,
            new Vector2(0.12f, 0.65f), new Vector2(0.88f, 0.72f));
        CrearTextoSelector(panel.transform, $"Total de la racha  {PuntajeMision.TotalRacha}", 23f,
            new Vector2(0.12f, 0.60f), new Vector2(0.88f, 0.65f));
        TMP_Text total = CrearTextoSelector(panel.transform, $"Puntaje final  {puntaje.Total}", 36f,
            new Vector2(0.12f, 0.53f), new Vector2(0.88f, 0.60f));
        if (victoria)
        {
            total.text = "Puntaje  0";
            StartCoroutine(AnimarPuntajeVictoria(panel.transform, total, puntaje));
        }
    }

    private IEnumerator AnimarPuntajeVictoria(Transform panel, TMP_Text total, PuntajeMision puntaje)
    {
        var filas = new System.Collections.Generic.List<(string Nombre, int Cantidad, int Puntos)>
        {
            ("Enemigos eliminados", puntaje.RobotsEliminados, PuntajeMision.PuntosPorRobot),
            ("Dosieres recogidos", puntaje.DosieresRecogidos, PuntajeMision.PuntosPorDosier),
            ("Misión completada", 1, PuntajeMision.PuntosPorMision),
            ("Bono sin morir", puntaje.MuertesAcumuladas == 0 ? 1 : 0, PuntajeMision.BonoSinMorir),
            ("Bono por tiempo", puntaje.CompletoDentroDelLimite ? 1 : 0, PuntajeMision.BonoRapido)
        };
        foreach (var ajuste in puntaje.AjustesOpciones)
            filas.Add((ajuste.Nombre, 1, ajuste.Puntos));
        filas.Add(("Muertes acumuladas", puntaje.MuertesAcumuladas, -PuntajeMision.PenalizacionPorMuerte));
        filas.RemoveAll(fila => fila.Cantidad == 0);
        float altoFila = Mathf.Min(0.056f, 0.31f / Mathf.Max(1, filas.Count));
        float tamanoFila = altoFila < 0.038f ? 15f : 20f;

        yield return new WaitForSecondsRealtime(0.25f);
        int acumulado = 0;
        int filasMostradas = 0;
        foreach (var fila in filas)
        {
            float y = 0.53f - ++filasMostradas * altoFila;
            int siguiente = (int)System.Math.Max(0L, acumulado + (long)fila.Cantidad * fila.Puntos);
            TMP_Text detalle = CrearTextoSelector(panel, $"{fila.Nombre}  {fila.Cantidad} × {fila.Puntos:+0;-0}", tamanoFila,
                new Vector2(0.15f, y), new Vector2(0.85f, y + altoFila));

            const float duracion = 0.45f;
            Vector2 posicion = detalle.rectTransform.anchoredPosition;
            for (float tiempo = 0f; tiempo < duracion; tiempo += Time.unscaledDeltaTime)
            {
                float avance = Mathf.SmoothStep(0f, 1f, tiempo / duracion);
                detalle.alpha = avance;
                detalle.rectTransform.anchoredPosition = posicion + Vector2.down * (18f * (1f - avance));
                total.text = $"Puntaje  {Mathf.RoundToInt(Mathf.Lerp(acumulado, siguiente, avance))}";
                yield return null;
            }
            detalle.alpha = 1f;
            detalle.rectTransform.anchoredPosition = posicion;
            acumulado = siguiente;
            total.text = $"Puntaje  {acumulado}";
        }
        total.text = $"Puntaje final  {puntaje.Total}";
    }

    private static void UbicarEnPanel(RectTransform rect, float izquierda, float abajo, float derecha, float arriba)
    {
        rect.anchorMin = new Vector2(izquierda, abajo);
        rect.anchorMax = new Vector2(derecha, arriba);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void ReducirElementoHud(Transform elemento)
    {
        if (elemento != null)
            elemento.localScale = Vector3.Scale(elemento.localScale, new Vector3(EscalaHud, EscalaHud, 1f));
    }

    private void OcultarInterfazJuego()
    {
        Transform contenedorVida = ContenedorVida;
        if (contenedorVida != null) contenedorVida.gameObject.SetActive(false);
        if (textoMunicion != null) textoMunicion.gameObject.SetActive(false);
        if (textoObjetivos != null) textoObjetivos.transform.parent.gameObject.SetActive(false);
        if (interfazPuntaje != null) interfazPuntaje.gameObject.SetActive(false);
        if (iconoDosier != null) iconoDosier.gameObject.SetActive(false);
        if (mensajeDosier != null) mensajeDosier.gameObject.SetActive(false);
        if (efectosImpacto != null) efectosImpacto.gameObject.SetActive(false);
        Transform mira = transform.Find("CrossHair");
        if (mira != null) mira.gameObject.SetActive(false);
    }

    private void CrearInterfazVictoria()
    {
        if (interfazVictoria != null || interfazMuerte == null) return;
        Transform parent = interfazMuerte.transform.parent;
        interfazVictoria = Instantiate(interfazMuerte, parent);
        interfazVictoria.name = "VictoryUi";
        interfazVictoria.SetActive(false);
        TMP_Text titulo = interfazVictoria.GetComponentInChildren<TMP_Text>(true);
        if (titulo != null) titulo.text = "VICTORIA";
    }

    private void CrearBotonMenuPrincipal(GameObject panel)
    {
        if (panel == null) return;

        Button botonReinicio = panel.GetComponentInChildren<Button>(true);
        if (botonReinicio == null) return;

        RectTransform reinicio = botonReinicio.GetComponent<RectTransform>();
        if (reinicio != null) reinicio.anchoredPosition = new Vector2(reinicio.anchoredPosition.x, 42f);

        Transform existente = panel.transform.Find("MainMenuBTN");
        GameObject botonMenu = existente != null
            ? existente.gameObject
            : Instantiate(botonReinicio.gameObject, botonReinicio.transform.parent);
        botonMenu.name = "MainMenuBTN";
        RectTransform menuRect = botonMenu.GetComponent<RectTransform>();
        if (menuRect != null) menuRect.anchoredPosition = new Vector2(menuRect.anchoredPosition.x, -42f);
        TMP_Text textoBotonMenu = botonMenu.GetComponentInChildren<TMP_Text>(true);
        if (textoBotonMenu != null) textoBotonMenu.text = "MENU PRINCIPAL";
        Button botonMenuComponente = botonMenu.GetComponent<Button>();
        botonMenuComponente.onClick = new Button.ButtonClickedEvent();
        botonMenuComponente.onClick.AddListener(VolverAlMenuPrincipal);
    }

    private void CrearBotonCambiarPersonaje(GameObject panel)
    {
        if (panel == null) return;
        Button referencia = panel.GetComponentInChildren<Button>(true);
        if (referencia == null) return;
        Transform existente = panel.transform.Find("ChangeCharacterBTN");
        GameObject boton = existente != null ? existente.gameObject : Instantiate(referencia.gameObject, referencia.transform.parent);
        boton.name = "ChangeCharacterBTN";
        RectTransform rect = boton.GetComponent<RectTransform>();
        if (rect != null) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -126f);
        TMP_Text texto = boton.GetComponentInChildren<TMP_Text>(true);
        if (texto != null) texto.text = "CAMBIAR PERSONAJE";
        Button componente = boton.GetComponent<Button>();
        componente.onClick = new Button.ButtonClickedEvent();
        componente.onClick.AddListener(MostrarSelectorPersonaje);
    }

    private void MostrarSelectorPersonaje()
    {
        if (GameObject.Find("DeathCharacterSelector") != null) return;
        GameObject panel = new GameObject("DeathCharacterSelector", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;
        Canvas canvas = panel.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
        CanvasScaler scaler = panel.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1024, 768);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.5f);
        if (interfazMuerte != null) interfazMuerte.SetActive(false);
        CrearTextoSelector(panel.transform, "ELIGE TU NUEVO PERSONAJE", 36, new Vector2(0.15f, 0.65f), new Vector2(0.85f, 0.78f));
        CrearBotonSelector(panel.transform, "SCOUT", "Scout", 0.53f);
        CrearBotonSelector(panel.transform, "HEAVY", "Heavy", 0.41f);
    }

    private void CrearBotonSelector(Transform padre, string texto, string clase, float y)
    {
        GameObject boton = new GameObject("Select_" + clase, typeof(RectTransform), typeof(Image), typeof(Button));
        boton.transform.SetParent(padre, false);
        RectTransform rect = (RectTransform)boton.transform;
        rect.anchorMin = new Vector2(0.32f, y); rect.anchorMax = new Vector2(0.68f, y + 0.09f); rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        Image imagen = boton.GetComponent<Image>(); imagen.color = new Color(0.22f, 0.29f, 0.36f, 1f);
        Button componente = boton.GetComponent<Button>(); componente.targetGraphic = imagen;
        componente.onClick.AddListener(() => CambiarPersonajeYReiniciar(clase));
        CrearTextoSelector(boton.transform, texto, 26, Vector2.zero, Vector2.one);
    }

    private TextMeshProUGUI CrearTextoSelector(Transform padre, string contenido, float tamano, Vector2 min, Vector2 max)
    {
        GameObject etiqueta = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        etiqueta.transform.SetParent(padre, false);
        RectTransform rect = (RectTransform)etiqueta.transform; rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        TextMeshProUGUI texto = etiqueta.GetComponent<TextMeshProUGUI>(); texto.font = TMP_Settings.defaultFontAsset; texto.text = contenido; texto.fontSize = tamano; texto.color = Color.white; texto.alignment = TextAlignmentOptions.Center; texto.raycastTarget = false;
        return texto;
    }

    private void CambiarPersonajeYReiniciar(string clase)
    {
        PlayerPrefs.SetString(MenuPrincipal.ClaveClaseJugador, clase);
        PlayerPrefs.Save();
        Reiniciar();
    }

    public void ActualizarVida(int vida, int vidaMaxima = 100)
    {
        if (barraVida == null) return;
        float vidaProporcional = Mathf.Clamp01((float)vida / Mathf.Max(1, vidaMaxima));
        if (gradienteVida != null) barraVida.color = gradienteVida.Evaluate(vidaProporcional);
        if (porcentajeVida != null) porcentajeVida.text = $"{Mathf.RoundToInt(vidaProporcional * 100f)}%";
        barraVida.fillAmount = vidaProporcional;

    }

    public bool MostrarMensajeDosier(Sprite icono, string mensaje, float duracion)
    {
        if (resultadoVisible) return true;
        bool mostrado = false;
        if (iconoDosier != null)
        {
            iconoDosier.sprite = icono;
            iconoDosier.gameObject.SetActive(icono != null);
            mostrado = icono != null;
        }
        if (mensajeDosier != null)
        {
            mensajeDosier.text = mensaje;
            mensajeDosier.gameObject.SetActive(!string.IsNullOrWhiteSpace(mensaje));
            CancelInvoke(nameof(OcultarMensajeDosier));
            if (duracion > 0f) Invoke(nameof(OcultarMensajeDosier), duracion);
            mostrado |= !string.IsNullOrWhiteSpace(mensaje);
        }
        return mostrado;
    }

    private void OcultarMensajeDosier()
    {
        if (mensajeDosier != null) mensajeDosier.gameObject.SetActive(false);
    }
}

