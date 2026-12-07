using System;
using System.Collections.Generic;
using UnityEngine;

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

    private static readonly Dictionary<string, int> PuntajesRacha = new Dictionary<string, int>();
    public static long TotalRacha { get; private set; }

    private double? inicio;
    private double? fin;
    private bool finalizada;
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
        PuntajesRacha.Clear();
        TotalRacha = 0;
    }

    private static string ClaveUltimoPuntaje(string escena) => "UltimoPuntajeMision:" + escena;
    private static string ClaveMejorPuntaje(string escena) => "MejorPuntajeMision:" + escena;
    private static string ClaveDificultad(string escena) => "DificultadInicialMision:" + escena;

    private void Awake()
    {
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
        Aplicar(-(long)MuertesAcumuladas * PenalizacionPorMuerte);

        string escena = gameObject.scene.name;
        PuntajesRacha.TryGetValue(escena, out int puntajeAnterior);
        TotalRacha += (long)Total - puntajeAnterior;
        PuntajesRacha[escena] = Total;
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
