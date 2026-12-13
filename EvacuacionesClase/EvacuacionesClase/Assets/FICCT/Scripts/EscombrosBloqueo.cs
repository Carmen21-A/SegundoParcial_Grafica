using UnityEngine;

public class EscombrosBloqueo : MonoBehaviour
{
    public int golpesNecesarios = 4;
    public RutaBloqueada ruta;
    int golpes;
    float ultimoGolpe;

    public void Golpe(float fuerza)
    {
        if (ruta == null || !ruta.Activa || Time.time - ultimoGolpe < 0.3f) return;
        ultimoGolpe = Time.time;
        golpes++;
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (golpes < golpesNecesarios)
        {
            if (s != null) s.Aviso("Los escombros se mueven... (" + golpes + "/" + golpesNecesarios + ")", 2f);
            return;
        }
        ruta.Desbloquear();
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            Rigidbody rb = c.attachedRigidbody != null ? c.attachedRigidbody : c.gameObject.AddComponent<Rigidbody>();
            rb.mass = 15f;
            rb.AddExplosionForce(400f, transform.position + Vector3.down * 0.5f, 4f, 0.5f);
        }
        if (s != null) { s.Aviso("¡Despejaste los escombros! La salida de emergencia está libre otra vez.", 5f); s.RecalcularTodos(); }
    }
}
