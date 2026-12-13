using UnityEngine;

public class Agarrable : MonoBehaviour
{
    public string nombre = "objeto";
    public float masa = 3f;
    public bool EnMano { get; private set; }
    Collider[] colisiones;

    public string TextoInteraccion => "Presiona E para agarrar " + nombre;

    public void Recoger(Transform camara)
    {
        EnMano = true;
        colisiones = GetComponentsInChildren<Collider>();
        foreach (Collider c in colisiones) c.enabled = false;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.detectCollisions = false; }
        transform.SetParent(camara, true);
        transform.localPosition = new Vector3(0.25f, -0.35f, 0.9f);
        transform.localRotation = Quaternion.Euler(0, 20, 0);
    }

    public void Lanzar(Transform camara, float fuerza)
    {
        EnMano = false;
        transform.SetParent(null, true);
        foreach (Collider c in colisiones) if (c != null) c.enabled = true;
        Proyectil.Lanzar(gameObject, camara, masa, fuerza);
    }
}

