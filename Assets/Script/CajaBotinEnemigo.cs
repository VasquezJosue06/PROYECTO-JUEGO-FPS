using UnityEngine;

public sealed class CajaBotinEnemigo : MonoBehaviour
{
    private bool esSalud;
    private bool recogida;

    public static void Crear(Vector3 posicion)
    {
        GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = "Caja de botin";
        caja.transform.position = posicion;
        caja.transform.localScale = Vector3.one * 0.32f;
        Collider colision = caja.GetComponent<Collider>();
        colision.isTrigger = false;
        Rigidbody cuerpo = caja.AddComponent<Rigidbody>();
        cuerpo.isKinematic = false;
        cuerpo.useGravity = true;
        cuerpo.mass = 0.25f;
        cuerpo.linearDamping = 1f;
        cuerpo.constraints = RigidbodyConstraints.FreezeRotation;
        bool salud = Random.value < 0.5f;
        Renderer render = caja.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader != null)
        {
            Material material = new Material(shader);
            material.color = salud ? new Color(0.9f, 0.12f, 0.12f) : new Color(0.12f, 0.8f, 0.22f);
            render.material = material;
        }
        else render.material.color = salud ? new Color(0.9f, 0.12f, 0.12f) : new Color(0.12f, 0.8f, 0.22f);
        caja.AddComponent<CajaBotinEnemigo>().esSalud = salud;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (recogida) return;
        VidaJugador vida = collision.gameObject.GetComponentInParent<VidaJugador>();
        if (vida == null || !vida.CompareTag("Player") || vida.vida <= 0) return;

        if (esSalud)
        {
            int curacion = Mathf.CeilToInt(vida.VidaMaxima * 0.3f);
            if (vida.vida >= vida.VidaMaxima) return;
            vida.Curar(curacion);
        }
        else
        {
            DisparoJugador disparo = collision.gameObject.GetComponentInParent<DisparoJugador>();
            if (disparo == null) return;
            disparo.AgregarMunicionAmbasArmas(0.35f);
        }

        recogida = true;
        Destroy(gameObject);
    }
}
