using UnityEngine;
using UnityEngine.InputSystem;

public class InteraccionJugador : MonoBehaviour
{
    public Transform camara;
    public float distancia = 2.8f;
    public float fuerzaLanzar = 14f;
    Extintor extintorEnMano;
    Agarrable objetoEnMano;

    void Update()
    {
        if (camara == null || Time.timeScale == 0f) return;
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        bool e = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        bool b = Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
        bool lanzar = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;

        if (lanzar)
        {
            if (objetoEnMano != null) { objetoEnMano.Lanzar(camara, fuerzaLanzar); objetoEnMano = null; return; }
            if (extintorEnMano != null) { extintorEnMano.Lanzar(fuerzaLanzar * 0.8f); extintorEnMano = null; return; }
        }

        RaycastHit[] golpes = Physics.RaycastAll(camara.position, camara.forward, distancia, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(golpes, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in golpes)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            PersonaFICCT p = h.collider.GetComponentInParent<PersonaFICCT>();
            if (p != null)
            {
                bool m = Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
                string mano = p.DeLaMano ? "M: soltar la mano" : "M: agarrar de la mano";
                if (p.PuedeInteractuar)
                {
                    if (s != null) s.Prompt(p.TextoInteraccion + "   ·   " + mano);
                    if (p.requiereTeclaB) { if (b) p.Interactuar(); }
                    else if (e) p.Interactuar();
                }
                else if (p.PuedeTomarDeLaMano && s != null) s.Prompt(mano);
                if (m && p.PuedeTomarDeLaMano) p.TomarDeLaMano();
                return;
            }
            Extintor x = h.collider.GetComponentInParent<Extintor>();
            if (x != null && !x.EnMano)
            {
                if (s != null) s.Prompt(x.TextoInteraccion);
                if (e) { SoltarTodo(); x.Recoger(camara); extintorEnMano = x; }
                return;
            }
            PulsadorAlarma pa = h.collider.GetComponentInParent<PulsadorAlarma>();
            if (pa != null)
            {
                if (s != null) s.Prompt("Presiona E para activar la ALARMA DE INCENDIO");
                if (e) pa.Activar();
                return;
            }
            Lavamanos lv = h.collider.GetComponentInParent<Lavamanos>();
            if (lv != null)
            {
                if (s != null) s.Prompt("Presiona E para abrir el agua y mojarte la cara");
                if (e) lv.Usar();
                return;
            }
            Agarrable ag = h.collider.GetComponentInParent<Agarrable>();
            if (ag != null && !ag.EnMano)
            {
                if (s != null) s.Prompt(ag.TextoInteraccion + "  (clic derecho para lanzar)");
                if (e) { SoltarTodo(); ag.Recoger(camara); objetoEnMano = ag; }
                return;
            }
            if (!h.collider.isTrigger) return;
        }
    }

    void SoltarTodo()
    {
        if (objetoEnMano != null) { objetoEnMano.Lanzar(camara, 1f); objetoEnMano = null; }
        if (extintorEnMano != null) { extintorEnMano.Lanzar(1f); extintorEnMano = null; }
    }
}
