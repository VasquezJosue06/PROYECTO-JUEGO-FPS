using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PuntajeMision : MonoBehaviour
{
    public const int PuntosPorRobot = 100;
    public const int PuntosPorDosier = 500;
    public const int PuntosPorMision = 1000;
    public const int BonoSinMorir = 500;
    public const int BonoRapido = 250;
    public const int PenalizacionPorMuerte = 500;
    private const float LimiteRapidoSegundos = 150f;
    private const float LimiteRapidoDustbowlSegundos = 170f;

    internal const int AjusteCambioClase = -500;
    internal const int AjusteDios = -1000;
    internal const int AjusteMunicion = -500;
    internal const int AjusteRegeneracion = -250;
    internal const int AjusteDemonio = 2000;

    private readonly List<(string Nombre, int Puntos)> ajustesOpciones = new();
    internal IReadOnlyList<(string Nombre, int Puntos)> AjustesOpciones => ajustesOpciones;

    [Serializable]
    private sealed class HistorialMision
    {
        public long Bajas, Muertes, Centesimas;
        public long Intentos;
    }

    private static readonly Dictionary<string, int> puntajesRacha = new Dictionary<string, int>();
    private static readonly (string Escena, string Nombre)[] misiones =
    {
        (MenuPrincipal.Escena2Fort, "2Fort"), (MenuPrincipal.EscenaDustbowl, "Dustbowl"),
        (MisionOriginal.Pasarelas, "Pasarelas"), (MisionOriginal.Aserradero, "Aserradero")
    };
    public static long TotalRacha { get; private set; }

    private double? inicio;
    private double? fin;
    private bool finalizada;
    private string escenaMision;
    private string claveMuertes;
    private float dificultadInicial;

    public double SegundosTranscurridos => inicio.HasValue ? (fin ?? Time.timeAsDouble) - inicio.Value : 0d;
    public int RobotsEliminados { get; private set; }
    public int DosieresRecogidos { get; private set; }
    public int MuertesAcumuladas { get; private set; }
    public float DificultadAdaptativa
    {
        get
        {
            // El apoyo crece desde la segunda muerte y se conserva entre reintentos de la misión.
            float apoyo = Mathf.Clamp01((MuertesAcumuladas - 1) / 4f);
            float progreso = Mathf.Clamp01((RobotsEliminados + 4f * DosieresRecogidos) / 16f);
            float ajuste = progreso * (1f - apoyo) - apoyo;
            return ajuste < 0f
                ? Mathf.Lerp(dificultadInicial, -1f, -ajuste)
                : Mathf.Lerp(dificultadInicial, 1f, ajuste);
        }
    }
    public bool CompletoDentroDelLimite { get; private set; }
    public int Total { get; private set; }
    public event Action<int> Cambiado;

    public static int LeerMejorPuntaje(string escena) => PlayerPrefs.GetInt(ClaveMejorPuntaje(escena), -1);

    public static int LeerUltimoPuntaje(string escena) =>
        PlayerPrefs.GetInt(ClaveUltimoPuntaje(escena), LeerMejorPuntaje(escena));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    internal static void IniciarRacha()
    {
        puntajesRacha.Clear();
        TotalRacha = 0;
    }

    private static string ClaveUltimoPuntaje(string escena) => "UltimoPuntajeMision:" + escena;
    private static string ClaveMejorPuntaje(string escena) => "MejorPuntajeMision:" + escena;
    private static string ClaveDificultad(string escena) => "DificultadInicialMision:" + escena;

    private static string ClaveHistorial(string escena) => "HistorialMision:" + escena;

    private static HistorialMision LeerHistorial(string escena)
    {
        string guardado = PlayerPrefs.GetString(ClaveHistorial(escena), "");
        return guardado.Length > 0 ? JsonUtility.FromJson<HistorialMision>(guardado) : new HistorialMision();
    }

    internal static void ResetearPuntajes()
    {
        foreach (var mision in misiones)
        {
            PlayerPrefs.DeleteKey(ClaveUltimoPuntaje(mision.Escena));
            PlayerPrefs.DeleteKey(ClaveMejorPuntaje(mision.Escena));
            PlayerPrefs.DeleteKey(ClaveDificultad(mision.Escena));
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string ruta = SceneUtility.GetScenePathByBuildIndex(i);
                if (System.IO.Path.GetFileNameWithoutExtension(ruta) == mision.Escena)
                    PlayerPrefs.DeleteKey("MuertesMision:" + ruta);
            }
        }
        IniciarRacha();
        PlayerPrefs.Save();
    }

    private void GuardarIntento(bool derrota)
    {
        HistorialMision historial = LeerHistorial(escenaMision);
        historial.Intentos++;
        historial.Bajas += RobotsEliminados;
        if (derrota) historial.Muertes++;
        historial.Centesimas += (long)(SegundosTranscurridos * 100d);
        PlayerPrefs.SetString(ClaveHistorial(escenaMision), JsonUtility.ToJson(historial));
    }

    internal static (long Bajas, long Muertes, long Centesimas, long SumaRecords) LeerResumenGlobal(
        List<(string Nombre, long Centesimas, int Record)> filas)
    {
        long bajas = 0, muertes = 0, centesimas = 0, sumaRecords = 0;
        foreach (var mision in misiones)
        {
            HistorialMision historial = LeerHistorial(mision.Escena);
            int record = LeerMejorPuntaje(mision.Escena);
            if (historial.Intentos == 0 && record < 0) continue;

            filas.Add((mision.Nombre, historial.Centesimas, record));
            bajas += historial.Bajas;
            muertes += historial.Muertes;
            centesimas += historial.Centesimas;
            sumaRecords += Math.Max(0, record);
        }
        return (bajas, muertes, centesimas, sumaRecords);
    }

    private void OnApplicationQuit() => GuardarAbandono();
    private void OnDestroy() => GuardarAbandono();

    private void GuardarAbandono()
    {
        if (finalizada || (!inicio.HasValue && RobotsEliminados == 0 && DosieresRecogidos == 0)) return;
        fin = Time.timeAsDouble;
        finalizada = true;
        GuardarIntento(derrota: false);
        PlayerPrefs.Save();
    }

    private void Awake()
    {
        if (OpcionesJuego.Demonio) ajustesOpciones.Add(("Modo demonio", AjusteDemonio));
        if (OpcionesJuego.CambioClase) ajustesOpciones.Add(("Cambio de personaje", AjusteCambioClase));
        if (OpcionesJuego.Dios) ajustesOpciones.Add(("Modo dios", AjusteDios));
        if (OpcionesJuego.Activa("Municion")) ajustesOpciones.Add(("Munición infinita", AjusteMunicion));
        if (OpcionesJuego.Regeneracion) ajustesOpciones.Add(("Regeneración de vida", AjusteRegeneracion));
        escenaMision = gameObject.scene.name;
        claveMuertes = "MuertesMision:" + gameObject.scene.path;
        MuertesAcumuladas = Math.Max(0, PlayerPrefs.GetInt(claveMuertes, 0));
        dificultadInicial = Mathf.Clamp(PlayerPrefs.GetFloat(ClaveDificultad(gameObject.scene.name), 0f), -1f, 1f);
    }

    public void GuardarDificultadPara(string escena)
    {
        PlayerPrefs.SetFloat(ClaveDificultad(escena), DificultadAdaptativa);
    }

    public void IniciarCronometro()
    {
        if (!finalizada) inicio ??= Time.timeAsDouble;
    }

    public void EliminarRobot()
    {
        if (finalizada) return;
        RobotsEliminados++;
        Aplicar(PuntosPorRobot);
    }

    public void RecogerDosier()
    {
        if (finalizada) return;
        DosieresRecogidos++;
        Aplicar(PuntosPorDosier);
    }

    public void CompletarMision()
    {
        if (finalizada) return;
        finalizada = true;
        fin = Time.timeAsDouble;
        float limiteRapido = gameObject.scene.name == MenuPrincipal.EscenaDustbowl
            ? LimiteRapidoDustbowlSegundos
            : LimiteRapidoSegundos;
        CompletoDentroDelLimite = inicio.HasValue && SegundosTranscurridos <= limiteRapido;
        Aplicar(PuntosPorMision);
        if (MuertesAcumuladas == 0) Aplicar(BonoSinMorir);
        if (CompletoDentroDelLimite) Aplicar(BonoRapido);
        long ajustesFinales = -(long)MuertesAcumuladas * PenalizacionPorMuerte;
        foreach (var ajuste in ajustesOpciones) ajustesFinales += ajuste.Puntos;
        Aplicar(ajustesFinales);

        string escena = gameObject.scene.name;
        GuardarIntento(derrota: false);
        puntajesRacha.TryGetValue(escena, out int puntajeAnterior);
        TotalRacha += (long)Total - puntajeAnterior;
        puntajesRacha[escena] = Total;
        PlayerPrefs.SetInt(ClaveUltimoPuntaje(escena), Total);
        if (Total > LeerMejorPuntaje(escena))
            PlayerPrefs.SetInt(ClaveMejorPuntaje(escena), Total);

        PlayerPrefs.DeleteKey(claveMuertes);
        PlayerPrefs.DeleteKey(ClaveDificultad(escena));
        PlayerPrefs.Save();
    }

    public void RegistrarDerrota()
    {
        if (finalizada) return;
        finalizada = true;
        fin = Time.timeAsDouble;
        MuertesAcumuladas++;
        GuardarIntento(derrota: true);
        PlayerPrefs.SetInt(claveMuertes, MuertesAcumuladas);
        PlayerPrefs.Save();
    }

    private void Aplicar(long puntos)
    {
        int anterior = Total;
        Total = (int)Math.Max(0L, anterior + puntos);
        if (Total != anterior) Cambiado?.Invoke(Total - anterior);
    }
}
