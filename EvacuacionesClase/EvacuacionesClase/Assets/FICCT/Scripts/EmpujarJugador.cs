using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

public class EmpujarJugador : MonoBehaviour
{
    public float fuerza = 0.12f;
    public float segundosTrabado = 2.0f;
    float siguiente, quietoDesde;
    Vector3 ultimaPos;
    ControladorPrimeraPersona controlador;

    void Start()
    {
        controlador = GetComponent<ControladorPrimeraPersona>();
        ultimaPos = transform.position;
        quietoDesde = Time.time;
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Time.time < siguiente) return;
        PersonaFICCT p = hit.collider.GetComponentInParent<PersonaFICCT>();
        if (p == null) return;
        Vector3 d = hit.moveDirection; d.y = 0;
        if (d.sqrMagnitude < 0.01f) return;
        p.Empujar(d.normalized * fuerza * 3f);
        siguiente = Time.time + 0.15f;
    }

    void Update()
    {
        if (Time.timeScale == 0f || Keyboard.current == null) return;
        Keyboard k = Keyboard.current;
        if (k.tKey.wasPressedThisFrame) { Desatascar(true); return; }

        bool quiereMoverse = k.wKey.isPressed || k.aKey.isPressed || k.sKey.isPressed || k.dKey.isPressed ||
                             k.upArrowKey.isPressed || k.downArrowKey.isPressed || k.leftArrowKey.isPressed || k.rightArrowKey.isPressed;
        Vector3 delta = transform.position - ultimaPos; delta.y = 0;
        if (!quiereMoverse || delta.magnitude > 0.15f)
        {
            ultimaPos = transform.position;
            quietoDesde = Time.time;
            return;
        }
        if (Time.time - quietoDesde > segundosTrabado)
        {
            Desatascar(false);
            ultimaPos = transform.position;
            quietoDesde = Time.time;
        }
    }

    void Desatascar(bool aMano)
    {
        Vector3 p = transform.position;
        Vector3 mejor = Vector3.zero;
        float mejorD = float.MaxValue;
        NavMeshHit h;
        if (NavMesh.SamplePosition(p, out h, 0.35f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - p.y) < 0.4f)
        {
            if (!aMano) return;
        }
        for (float r = 0.5f; r <= 4f && mejorD == float.MaxValue; r += 0.5f)
            for (int a = 0; a < 16; a++)
            {
                float ang = a * Mathf.PI / 8f;
                Vector3 c = p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                if (!NavMesh.SamplePosition(c, out h, 0.4f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(h.position.y - p.y) > 0.5f) continue;
                if (Physics.Linecast(p + Vector3.up * 1.2f, h.position + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                float d = (h.position - p).sqrMagnitude;
                if (d < mejorD) { mejorD = d; mejor = h.position; }
            }
        if (mejorD == float.MaxValue) return;
        Vector3 destino = mejor + Vector3.up * 0.08f;
        if (controlador != null) controlador.Teletransportar(destino);
        else transform.position = destino;
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.Aviso("Estabas trabado entre los muebles: te moví al pasillo.", 2.5f);
    }
}
