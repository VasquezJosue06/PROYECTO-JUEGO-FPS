using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;
using UnityEngine.UI;

public class MenuPrincipal : MonoBehaviour
{
    public const string ClaveEscenaMision = "MisionSeleccionada";
    public const string ClaveClaseJugador = "ClaseJugadorSeleccionada";
    private const string Escena2Fort = "2Fort Playable";
    private const string EscenaDustbowl = "Dustbowl Playable";
    private Coroutine transicion;
    private GameObject selector;
    private string escenaElegida;

    // Mantiene la entrada usada por el boton existente del menu.
    public void IniciarMisionPrueba() => MostrarSelectorMisiones();

    public void MostrarSelectorMisiones()
    {
        if (selector != null) return;
        selector = CrearPanel("ELEGIR MISIÓN", "Selecciona el contrato que quieres aceptar.");
        AgregarBoton(selector.transform, "NIVEL 1  ·  2FORT", () => MostrarSelectorPersonaje(Escena2Fort));
        AgregarBoton(selector.transform, "NIVEL 2  ·  DUSTBOWL", () => MostrarSelectorPersonaje(EscenaDustbowl));
        AgregarBoton(selector.transform, "VOLVER", CerrarSelector);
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
        if (transicion != null) return;
        PlayerPrefs.SetString(ClaveEscenaMision, escenaElegida);
        PlayerPrefs.SetString(ClaveClaseJugador, clase);
        PlayerPrefs.Save();
        DestruirSelector();
        transicion = StartCoroutine(PrepararMision(escenaElegida));
    }

    public void SalirDelJuego() => Application.Quit();

    public static string ConsumirMensajeMision()
    {
        string mensaje = PlayerPrefs.GetString("BriefingMisionPendiente", "");
        PlayerPrefs.DeleteKey("BriefingMisionPendiente");
        PlayerPrefs.Save();
        return mensaje;
    }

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
        panel.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.05f, 0.97f);
        CrearTexto(panel.transform, titulo, 42, new Vector2(0.1f, 0.72f), new Vector2(0.9f, 0.86f));
        CrearTexto(panel.transform, subtitulo, 21, new Vector2(0.12f, 0.64f), new Vector2(0.88f, 0.72f));
        return panel;
    }

    private void CrearTexto(Transform padre, string contenido, float tamano, Vector2 min, Vector2 max)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
        var texto = go.GetComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset; texto.text = contenido; texto.fontSize = tamano;
        texto.color = Color.white; texto.alignment = TextAlignmentOptions.Center; texto.raycastTarget = false;
    }

    private void AgregarBoton(Transform padre, string etiqueta, UnityEngine.Events.UnityAction accion)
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
        CrearTexto(go.transform, etiqueta, 24, Vector2.zero, Vector2.one);
    }

    private void CerrarSelector() { DestruirSelector(); }
    private void DestruirSelector()
    {
        if (selector != null) Destroy(selector);
        selector = null;
    }

    private IEnumerator PrepararMision(string escena)
    {
        Time.timeScale = 1f; Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        var panel = new GameObject("MissionBriefing", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(Image), typeof(CanvasGroup));
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;
        Canvas canvas = panel.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 1000;
        CanvasScaler scaler = panel.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1024, 768);
        DontDestroyOnLoad(panel); DontDestroyOnLoad(gameObject);
        panel.GetComponent<Image>().color = Color.black;
        var textoObjeto = new GameObject("BriefingText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textoObjeto.transform.SetParent(panel.transform, false);
        RectTransform textoRect = (RectTransform)textoObjeto.transform;
        textoRect.anchorMin = new Vector2(0.12f, 0.2f); textoRect.anchorMax = new Vector2(0.88f, 0.8f); textoRect.offsetMin = Vector2.zero; textoRect.offsetMax = Vector2.zero;
        TextMeshProUGUI texto = textoObjeto.GetComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset; texto.fontSize = 30; texto.color = Color.white; texto.alignment = TextAlignmentOptions.Left;
        texto.textWrappingMode = TextWrappingModes.Normal;
        string mensaje = escena == EscenaDustbowl
            ? "Mercenario,\n\nHas sido contratado para limpiar la zona de Dustbowl. Asegura el terreno para tu cliente y elimina cualquier resistencia que encuentres.\n\nEl trabajo empieza ahora. No lo decepciones."
            : "Mercenario,\n\nMis informantes confirman que los enemigos esconden dos dosieres en la zona. Elimínalos a todos y recupera ambos documentos.\n\nCumple el encargo y tu recompensa será generosa. No me decepciones.";
        texto.text = mensaje; texto.maxVisibleCharacters = 0;
        float duracion = Mathf.Clamp(mensaje.Length * 0.045f, 6f, 14f), transcurrido = 0f;
        while (transcurrido < duracion)
        {
            transcurrido += Time.unscaledDeltaTime;
            texto.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt(mensaje.Length * transcurrido / duracion), 0, mensaje.Length);
            yield return null;
        }
        texto.maxVisibleCharacters = mensaje.Length; yield return new WaitForSecondsRealtime(1.6f);
        PlayerPrefs.SetString("BriefingMisionPendiente", escena == EscenaDustbowl ? "Contrato: limpia la zona de Dustbowl" : "Briefing recibido");
        PlayerPrefs.Save();
        CanvasGroup grupo = panel.GetComponent<CanvasGroup>(); grupo.alpha = 1f;
        AsyncOperation carga = SceneManager.LoadSceneAsync(escena);
        while (!carga.isDone) yield return null;
        transcurrido = 0f;
        while (transcurrido < 0.8f) { transcurrido += Time.unscaledDeltaTime; grupo.alpha = 1f - Mathf.Clamp01(transcurrido / 0.8f); yield return null; }
        Destroy(panel); Destroy(gameObject);
    }
}
