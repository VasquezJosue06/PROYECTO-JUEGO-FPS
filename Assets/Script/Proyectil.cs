using UnityEngine;

public class Proyectil : MonoBehaviour
{
    [SerializeField] private float velocidad = 15f;
    [SerializeField] private float duracion = 4f;
    [SerializeField, Min(0)] private int danio = 10;
    public int Danio => danio;
    public void ConfigurarDanio(float cantidad) => danio = Mathf.Max(0, Mathf.RoundToInt(cantidad));

    private Rigidbody cuerpoRigido;
    void Start()
    {
        cuerpoRigido = GetComponent<Rigidbody>();
        cuerpoRigido.linearVelocity = -transform.right * velocidad;
        Destroy(gameObject, duracion);
    }

    void OnCollisionEnter(Collision collision)
    {
        Destroy(gameObject);
    }
}
