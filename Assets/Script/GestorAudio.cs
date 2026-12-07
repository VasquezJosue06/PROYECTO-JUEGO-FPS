using UnityEngine;

public class GestorAudio : MonoBehaviour
{
    public static GestorAudio Instancia;
    private AudioSource fuenteEfectos;

    void Awake()
    {
        Instancia = this;
    }

    public void ReproducirEfectoSonoro(AudioClip clipAudio, float volumen = 1f)
    {
        if (clipAudio == null) return;
        if (fuenteEfectos == null)
        {
            fuenteEfectos = gameObject.AddComponent<AudioSource>();
            fuenteEfectos.playOnAwake = false;
        }
        fuenteEfectos.PlayOneShot(clipAudio, Mathf.Clamp01(volumen));
    }
}
