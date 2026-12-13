using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum EstadoSimulacro { Normal, Incendio, Alarma, Terminado }

public class SimulacroFICCT : MonoBehaviour
{
    public static SimulacroFICCT Instancia { get; private set; }

    [Header("Tiempos (segundos)")]
    public float segundosHastaIncendio = 30f;
    public float segundosHastaAlarmaAutomatica = 70f;
    public float segundosHastaDerrumbe = 45f;
    public float intervaloPropagacion = 11f;
    public float tiempoLimite = 1200f;
    [Header("Misiones (cuántos hay que lograr)")]
    public int misionPersonas = 3;
    public int misionFuegos = 3;
    [Header("Velocidad del fuego")]
    public float minutosPorPiso = 4f;

    [Header("Jugador")]
    public Transform jugador;
    public SaludJugador salud;
    public ControladorPrimeraPersona controlador;

    [Header("Lugares")]
    public Transform puntoEncuentro;
    public float radioEncuentro = 7f;
    public Transform[] salidas;

    [Header("Fuego")]
    public FuegoFICCT fuegoOrigen;
    public FuegoFICCT[] fuegosQueAparecenConElIncendio;
    public FuegoFICCT[] propagacion;
    public RutaBloqueada derrumbe;
    public HumoAmbiente humoAmbiente;
    [Header("Sonidos del ingeniero (Assets/Audio)")]
    public AudioClip sonidoAlarma;
    public AudioClip sonidoFuego;

    public static AudioClip BuscarClip(string nombre)
    {
        foreach (AudioClip c in Resources.FindObjectsOfTypeAll<AudioClip>())
            if (c != null && c.name == nombre) return c;
        return null;
    }

    [Header("Escalera (para las caídas en las gradas)")]
    public float escaleraX0 = 16.37f, escaleraX1 = 25f, escaleraZ0 = 14.65f, descansoZ0 = 17.15f, altoPiso = 3.6f;
    public int caidasMaximas = 2;
    int caidas;

    [Header("Iluminación")]
    public Light sol;
    public GameObject lucesEmergencia;

    public EstadoSimulacro Estado { get; private set; } = EstadoSimulacro.Normal;
    public bool PulsadorActivado { get; private set; }
    public int PersonasPorSalvar { get; private set; }
    public int PersonasSalvadas { get; private set; }
    public int PersonasGuiadas { get; private set; }
    public int FuegosApagados { get; private set; }
    public int FuegosPequenos { get; private set; }
    public int Puntos { get; private set; }
    public bool CaraMojada => Time.time < caraMojadaHasta;
    public bool HumoDenso => tIncendio > 0 && Time.time - tIncendio > 240f;
    float tIncendio;
    readonly List<string> fallecidos = new List<string>();
    readonly List<string> salvadosConPuntos = new List<string>();
    float caraMojadaHasta;

    readonly List<PersonaFICCT> personas = new List<PersonaFICCT>();
    readonly List<SenalSalida> senales = new List<SenalSalida>();
    float tInicio, tAlarma = -1f, tFin;
    AudioSource sirena;
    TextMeshProUGUI txtHud, txtAviso, txtPrompt, txtResultado;
    GameObject panelResultado;
    float avisoHasta, promptHasta;
    bool exito;

    void Awake()
    {
        Instancia = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        tInicio = Time.time;
        personas.AddRange(FindObjectsByType<PersonaFICCT>(FindObjectsSortMode.None));
        senales.AddRange(FindObjectsByType<SenalSalida>(FindObjectsSortMode.None));
        foreach (PersonaFICCT p in personas) if (p.necesitaRescate) PersonasPorSalvar++;
        foreach (FuegoFICCT f in FindObjectsByType<FuegoFICCT>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (f.pequeno) FuegosPequenos++;
        if (lucesEmergencia != null) lucesEmergencia.SetActive(false);
        CrearSirena();
        CrearInterfaz();
        Aviso("Simulacro FICCT: tienes unos segundos para recorrer. Hay extintores junto a la escalera de cada piso (E para agarrar).", 8f);
        StartCoroutine(Secuencia());
    }

    IEnumerator Secuencia()
    {
        yield return new WaitForSeconds(segundosHastaIncendio);
        IniciarIncendio();
        float t = 0f;
        while (Estado == EstadoSimulacro.Incendio && t < segundosHastaAlarmaAutomatica)
        {
            t += Time.deltaTime;
            yield return null;
        }
        if (Estado == EstadoSimulacro.Incendio) ActivarAlarma(false);
    }

    void IniciarIncendio()
    {
        Estado = EstadoSimulacro.Incendio;
        if (fuegoOrigen != null) fuegoOrigen.Encender();
        foreach (FuegoFICCT f in fuegosQueAparecenConElIncendio) if (f != null) f.Encender();
        if (humoAmbiente != null) humoAmbiente.Activar();
        Aviso("¡Se incendió una computadora en el LAB 45 (piso 4)! Un estudiante corre al pulsador... ¡o actívalo tú (E en la cajita roja)!", 9f);
        if (fuegoOrigen != null) AlguienVeElFuego(fuegoOrigen.transform.position, true);
        StartCoroutine(Propagar());
        tIncendio = Time.time;
        StartCoroutine(HumoPersonas());
        StartCoroutine(HumoMasDenso());
    }

    IEnumerator Propagar()
    {
        int k = 0;
        for (int i = 0; i < propagacion.Length; i++)
        {
            if (propagacion[i] == null) continue;
            float espera = propagacion[i].pequeno ? 15f + 10f * k++ : (i + 1) * intervaloPropagacion;
            StartCoroutine(EncenderLuego(propagacion[i], espera, propagacion[i].pequeno));
        }
        yield break;
    }

    IEnumerator EncenderLuego(FuegoFICCT f, float espera, bool pequenoTemprano)
    {
        yield return new WaitForSeconds(espera);
        int piso = FuegoFICCT.Piso(f.transform.position.y);
        if (piso < 4 && !pequenoTemprano)
        {
            while (Time.time < FuegoFICCT.LlegaAlPiso(piso)) yield return new WaitForSeconds(1f);
            yield return new WaitForSeconds(Random.Range(0f, 40f));
        }
        if (Estado == EstadoSimulacro.Terminado || f == null) yield break;
        f.Encender();
        AlguienVeElFuego(f.transform.position, false);
        if (piso < 4 && !pequenoTemprano) Aviso("¡El fuego llegó al " + (piso == 0 ? "PLANTA BAJA" : "PISO " + piso) + "!", 4f);
    }

    void AlguienVeElFuego(Vector3 pos, bool buscarQuienActiveLaAlarma)
    {
        PersonaFICCT corredor = null;
        float mejor = float.MaxValue;
        foreach (PersonaFICCT p in personas)
        {
            Vector3 d = p.transform.position - pos;
            if (Mathf.Abs(d.y) > 2f) continue;
            d.y = 0;
            if (d.magnitude > 13f) continue;
            p.VerFuego();
            if (buscarQuienActiveLaAlarma && p.tipo == TipoPersona.Estudiante && !p.necesitaRescate && !p.desorientada && d.magnitude < mejor)
            {
                mejor = d.magnitude;
                corredor = p;
            }
        }
        if (corredor != null && Estado == EstadoSimulacro.Incendio)
        {
            PulsadorAlarma cerca = null;
            float dm = float.MaxValue;
            foreach (PulsadorAlarma pa in FindObjectsByType<PulsadorAlarma>(FindObjectsSortMode.None))
            {
                Vector3 d = pa.transform.position - corredor.transform.position;
                if (Mathf.Abs(d.y - 1.4f) > 2f) continue;
                if (d.magnitude < dm) { dm = d.magnitude; cerca = pa; }
            }
            if (cerca != null) corredor.IrAlPulsador(cerca);
        }
    }

    public void ActivarAlarmaPorEstudiante(PersonaFICCT quien)
    {
        if (Estado != EstadoSimulacro.Incendio || quien == null || quien.tipo != TipoPersona.Estudiante) return;
        ActivarAlarma(false);
        Aviso("¡Un estudiante activó la alarma de incendio! Suena en los 4 pisos. Evacúa y ayuda a los que piden auxilio (E).", 8f);
    }

    public void ActivarAlarma(bool porElJugador)
    {
        if (Estado == EstadoSimulacro.Alarma || Estado == EstadoSimulacro.Terminado) return;
        if (Estado == EstadoSimulacro.Normal)
        {
            Aviso("No hay ninguna emergencia todavía: no actives la alarma sin motivo.", 4f);
            return;
        }
        PulsadorActivado = porElJugador;
        Estado = EstadoSimulacro.Alarma;
        tAlarma = Time.time;
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.name == "Luz_Normal") l.enabled = false;
        if (sol != null) sol.intensity = 0.3f;
        RenderSettings.ambientIntensity = 0.35f;
        if (lucesEmergencia != null) lucesEmergencia.SetActive(true);
        AudioClip clipAlarma = sonidoAlarma != null ? sonidoAlarma : BuscarClip("Alarma");
        if (clipAlarma == null && sirena != null) clipAlarma = sirena.clip;
        foreach (Bocina b in FindObjectsByType<Bocina>(FindObjectsSortMode.None)) b.Sonar(clipAlarma);
        foreach (SenalSalida s in senales) s.Estado = EstadoSenal.Emergencia;
        foreach (PersonaFICCT p in personas) p.Alarma();
        StartCoroutine(VigilarGradas());
        string lista = "";
        foreach (PersonaFICCT p in personas)
        {
            if (!p.necesitaRescate && !p.desorientada) continue;
            int piso = Mathf.Clamp(Mathf.RoundToInt(p.transform.position.y / altoPiso), 0, 4);
            lista += "\n• " + (piso == 0 ? "Planta baja" : "Piso " + piso) + ": " + p.name.Replace("_", " ");
        }
        if (lista != "") StartCoroutine(AvisoLuego("PERSONAS QUE NECESITAN AYUDA:" + lista, 6f, 12f));
        Aviso(porElJugador ? "¡Activaste la alarma! Todos evacúan. Ayuda a los atrapados (E) y ve al PUNTO DE ENCUENTRO del patio."
                           : "¡ALARMA! Evacúa hacia el PUNTO DE ENCUENTRO del patio. Ayuda a los que piden auxilio (E).", 9f);
        StartCoroutine(DerrumbeLuego());
    }

    IEnumerator DerrumbeLuego()
    {
        yield return new WaitForSeconds(segundosHastaDerrumbe);
        if (Estado != EstadoSimulacro.Alarma || derrumbe == null) yield break;
        derrumbe.Activar();
        Aviso("¡Derrumbe! El pasillo de la SALIDA DE EMERGENCIA al patio quedó bloqueado. Usa otra salida.", 8f);
        yield return new WaitForSeconds(0.6f);
        foreach (PersonaFICCT p in personas) p.Recalcular();
    }

    IEnumerator VigilarGradas()
    {
        yield return new WaitForSeconds(6f);
        while (Estado == EstadoSimulacro.Alarma && caidas < caidasMaximas)
        {
            foreach (PersonaFICCT p in personas)
            {
                if (!p.PuedeCaerse || !EnGradas(p.transform.position)) continue;
                if (Random.value > 0.04f) continue;
                PersonaFICCT alLado = null;
                int cerca = 0;
                foreach (PersonaFICCT q in personas)
                {
                    if (q == p || !q.PuedeCaerse) continue;
                    float d = Vector3.Distance(q.transform.position, p.transform.position);
                    if (d < 2.5f) cerca++;
                    if (d < 1.2f && alLado == null) alLado = q;
                }
                p.Caer(cerca >= 2 ? alLado : null);
                caidas++;
                break;
            }
            yield return new WaitForSeconds(0.5f);
        }
    }

    bool EnGradas(Vector3 p)
    {
        float xm = (escaleraX0 + escaleraX1) / 2f;
        if (p.x < xm + 0.3f || p.x > escaleraX1 || p.z < escaleraZ0 + 0.3f || p.z > descansoZ0 - 0.2f) return false;
        float resto = Mathf.Repeat(p.y, altoPiso);
        return resto > altoPiso / 2f + 0.5f && resto < altoPiso - 0.3f;
    }

    public Vector3 PuntoDescanso(Vector3 p, float desplazamientoX)
    {
        float xm = (escaleraX0 + escaleraX1) / 2f;
        float y = Mathf.Floor(p.y / altoPiso) * altoPiso + altoPiso / 2f;
        Vector3 c = new Vector3(Mathf.Clamp(xm + 1.6f + desplazamientoX, escaleraX0 + 0.6f, escaleraX1 - 0.6f), y, descansoZ0 + 0.9f);
        NavMeshHit h;
        if (NavMesh.SamplePosition(c, out h, 1.0f, NavMesh.AllAreas) && Mathf.Abs(h.position.y - y) < 0.2f) return h.position;
        return c;
    }

    IEnumerator AvisoLuego(string texto, float espera, float segundos)
    {
        yield return new WaitForSeconds(espera);
        Aviso(texto, segundos);
    }

    IEnumerator HumoMasDenso()
    {
        yield return new WaitForSeconds(240f);
        if (Estado == EstadoSimulacro.Terminado) yield break;
        if (humoAmbiente != null) humoAmbiente.enabled = false;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        Aviso("El humo se volvió MÁS DENSO. ¡Agáchate (C) y sal rápido!", 5f);
        Color inicio = RenderSettings.fogColor, oscuro = new Color(0.16f, 0.15f, 0.14f);
        float d0 = RenderSettings.fogDensity, t = 0f;
        while (t < 90f && Estado != EstadoSimulacro.Terminado)
        {
            t += Time.deltaTime;
            RenderSettings.fogDensity = Mathf.Lerp(d0, 0.045f, t / 90f);
            RenderSettings.fogColor = Color.Lerp(inicio, oscuro, t / 90f);
            yield return null;
        }
    }

    IEnumerator HumoPersonas()
    {
        var espera = new WaitForSeconds(0.5f);
        while (Estado != EstadoSimulacro.Terminado)
        {
            yield return espera;
            foreach (PersonaFICCT p in personas)
            {
                if (p == null || !p.Viva || p.EstaASalvo) continue;
                float dano = DanoHumoEn(p.transform.position, p.CercaDelSuelo);
                if (dano > 0f) p.RecibirHumo(dano * 0.5f);
            }
        }
    }

    float DanoHumoEn(Vector3 pos, bool cercaDelSuelo)
    {
        float dano = 0f;
        foreach (FuegoFICCT f in FuegoFICCT.Activos)
        {
            if (f == null) continue;
            Vector3 d = pos - f.transform.position;
            if (d.y < -0.5f || d.y > 3.2f) continue;
            d.y = 0;
            float m = d.magnitude;
            if (m < 1.0f) dano += f.pequeno ? 2.5f : 6f;
            else if (m < f.RadioActual) dano += 1.5f * f.FactorHumo;
        }
        if (HumoDenso && PisoConFuego(pos)) dano += 0.45f;
        return dano * (cercaDelSuelo ? 0.6f : 1f);
    }

    bool PisoConFuego(Vector3 pos)
    {
        foreach (FuegoFICCT f in FuegoFICCT.Activos)
            if (f != null && !f.pequeno && Mathf.Abs(f.transform.position.y - pos.y) < 1.8f) return true;
        return false;
    }

    public void PersonaMurio(PersonaFICCT p, string causa)
    {
        string nombre = p.name.Replace("_", " ");
        fallecidos.Add(nombre + " — murió por " + causa);
        Debug.Log("[Simulacro] FALLECIÓ " + p.name + " en " + p.transform.position.ToString("F1") + " (" + causa + ") a los " + Mathf.RoundToInt(Time.time - tInicio) + " s");
        Aviso(nombre + " murió por " + causa + ".", 6f);
    }

    public void NuevaPersonaPorSalvar(string aviso)
    {
        PersonasPorSalvar++;
        if (!string.IsNullOrEmpty(aviso)) Aviso(aviso, 6f);
    }

    public void AvisarCentroInterno(int id)
    {
        foreach (PersonaFICCT p in personas)
        {
            if (p.centroInterno != id) continue;
            if (p.esEncargadoCI) p.GritarEvacuacion(); else p.Avisar();
        }
    }

    public void RecalcularTodos() { foreach (PersonaFICCT p in personas) p.Recalcular(); }

    public void MojarCara()
    {
        caraMojadaHasta = Time.time + 40f;
        if (salud != null) salud.LimpiarVistaDelHumo();
        Aviso("Te mojaste la cara: ves mejor y durante 40 s el humo te hace menos daño.", 4f);
    }

    void Update()
    {
        if (Estado == EstadoSimulacro.Terminado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) Reiniciar();
            return;
        }
        if (jugador != null && Estado == EstadoSimulacro.Alarma && EnPuntoEncuentro(jugador.position)) Terminar(true);
        else if (salud != null && salud.Derrotado) Terminar(false);
        else if (tAlarma > 0 && Time.time - tAlarma > tiempoLimite) Terminar(false);
        ActualizarHud();
    }

    public bool EnPuntoEncuentro(Vector3 p)
    {
        if (puntoEncuentro == null) return false;
        Vector3 d = p - puntoEncuentro.position; d.y = 0;
        return d.magnitude < radioEncuentro && Mathf.Abs(p.y - puntoEncuentro.position.y) < 2f;
    }

    public Vector3 LugarEnEncuentro()
    {
        Vector2 r = Random.insideUnitCircle * (radioEncuentro * 0.6f);
        return puntoEncuentro.position + new Vector3(r.x, 0, r.y);
    }

    public void PersonaSalvada(PersonaFICCT p)
    {
        PersonasSalvadas++;
        int pts = p != null ? p.puntosRescate : 0;
        if (pts > 0)
        {
            Puntos += pts;
            string nom = p.NombreVisible;
            salvadosConPuntos.Add(nom + " (+" + pts + " pts)");
            Aviso("¡Salvaste a " + nom + "! +" + pts + " puntos (Total: " + Puntos + " pts)", 5f);
        }
        else
        {
            Aviso("¡Pusiste a salvo a una persona! (" + PersonasSalvadas + "/" + PersonasPorSalvar + ")", 4f);
        }
    }

    public void PersonaGuiada(PersonaFICCT p = null)
    {
        PersonasGuiadas++;
        if (p != null && p.puntosRescate > 0)
        {
            Puntos += p.puntosRescate;
            salvadosConPuntos.Add(p.NombreVisible + " (+" + p.puntosRescate + " pts)");
            Aviso("¡Guiaste a " + p.NombreVisible + "! +" + p.puntosRescate + " puntos (Total: " + Puntos + " pts)", 5f);
        }
    }

    public void FuegoApagado()
    {
        FuegosApagados++;
        Aviso("¡Fuego apagado! (" + FuegosApagados + ")", 3f);
    }

    public void Aviso(string texto, float segundos)
    {
        if (txtAviso == null) return;
        txtAviso.text = texto;
        avisoHasta = Time.time + segundos;
    }

    public void Prompt(string texto)
    {
        if (txtPrompt == null) return;
        txtPrompt.text = texto;
        promptHasta = Time.time + 0.15f;
    }

    void Terminar(bool llegoAlPunto)
    {
        if (Estado == EstadoSimulacro.Terminado) return;
        if (jugador != null) foreach (PersonaFICCT p in personas) if (p != null) p.ContarSiVieneConmigo(jugador.position);
        Estado = EstadoSimulacro.Terminado;
        tFin = Time.time;
        exito = llegoAlPunto && (salud == null || !salud.Derrotado);
        if (sirena != null) sirena.Stop();
        foreach (Bocina b in FindObjectsByType<Bocina>(FindObjectsSortMode.None)) b.Callar();
        if (controlador != null) controlador.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        float tiempo = tAlarma > 0 ? tFin - tAlarma : tFin - tInicio;
        string ok = "<color=#4CFF6A>CUMPLIDA</color>", no = "<color=#FF5555>NO CUMPLIDA</color>";
        txtResultado.text =
            "<size=56><b>" + (exito ? "<color=#4CFF6A>SIMULACRO EXITOSO</color>" : "<color=#FF5555>SIMULACRO FALLIDO</color>") + "</b></size>\n\n" +
            "Tiempo de evacuación: <b>" + FormatoTiempo(tiempo) + "</b>\n" +
            "Personas salvadas: <b>" + PersonasSalvadas + " / " + PersonasPorSalvar + "</b>\n" +
            "Personas desorientadas guiadas: <b>" + PersonasGuiadas + "</b>\n" +
            "Puntaje por rescates: <b><color=#FFD54A>" + Puntos + " puntos</color></b>\n" +
            (salvadosConPuntos.Count > 0 ? "<size=22>" + string.Join(" · ", salvadosConPuntos) + "</size>\n" : "") + "\n" +
            "<b>Misiones</b>\n" +
            "• Salvar al menos " + misionPersonas + " personas atrapadas o heridas: " + (PersonasSalvadas >= misionPersonas ? ok : no) + "\n" +
            "• Activar el pulsador de alarma: " + (PulsadorActivado ? ok : no) + "\n" +
            "• Apagar al menos " + misionFuegos + " fuegos pequeños con el extintor: " + (FuegosApagados >= misionFuegos ? ok : no) + "  (<b>" + FuegosApagados + " / " + FuegosPequenos + "</b>)\n" +
            "• Llegar al punto de encuentro: " + (llegoAlPunto ? ok : no) + "\n\n" +
            (salud != null && salud.Derrotado ? "<color=#FF8888>Te venció el fuego o el humo.</color>\n" : "") +
            (fallecidos.Count > 0 ? "<color=#FF8888><b>Fallecidos: " + fallecidos.Count + "</b>\n" + string.Join("\n", fallecidos) + "</color>\n\n" : "") +
            "<size=26>Presiona R o el botón para reiniciar</size>";
        panelResultado.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Reiniciar()
    {
        Time.timeScale = 1f;
        FuegoFICCT.LimpiarAlRecargar();
        PersonaFICCT.Caidos.Clear();
        PersonaFICCT.Todas.Clear();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static string FormatoTiempo(float s)
    {
        int m = Mathf.FloorToInt(s / 60f), ss = Mathf.FloorToInt(s % 60f);
        return m.ToString("00") + ":" + ss.ToString("00");
    }

    float siguienteGuia;
    string textoGuia = "";
    string Guia()
    {
        if (jugador == null || Estado == EstadoSimulacro.Normal) return "";
        if (Time.time < siguienteGuia) return textoGuia;
        siguienteGuia = Time.time + 0.5f;
        Vector3 j = jugador.position;
        PersonaFICCT mejorP = null; float dp = float.MaxValue;
        foreach (PersonaFICCT p in personas)
        {
            if (p == null || !p.PorSalvar) continue;
            float d = DistanciaGuia(j, p.transform.position);
            if (d < dp) { dp = d; mejorP = p; }
        }
        FuegoFICCT mejorF = null; float df = float.MaxValue;
        foreach (FuegoFICCT f in FuegoFICCT.Activos)
        {
            if (f == null || !f.pequeno || f.Apagado) continue;
            float d = DistanciaGuia(j, f.transform.position);
            if (d < df) { df = d; mejorF = f; }
        }
        textoGuia = "";
        if (mejorP != null)
            textoGuia += "<color=#FFD54A>► Por salvar (más cerca): " + mejorP.TipoAyuda + " — " + mejorP.Ubicacion + "  (" + Mathf.RoundToInt(Vector3.Distance(j, mejorP.transform.position)) + " m)</color>\n";
        if (mejorF != null)
            textoGuia += "<color=#FF9A4A>► Fuego pequeño (más cerca): " + FuegoFICCT.Ubicacion(mejorF) + "  (" + Mathf.RoundToInt(Vector3.Distance(j, mejorF.transform.position)) + " m)</color>\n";
        return textoGuia;
    }

    static float DistanciaGuia(Vector3 a, Vector3 b)
    {
        Vector3 d = b - a; float dy = Mathf.Abs(d.y); d.y = 0;
        return d.magnitude + dy * 4f;
    }

    void ActualizarHud()
    {
        string est = Estado == EstadoSimulacro.Normal ? "<color=#9BE89B>Normal</color>"
                   : Estado == EstadoSimulacro.Incendio ? "<color=#FFB347>¡Incendio! Activa la alarma</color>"
                   : "<color=#FF5555>EVACUACIÓN</color>";
        float t = tAlarma > 0 ? Time.time - tAlarma : 0f;
        bool agachado = controlador != null && controlador.Agachado;
        txtHud.text = "<b>SIMULACRO FICCT</b>   Estado: " + est + "\n" +
                      (tAlarma > 0 ? "Tiempo de evacuación: " + FormatoTiempo(t) + " / " + FormatoTiempo(tiempoLimite) + "\n" : "") +
                      "Personas salvadas: " + PersonasSalvadas + "/" + PersonasPorSalvar + "  (misión: " + misionPersonas + ")" + (PersonasSalvadas >= misionPersonas ? " ✔" : "") + "\n" +
                      "Puntaje extra: <color=#FFD54A><b>" + Puntos + " pts</b></color>\n" +
                      "Pulsador de alarma: " + (PulsadorActivado ? "✔" : "—") + "\n" +
                      "Fuegos apagados: " + FuegosApagados + "/" + FuegosPequenos + "  (misión: " + misionFuegos + ")" + (FuegosApagados >= misionFuegos ? " ✔" : "") + "\n" +
                      Guia() +
                      "<size=18>E: ayudar / agarrar / usar · B: ayudar a docente/autoridad · M: de la mano · Clic izq: extintor · Clic der: lanzar · Espacio: saltar · C: agacharse · T: desatascarse" + (agachado ? " (agachado)" : "") + "</size>";
        if (Time.time > avisoHasta) txtAviso.text = "";
        if (Time.time > promptHasta) txtPrompt.text = "";
    }

    void CrearSirena()
    {
        int frec = 44100, muestras = frec * 2;
        AudioClip clip = AudioClip.Create("Sirena", muestras, 1, frec, false);
        float[] datos = new float[muestras];
        float fase = 0f;
        for (int i = 0; i < muestras; i++)
        {
            float t = (float)i / frec;
            float f = 650f + 450f * Mathf.PingPong(t, 1f);
            fase += 2f * Mathf.PI * f / frec;
            datos[i] = Mathf.Sin(fase) * 0.25f;
        }
        clip.SetData(datos, 0);
        sirena = gameObject.AddComponent<AudioSource>();
        sirena.clip = clip;
        sirena.loop = true;
        sirena.spatialBlend = 0f;
        sirena.volume = 0.12f;
    }

    void CrearInterfaz()
    {
        GameObject c = new GameObject("UI_Simulacro", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = c.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler cs = c.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);

        txtHud = Texto(c.transform, "HUD_Misiones", new Vector2(0, 1), new Vector2(30, -60), new Vector2(1100, 320), 24, TextAlignmentOptions.TopLeft);
        txtAviso = Texto(c.transform, "Aviso", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1500, 120), 30, TextAlignmentOptions.Top);
        txtAviso.color = new Color(1f, 0.95f, 0.6f);
        txtPrompt = Texto(c.transform, "Prompt", new Vector2(0.5f, 0.5f), new Vector2(0, -90), new Vector2(900, 60), 30, TextAlignmentOptions.Center);
        Texto(c.transform, "Mira", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40), 30, TextAlignmentOptions.Center).text = "+";

        panelResultado = new GameObject("Panel_Resultados", typeof(Image));
        panelResultado.transform.SetParent(c.transform, false);
        RectTransform rp = panelResultado.GetComponent<RectTransform>();
        rp.anchorMin = Vector2.zero; rp.anchorMax = Vector2.one; rp.offsetMin = Vector2.zero; rp.offsetMax = Vector2.zero;
        panelResultado.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.08f, 0.88f);
        txtResultado = Texto(panelResultado.transform, "Resultados", new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1300, 800), 32, TextAlignmentOptions.Center);

        GameObject b = new GameObject("Boton_Reiniciar", typeof(Image), typeof(Button));
        b.transform.SetParent(panelResultado.transform, false);
        RectTransform rb = b.GetComponent<RectTransform>();
        rb.anchorMin = rb.anchorMax = new Vector2(0.5f, 0.5f);
        rb.anchoredPosition = new Vector2(0, -420);
        rb.sizeDelta = new Vector2(360, 80);
        b.GetComponent<Image>().color = new Color(0.85f, 0.2f, 0.15f);
        b.GetComponent<Button>().onClick.AddListener(Reiniciar);
        TextMeshProUGUI tb = Texto(b.transform, "Texto", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 80), 34, TextAlignmentOptions.Center);
        tb.text = "<b>REINICIAR</b>";
        panelResultado.SetActive(false);
    }

    static TextMeshProUGUI Texto(Transform p, string n, Vector2 ancla, Vector2 pos, Vector2 tam, float tamLetra, TextAlignmentOptions al)
    {
        GameObject g = new GameObject(n, typeof(RectTransform));
        g.transform.SetParent(p, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = ancla;
        r.pivot = ancla;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        TextMeshProUGUI t = g.AddComponent<TextMeshProUGUI>();
        t.fontSize = tamLetra;
        t.alignment = al;
        t.color = Color.white;
        t.outlineWidth = 0.2f;
        t.outlineColor = Color.black;
        t.raycastTarget = false;
        return t;
    }
}
