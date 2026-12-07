using UnityEngine;

[CreateAssetMenu(fileName = "NewEnemyClass", menuName = "FPS/Enemy Class")]
public class ClasesEnemigo : ScriptableObject
{
    internal const int DanioMinimo = 4;
    internal const int DanioEstandar = 7;
    internal const int DanioMaximo = 12;

    public string nombreVisible = "Robot";
    [Header("Estadisticas")]
    [Min(1)] public int vidaMaxima = 100;
    [Min(0)] public float velocidadMovimiento = 2.5f;
    [Range(DanioMinimo, DanioMaximo)] public float danioPorDisparo = DanioEstandar;
    [Min(0.01f)] public float frecuenciaDisparo = 0.5f;
    [Min(0)] public float dispersion = 0.75f;
    [Min(0.1f)] public float distanciaAtaque = 11f;
    [Min(0.1f)] public float distanciaMaximaVision = 23f;
    [Min(0)] public float vidaMinimaPersecucion = 30f;
    [Header("Modelo y materiales RED")]
    public GameObject modelo;
    public Avatar avatar;
    public RuntimeAnimatorController controladorAnimacion;
    public Material[] materiales = new Material[0];
    public Vector3 escalaModelo = Vector3.one;
    public Vector3 rotacionModelo = Vector3.zero;
}
