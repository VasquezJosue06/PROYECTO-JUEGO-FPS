using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class InterfazPuntaje : MonoBehaviour
{
    private const float DuracionTransicion = 0.18f;
    private const float DuracionVisible = 3f;
    private static readonly Vector2 SuperiorDerecha = new Vector2(1f, 1f);

    private PuntajeMision puntaje;
    private TextMeshProUGUI textoTiempo;
    private long centesimasMostradas = -1;
    private TextMeshProUGUI textoTotal;
    private RectTransform avisos;
    private Coroutine pulso;

    public void Vincular(PuntajeMision modelo)
    {
        puntaje = modelo;
        Colocar((RectTransform)transform, SuperiorDerecha, SuperiorDerecha,
            new Vector2(-24f, -24f), new Vector2(240f, 36f));

        textoTiempo = CrearTexto(transform, "Tiempo", 20f, TextAlignmentOptions.Right);
        Colocar(textoTiempo.rectTransform, SuperiorDerecha, SuperiorDerecha,
            Vector2.zero, new Vector2(240f, 25f));
        ActualizarTiempo();

        textoTotal = CrearTexto(transform, "Total", 25f, TextAlignmentOptions.Right);
        Colocar(textoTotal.rectTransform, SuperiorDerecha, SuperiorDerecha,
            new Vector2(0f, -26f), new Vector2(240f, 36f));

        avisos = new GameObject("Cambios de puntaje", typeof(RectTransform), typeof(VerticalLayoutGroup))
            .GetComponent<RectTransform>();
        avisos.SetParent(transform, false);
        Colocar(avisos, SuperiorDerecha, SuperiorDerecha, new Vector2(0f, -66f), new Vector2(240f, 0f));
        VerticalLayoutGroup lista = avisos.GetComponent<VerticalLayoutGroup>();
        lista.childAlignment = TextAnchor.UpperRight;
        lista.childForceExpandHeight = false;
        lista.childControlHeight = false;
        lista.spacing = 3f;

        ActualizarTotal();
        puntaje.Cambiado += MostrarCambio;
    }

    private void Update()
    {
        if (puntaje != null) ActualizarTiempo();
    }

    private void ActualizarTiempo()
    {
        long centesimas = (long)(puntaje.SegundosTranscurridos * 100d);
        if (centesimas == centesimasMostradas) return;
        centesimasMostradas = centesimas;
        textoTiempo.text = FormatearTiempo(centesimas);
    }

    internal static string FormatearTiempo(long centesimas)
    {
        long segundos = centesimas / 100;
        return $"{segundos / 60:00}:{segundos % 60:00}.{centesimas % 100:00}";
    }

    private void OnDestroy()
    {
        if (puntaje != null) puntaje.Cambiado -= MostrarCambio;
    }

    private void ActualizarTotal()
    {
        textoTotal.text = $"Puntaje  {puntaje.Total}";
    }

    private void MostrarCambio(int puntos)
    {
        if (!isActiveAndEnabled) return;
        ActualizarTotal();
        RectTransform fila = new GameObject("Cambio", typeof(RectTransform)).GetComponent<RectTransform>();
        fila.SetParent(avisos, false);
        fila.sizeDelta = new Vector2(240f, 24f);
        TextMeshProUGUI etiqueta = CrearTexto(fila, "Etiqueta", 20f, TextAlignmentOptions.Right);
        Colocar(etiqueta.rectTransform, SuperiorDerecha, SuperiorDerecha, Vector2.zero, fila.sizeDelta);
        etiqueta.text = $"{puntos:+000;-000} pts";
        etiqueta.color = puntos > 0 ? new Color(0.63f, 1f, 0.68f) : new Color(1f, 0.55f, 0.55f);
        StartCoroutine(AnimarAviso(fila.gameObject, etiqueta));

        if (puntos <= 0) return;
        if (pulso != null) StopCoroutine(pulso);
        pulso = StartCoroutine(AnimarTotal());
    }

    private IEnumerator AnimarAviso(GameObject fila, TextMeshProUGUI etiqueta)
    {
        float duracion = DuracionVisible + 2f * DuracionTransicion;
        for (float tiempo = 0f; tiempo < duracion; tiempo += Time.unscaledDeltaTime)
        {
            float visible = Mathf.Clamp01(Mathf.Min(tiempo, duracion - tiempo) / DuracionTransicion);
            etiqueta.alpha = visible;
            etiqueta.rectTransform.anchoredPosition = new Vector2((1f - visible) * 14f, 0f);
            yield return null;
        }
        Destroy(fila);
    }

    private IEnumerator AnimarTotal()
    {
        const float duracion = 0.32f;
        for (float tiempo = 0f; tiempo < duracion; tiempo += Time.unscaledDeltaTime)
        {
            float escala = 1f + 0.15f * Mathf.Sin(Mathf.PI * tiempo / duracion);
            textoTotal.rectTransform.localScale = new Vector3(escala, escala, 1f);
            yield return null;
        }
        textoTotal.rectTransform.localScale = Vector3.one;
        pulso = null;
    }

    private static TextMeshProUGUI CrearTexto(Transform padre, string nombre, float tamano, TextAlignmentOptions alineacion)
    {
        TextMeshProUGUI texto = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        texto.transform.SetParent(padre, false);
        texto.font = TMP_Settings.defaultFontAsset;
        texto.fontSize = tamano;
        texto.alignment = alineacion;
        texto.raycastTarget = false;
        return texto;
    }

    private static void Colocar(RectTransform rect, Vector2 ancla, Vector2 pivote, Vector2 posicion, Vector2 tamano)
    {
        rect.anchorMin = ancla;
        rect.anchorMax = ancla;
        rect.pivot = pivote;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
    }
}
