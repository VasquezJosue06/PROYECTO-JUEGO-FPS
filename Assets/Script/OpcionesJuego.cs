using UnityEngine;
using UnityEngine.InputSystem;

internal static class OpcionesJuego
{
    internal const string Prefijo = "Opciones:";
    internal static bool CambioClase => Activa("CambioClase");
    internal static bool Dios => Activa("Dios");
    internal static bool Demonio => Activa("Demonio");
    internal static bool Regeneracion => Activa("Regeneracion");
    internal static bool MunicionInfinita => Dios || Activa("Municion");
    internal static bool Activa(string clave) => PlayerPrefs.GetInt(Prefijo + clave, 0) != 0;
    internal static float Leer(string clave, float valor) => PlayerPrefs.GetFloat(Prefijo + clave, valor);

    internal static void Guardar(string clave, float valor)
    {
        PlayerPrefs.SetFloat(Prefijo + clave, valor);
        PlayerPrefs.Save();
    }

    internal static void Guardar(string clave, bool valor)
    {
        PlayerPrefs.SetInt(Prefijo + clave, valor ? 1 : 0);
        PlayerPrefs.Save();
    }

    internal static void Pantalla(bool completa)
    {
        Screen.fullScreenMode = completa ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.fullScreen = completa;
    }

    internal static readonly (string Etiqueta, string Accion, int Indice, string Original)[] Controles =
    {
        ("Avanzar", "Move", 1, "w"), ("Retroceder", "Move", 2, "s"),
        ("Izquierda", "Move", 3, "a"), ("Derecha", "Move", 4, "d"),
        ("Saltar", "Jump", 0, "space"), ("Disparar", "Shoot", 0, "leftButton"),
        ("Recargar", "Reload", 0, "r"), ("Recoger arma", "PickUp", 0, "e"),
        ("Soltar arma", "Drop", 0, "g"), ("Arma principal", "Change_K", 0, "1"),
        ("Arma secundaria", "Change_K", 1, "2"), ("Arma anterior", "Change_Q", 0, "q"),
        ("Girar minigun", "MinigunSpin", 0, "rightButton")
    };

    internal static bool MostrarControl(string accion) =>
        accion is not ("PickUp" or "Drop" or "MinigunSpin");

    internal static string Tecla(string accion, int indice) =>
        PlayerPrefs.GetString(Prefijo + accion + indice, "");

    internal static void GuardarTecla(string accion, int indice, string tecla)
    {
        PlayerPrefs.SetString(Prefijo + accion + indice, tecla);
        PlayerPrefs.Save();
    }

    internal static void AplicarControles(UnityEngine.InputSystem.PlayerInput jugador)
    {
        if (jugador == null || jugador.actions == null) return;
        foreach (var control in Controles)
        {
            string tecla = Tecla(control.Accion, control.Indice);
            if (tecla.Length == 0 || control.Accion == "MinigunSpin") continue;
            string ruta = "<Keyboard>/" + tecla;
            jugador.actions.FindAction("OnFoot/" + control.Accion)?.ApplyBindingOverride(control.Indice, ruta);
            if (control.Accion == "Shoot")
                jugador.actions.FindAction("OnFoot/ShootRelease")?.ApplyBindingOverride(0, ruta);
        }
    }
}
