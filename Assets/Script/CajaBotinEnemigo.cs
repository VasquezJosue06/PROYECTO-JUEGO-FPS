using UnityEngine;

public sealed class CajaBotinEnemigo : MonoBehaviour
{
    private static Material materialSalud;
    private static Material materialMunicion;

    internal struct AyudaCondicional
    {
        private bool activa;
        private int cajasRecogidas;

        public float Evaluar(bool necesitaAyuda)
        {
            activa = necesitaAyuda;
            if (!activa) cajasRecogidas = 0;
            return activa ? Mathf.Max(0.25f, 0.6f - cajasRecogidas * 0.15f) : 0f;
        }

        public void RegistrarCaja()
        {
            if (activa && cajasRecogidas < 3) cajasRecogidas++;
        }
    }

    private bool esSalud;
    private bool recogida;

    public static void Crear(Vector3 posicion, bool salud)
    {
        GameObject caja = GameObject.CreatePrimitive(PrimitiveType.Cube);
        caja.name = "Caja de botin";
        caja.transform.position = posicion;
        caja.transform.localScale = Vector3.one * 0.48f;
        BoxCollider recogida = caja.AddComponent<BoxCollider>();
        recogida.size = Vector3.one * 2f;
        recogida.isTrigger = true;
        Rigidbody cuerpo = caja.AddComponent<Rigidbody>();
        cuerpo.isKinematic = false;
        cuerpo.useGravity = true;
        cuerpo.mass = 0.25f;
        cuerpo.linearDamping = 1f;
        cuerpo.constraints = RigidbodyConstraints.FreezeRotation;
        Renderer render = caja.GetComponent<Renderer>();
        render.sharedMaterial = ObtenerMaterial(salud, render.sharedMaterial);
        caja.AddComponent<CajaBotinEnemigo>().esSalud = salud;
    }

    private static Material ObtenerMaterial(bool salud, Material materialBase)
    {
        Material existente = salud ? materialSalud : materialMunicion;
        if (existente != null) return existente;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null && materialBase == null) return null;

        Material material = shader != null ? new Material(shader) : new Material(materialBase);
        material.color = salud ? new Color(0.9f, 0.12f, 0.12f) : new Color(0.12f, 0.8f, 0.22f);
        if (salud) materialSalud = material;
        else materialMunicion = material;
        return material;
    }

    private void OnTriggerStay(Collider otro)
    {
        if (recogida) return;
        VidaJugador vida = otro.GetComponentInParent<VidaJugador>();
        if (vida == null || !vida.CompareTag("Player") || vida.vida <= 0) return;

        if (esSalud)
        {
            int curacion = (int)System.Math.Ceiling(vida.VidaMaxima * 35d / 100d);
            if (vida.vida >= vida.VidaMaxima) return;
            vida.RegistrarCajaSalud();
            vida.Curar(curacion);
        }
        else
        {
            DisparoJugador disparo = otro.GetComponentInParent<DisparoJugador>();
            if (disparo == null) return;
            disparo.RegistrarCajaMunicion();
            disparo.ReabastecerAmbasArmas(40);
        }

        recogida = true;
        Destroy(gameObject);
    }
}
