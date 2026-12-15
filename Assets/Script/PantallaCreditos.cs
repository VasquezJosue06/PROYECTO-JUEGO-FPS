using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static class PantallaCreditos
{
    private static readonly Color Fondo = new Color(0.035f, 0.05f, 0.07f);
    private static readonly Color Secundario = new Color(0.75f, 0.81f, 0.87f);
    private static readonly Color Acento = new Color(0.56f, 0.79f, 0.98f);

    internal static GameObject Mostrar(string textoVolver, UnityAction volver)
    {
        var panel = new GameObject("Créditos", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(Image));
        var canvas = panel.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 600;
        var escala = panel.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(960f, 660f);
        escala.matchWidthOrHeight = 0.5f;
        panel.GetComponent<Image>().color = Fondo;

        RectTransform zona = CrearRect("Desplazamiento", panel.transform);
        Anclar(zona, 0.06f, 0.14f, 0.94f, 0.98f);
        var scroll = zona.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 38f;

        RectTransform vista = CrearRect("Área visible", zona);
        Anclar(vista, 0f, 0f, 1f, 1f);
        vista.offsetMax = new Vector2(-18f, 0f);
        vista.gameObject.AddComponent<RectMask2D>();
        vista.gameObject.AddComponent<Image>().color = Color.clear;
        scroll.viewport = vista;

        RectTransform contenido = CrearRect("Contenido", vista);
        Anclar(contenido, 0f, 1f, 1f, 1f);
        contenido.pivot = new Vector2(0.5f, 1f);
        var lista = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
        lista.padding = new RectOffset(12, 12, 24, 24);
        lista.spacing = 12f;
        lista.childControlWidth = true;
        lista.childControlHeight = true;
        lista.childForceExpandHeight = false;
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contenido;
        CrearBarra(zona, scroll);

        Titulo(contenido, "MERCS VS. MACHINES", 46f, 64f);
        Titulo(contenido, "CRÉDITOS", 28f, 40f);
        Linea(contenido, "Proyecto académico · INACAP 2026-2\nDesarrollo · Equipo de Mercs vs. Machines\nContenido de Team Fortress 2 · Valve",
            23f, 104f, Secundario);
        Linea(contenido, "Gracias por jugar", 23f, 58f, Color.white);

        Titulo(contenido, "RESUMEN GLOBAL", 31f, 52f);
        var filas = new List<(string Nombre, long Centesimas, int Record)>();
        var totales = PuntajeMision.LeerResumenGlobal(filas);
        Linea(contenido, $"Enemigos eliminados   {totales.Bajas:N0}     ·     Muertes   {totales.Muertes:N0}",
            23f, 55f, Color.white);
        Linea(contenido, $"Tiempo total   {InterfazPuntaje.FormatearTiempo(totales.Centesimas)}     ·     Total de récords   {totales.SumaRecords:N0} pts",
            21f, 55f, Color.white);
        Titulo(contenido, "MISIONES JUGADAS", 26f, 48f);
        if (filas.Count == 0)
            Linea(contenido, "Aún no hay misiones registradas.", 21f, 48f, Secundario);
        foreach (var fila in filas)
        {
            string tiempo = fila.Centesimas > 0 ? InterfazPuntaje.FormatearTiempo(fila.Centesimas) : "—";
            string record = fila.Record >= 0 ? $"{fila.Record:N0} pts" : "—";
            Titulo(contenido, fila.Nombre, 24f, 37f);
            Linea(contenido, $"Tiempo acumulado   {tiempo}     ·     Mejor récord   {record}", 21f, 42f, Secundario);
        }

        RectTransform pie = CrearRect("Volver", panel.transform);
        Anclar(pie, 0.24f, 0.025f, 0.76f, 0.11f);
        var fondoBoton = pie.gameObject.AddComponent<Image>();
        fondoBoton.color = new Color(0.22f, 0.29f, 0.36f);
        var boton = pie.gameObject.AddComponent<Button>();
        boton.targetGraphic = fondoBoton;
        boton.onClick.AddListener(() =>
        {
            DestroyPanel(panel);
            volver.Invoke();
        });
        Anclar(Texto(pie, textoVolver, 22f, Color.white).rectTransform, 0.03f, 0f, 0.97f, 1f);
        Canvas.ForceUpdateCanvases();
        scroll.verticalNormalizedPosition = 1f;
        return panel;
    }

    private static void DestroyPanel(GameObject panel)
    {
        panel.SetActive(false);
        Object.Destroy(panel);
    }

    private static void CrearBarra(RectTransform zona, ScrollRect scroll)
    {
        RectTransform carril = CrearRect("Barra de desplazamiento", zona);
        Anclar(carril, 1f, 0f, 1f, 1f);
        carril.offsetMin = new Vector2(-10f, 0f);
        carril.gameObject.AddComponent<Image>().color = new Color(0.11f, 0.16f, 0.22f);
        RectTransform manilla = CrearRect("Manilla", carril);
        Anclar(manilla, 0f, 0f, 1f, 1f);
        Image imagen = manilla.gameObject.AddComponent<Image>();
        imagen.color = Acento;
        var barra = carril.gameObject.AddComponent<Scrollbar>();
        barra.targetGraphic = imagen;
        barra.handleRect = manilla;
        barra.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = barra;
    }

    private static void Titulo(Transform padre, string contenido, float tamano, float alto)
    {
        TMP_Text texto = Linea(padre, contenido, tamano, alto, Acento);
        texto.fontStyle = FontStyles.Bold;
    }

    private static TMP_Text Linea(Transform padre, string contenido, float tamano, float alto, Color color)
    {
        TMP_Text texto = Texto(padre, contenido, tamano, color);
        texto.gameObject.AddComponent<LayoutElement>().preferredHeight = alto;
        return texto;
    }

    private static TMP_Text Texto(Transform padre, string contenido, float tamano, Color color)
    {
        RectTransform rect = CrearRect("Texto", padre);
        var texto = rect.gameObject.AddComponent<TextMeshProUGUI>();
        texto.font = TMP_Settings.defaultFontAsset;
        texto.text = contenido;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = color;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 12f;
        texto.fontSizeMax = tamano;
        texto.raycastTarget = false;
        return texto;
    }

    private static RectTransform CrearRect(string nombre, Transform padre)
    {
        var rect = (RectTransform)new GameObject(nombre, typeof(RectTransform)).transform;
        rect.SetParent(padre, false);
        return rect;
    }

    private static void Anclar(RectTransform rect, float izquierda, float abajo, float derecha, float arriba)
    {
        rect.anchorMin = new Vector2(izquierda, abajo);
        rect.anchorMax = new Vector2(derecha, arriba);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
