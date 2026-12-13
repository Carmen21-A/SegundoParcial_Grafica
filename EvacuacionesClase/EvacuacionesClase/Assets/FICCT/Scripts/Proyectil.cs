using UnityEngine;

public class Proyectil : MonoBehaviour
{
    float hasta;

    public static void Lanzar(GameObject g, Transform camara, float masa, float fuerza)
    {
        Rigidbody rb = g.GetComponent<Rigidbody>();
        if (rb == null) rb = g.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.detectCollisions = true;
        rb.mass = masa;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.linearVelocity = camara.forward * fuerza + Vector3.up * 1.5f;
        rb.angularVelocity = Random.insideUnitSphere * 4f;
        Proyectil p = g.GetComponent<Proyectil>();
        if (p == null) p = g.AddComponent<Proyectil>();
        p.hasta = Time.time + 5f;
    }

    void OnCollisionEnter(Collision c)
    {
        if (Time.time > hasta || c.relativeVelocity.magnitude < 3f) return;
        GameObject otro = c.collider.gameObject;
        if (otro.name.StartsWith("Vidrio"))
        {
            RomperVidrio(otro);
            return;
        }
        EscombrosBloqueo e = otro.GetComponentInParent<EscombrosBloqueo>();
        if (e != null) e.Golpe(c.relativeVelocity.magnitude);
    }

    static void RomperVidrio(GameObject vidrio)
    {
        Renderer r = vidrio.GetComponent<Renderer>();
        Bounds b = r != null ? r.bounds : new Bounds(vidrio.transform.position, Vector3.one);
        Material m = r != null ? r.sharedMaterial : null;
        vidrio.SetActive(false);
        SonidosFICCT.TocarEn(SonidosFICCT.Vidrio(), b.center, 1f);
        for (int i = 0; i < 14; i++)
        {
            GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cube);
            t.name = "Pedazo_Vidrio";
            t.transform.position = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
            t.transform.localScale = new Vector3(Random.Range(0.05f, 0.2f), Random.Range(0.05f, 0.2f), 0.01f);
            t.transform.rotation = Random.rotation;
            if (m != null) t.GetComponent<Renderer>().sharedMaterial = m;
            Rigidbody rb = t.AddComponent<Rigidbody>();
            rb.mass = 0.1f;
            rb.linearVelocity = Random.insideUnitSphere * 2f;
            Destroy(t, 6f);
        }
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.Aviso("¡Rompiste el vidrio!", 2.5f);
    }
}
