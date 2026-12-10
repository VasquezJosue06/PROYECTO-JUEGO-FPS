using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class MenuPrincipal
{
    private TMP_Text descripcionOpcion;
    private Action<string> reasignarTecla;

    private void Update()
    {
        if (reasignarTecla == null || Keyboard.current == null) return;
        foreach (var tecla in Keyboard.current.allKeys)
        {
            if (!tecla.wasPressedThisFrame) continue;
            if (tecla.keyCode == Key.Escape)
            {
                reasignarTecla = null;
                AbrirOpciones(true);
                return;
            }

            if (tecla.keyCode is Key.F1 or Key.F2 or Key.UpArrow or Key.DownArrow or Key.LeftArrow or Key.RightArrow)
            {
                descripcionOpcion.text = "F1 y F2 se reservan para las clases y las flechas para la cámara.";
                return;
            }
            if (tecla.keyCode == Key.None) return;

            Action<string> guardar = reasignarTecla;
            reasignarTecla = null;
            guardar(tecla.name);
            return;
        }
    }

    private void MostrarOpciones() => AbrirOpciones(false);

    private void AbrirOpciones(bool controles)
    {
        DestruirSelector();
        reasignarTecla = null;
        selector = CrearPanel(controles ? "CAMBIAR CONTROLES" : "OPCIONES", "");
        selector.GetComponent<Image>().color = new Color(0.035f, 0.05f, 0.07f, 1f);
        TMP_Text titulo = selector.GetComponentInChildren<TMP_Text>();
        Marco(titulo.rectTransform, 0.08f, 0.9f, 0.92f, 0.99f);
        descripcionOpcion = CrearTexto(selector.transform, "", 18f,
            new Vector2(0.06f, 0.105f), new Vector2(0.94f, 0.157f));

        if (controles)
        {
            CrearConfiguracionControles();
            BotonOpcion("VOLVER", "Vuelve a las opciones del juego.", MostrarOpciones, 0.32f, 0.68f, 0.035f);
            return;
        }

        TextoOpcion("PANTALLA", 0.83f);
        BotonOpcion("PANTALLA COMPLETA", "Amplía el juego para ocupar la pantalla.", () => CambiarPantalla(true), 0.34f, 0.62f, 0.83f);
        BotonOpcion("VENTANA", "Vuelve a la vista en ventana.", () => CambiarPantalla(false), 0.65f, 0.92f, 0.83f);
        CrearBarra("Volumen", "Volumen general del juego.", 0.758f, 0f, 100f, 100f, "%", valor => AudioListener.volume = valor / 100f);
        CrearBarra("Fov", "Campo de visión vertical del jugador, de 90° a 120°.", 0.686f, 90f, 120f, 100f, "°", _ => { });
        CrearBarra("Sensibilidad", "Velocidad de la cámara al mover el ratón.", 0.614f, 0.02f, 0.5f, 0.12f, "", _ => { });
        BotonOpcion("CAMBIAR CONTROLES", "Elige nuevas teclas para jugar. La cámara conserva sus controles.",
            () => AbrirOpciones(true), 0.08f, 0.49f, 0.536f);
        CrearCasilla("InvertirEjeY", "Invertir eje Y",
            "Al mover el ratón hacia arriba o pulsar la flecha arriba, la cámara mira hacia abajo.", 0.536f, 0.51f);

        TextoOpcion("MODO EXPERIMENTAL", 0.461f);
        CrearCasilla("CambioClase", "Cambiar personaje", "F1 elige Scout y F2 elige Heavy. Conserva el porcentaje de vida y munición.",
            0.391f, 0.08f);
        CrearCasilla("Dios", "Modo dios", "Activa invulnerabilidad, munición infinita y saltos aéreos ilimitados.",
            0.391f, 0.51f);
        CrearCasilla("Demonio", "Modo demonio", "A los cinco segundos llegan refuerzos sin límite. Los robots persiguen y atacan desde el inicio.",
            0.321f, 0.08f);

        CrearCasilla("Municion", "Munición infinita", "Las armas pueden disparar sin gastar munición ni recargar.",
            0.321f, 0.51f);
        CrearCasilla("Regeneracion", "Regeneración de vida", "Recuperas 5% de vida por segundo tras pasar tres segundos sin recibir daño.",
            0.251f, 0.08f);
        BotonOpcion("RESETEAR PUNTAJES", "Borra los récords, últimos puntajes y la racha de todas las misiones.",
            ConfirmarReset, 0.08f, 0.35f, 0.035f);
        BotonOpcion("CRÉDITOS", "Abre los créditos y el resumen de campaña.", MostrarCreditos, 0.365f, 0.635f, 0.035f);
        BotonOpcion("VOLVER", "Cierra las opciones.", CerrarSelector, 0.65f, 0.92f, 0.035f);
    }

    private void MostrarCreditos()
    {
        DestruirSelector();
        selector = PantallaCreditos.Mostrar("VOLVER A OPCIONES", MostrarOpciones);
    }

    private void CambiarPantalla(bool completa)
    {
        OpcionesJuego.Pantalla(completa);
        OpcionesJuego.Guardar("Pantalla", completa);
    }

    private void ConfirmarReset()
    {
        DestruirSelector();
        selector = CrearPanel("¿RESETEAR PUNTAJES?", "Se borrarán todos los récords y últimos puntajes.");
        selector.GetComponent<Image>().color = new Color(0.035f, 0.05f, 0.07f, 1f);
        AgregarBoton(selector.transform, "CANCELAR", MostrarOpciones);
        AgregarBoton(selector.transform, "BORRAR PUNTAJES", () =>
        {
            PuntajeMision.ResetearPuntajes();
            MostrarOpciones();
            descripcionOpcion.text = "Se borraron los puntajes.";
        });
    }

    private void CrearConfiguracionControles()
    {
        int indice = 0;
        foreach (var control in OpcionesJuego.Controles)
        {
            if (!OpcionesJuego.MostrarControl(control.Accion)) continue;

            float x = indice % 2 == 0 ? 0.08f : 0.51f;
            float y = 0.80f - indice / 2 * 0.082f;
            indice++;
            string descripcion = "Haz clic para elegir una tecla para " + control.Etiqueta.ToLowerInvariant() + ".";
            BotonOpcion(control.Etiqueta + " · " + NombreTecla(control.Accion, control.Indice, control.Original),
                descripcion, () =>
                {
                    descripcionOpcion.text = "Pulsa una tecla para " + control.Etiqueta.ToLowerInvariant() + ". Esc cancela.";
                    reasignarTecla = tecla =>
                    {
                        foreach (var otro in OpcionesJuego.Controles)
                        {
                            if (otro.Accion == control.Accion && otro.Indice == control.Indice) continue;
                            string actual = OpcionesJuego.Tecla(otro.Accion, otro.Indice);
                            if (tecla != (actual.Length == 0 ? otro.Original : actual)) continue;
                            AbrirOpciones(true);
                            descripcionOpcion.text = "Esa tecla ya está asignada a " + otro.Etiqueta + ".";
                            return;
                        }
                        OpcionesJuego.GuardarTecla(control.Accion, control.Indice, tecla);
                        AbrirOpciones(true);
                    };
                }, x, x + 0.41f, y);
        }
        BotonOpcion("RESTAURAR TECLAS", "Restaura los controles originales.", () =>
        {
            foreach (var control in OpcionesJuego.Controles)
                OpcionesJuego.GuardarTecla(control.Accion, control.Indice, "");
            AbrirOpciones(true);
        }, 0.51f, 0.92f, 0.80f - (indice + 1) / 2 * 0.082f);
    }

    private static string NombreTecla(string accion, int indice, string original)
    {
        string tecla = OpcionesJuego.Tecla(accion, indice);
        if (tecla.Length == 0) tecla = original;
        return tecla switch
        {
            "leftButton" => "Clic izquierdo",
            "rightButton" => "Clic derecho",
            "space" => "Espacio",
            _ => tecla.ToUpperInvariant()
        };
    }

    private void TextoOpcion(string texto, float y)
    {
        var etiqueta = CrearTexto(selector.transform, texto, 21f,
            new Vector2(0.08f, y), new Vector2(0.33f, y + 0.058f));
        etiqueta.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private Button BotonOpcion(string texto, string descripcion, UnityEngine.Events.UnityAction accion,
        float izquierda, float derecha, float y)
    {
        var objeto = new GameObject(texto, typeof(RectTransform), typeof(Image), typeof(Button));
        objeto.transform.SetParent(selector.transform, false);
        Marco((RectTransform)objeto.transform, izquierda, y, derecha, y + 0.058f);
        Image imagen = objeto.GetComponent<Image>();
        imagen.color = new Color(0.22f, 0.29f, 0.36f);
        Button boton = objeto.GetComponent<Button>();
        boton.targetGraphic = imagen;
        boton.onClick.AddListener(accion);
        var etiqueta = CrearTexto(objeto.transform, texto, 20f, Vector2.zero, Vector2.one);
        etiqueta.enableAutoSizing = true;
        etiqueta.fontSizeMin = 12f;
        etiqueta.fontSizeMax = 20f;
        AgregarDescripcion(objeto, descripcion);
        return boton;
    }

    private void CrearCasilla(string clave, string etiqueta, string descripcion, float y, float x)
    {
        bool activa = OpcionesJuego.Activa(clave);
        TMP_Text texto = null;
        Button boton = BotonOpcion((activa ? "[X]  " : "[ ]  ") + etiqueta, descripcion, () =>
        {
            activa = !activa;
            OpcionesJuego.Guardar(clave, activa);
            texto.text = (activa ? "[X]  " : "[ ]  ") + etiqueta;
        }, x, x + 0.41f, y);
        texto = boton.GetComponentInChildren<TMP_Text>();
    }

    private void CrearBarra(string clave, string descripcion, float y, float min, float max,
        float valorInicial, string sufijo, Action<float> aplicar)
    {
        TextoOpcion(clave == "Fov" ? "FOV" : clave, y);
        var objeto = new GameObject(clave, typeof(RectTransform), typeof(Image), typeof(Slider));
        objeto.transform.SetParent(selector.transform, false);
        Marco((RectTransform)objeto.transform, 0.34f, y + 0.014f, 0.79f, y + 0.044f);
        objeto.GetComponent<Image>().color = new Color(0.17f, 0.23f, 0.30f);
        RectTransform carril = new GameObject("Carril", typeof(RectTransform)).GetComponent<RectTransform>();
        carril.SetParent(objeto.transform, false);
        Marco(carril, 0.028f, 0f, 0.972f, 1f);
        Image manilla = new GameObject("Manilla", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        manilla.transform.SetParent(carril, false);
        manilla.color = new Color(0.56f, 0.79f, 0.98f);
        manilla.rectTransform.sizeDelta = new Vector2(22f, 8f);
        Slider barra = objeto.GetComponent<Slider>();
        barra.handleRect = manilla.rectTransform;
        barra.targetGraphic = manilla;
        barra.minValue = min;
        barra.maxValue = max;
        barra.wholeNumbers = min >= 1f || clave == "Volumen";

        float valor = clave == "Volumen" ? AudioListener.volume * 100f : OpcionesJuego.Leer(clave, valorInicial);
        barra.SetValueWithoutNotify(valor);
        TMP_Text texto = CrearTexto(selector.transform, valor.ToString("0.00") + sufijo, 20f,
            new Vector2(0.81f, y), new Vector2(0.92f, y + 0.058f));
        string Formato(float v) => v.ToString(barra.wholeNumbers ? "0" : "0.00") + sufijo;
        texto.text = Formato(barra.value);
        barra.onValueChanged.AddListener(nuevo =>
        {
            OpcionesJuego.Guardar(clave, clave == "Volumen" ? nuevo / 100f : nuevo);
            texto.text = Formato(nuevo);
            aplicar(nuevo);
        });
        AgregarDescripcion(objeto, descripcion);
    }

    private void AgregarDescripcion(GameObject objeto, string descripcion)
    {
        EventTrigger eventos = objeto.AddComponent<EventTrigger>();
        var entrar = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        entrar.callback.AddListener(_ => { if (reasignarTecla == null && descripcionOpcion != null) descripcionOpcion.text = descripcion; });
        eventos.triggers.Add(entrar);
        var salir = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        salir.callback.AddListener(_ =>
        {
            if (reasignarTecla == null && descripcionOpcion != null && descripcionOpcion.text == descripcion)
                descripcionOpcion.text = "";
        });
        eventos.triggers.Add(salir);
    }

    private static void Marco(RectTransform rect, float izquierda, float abajo, float derecha, float arriba)
    {
        rect.anchorMin = new Vector2(izquierda, abajo);
        rect.anchorMax = new Vector2(derecha, arriba);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
