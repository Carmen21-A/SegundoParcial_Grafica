using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public enum TipoPersona { Estudiante, Docente, Personal }
public enum Actividad { Parado, Sentado, Caminar, Acostado, Ensenando, Exponiendo, TomandoCafe, SentadoEnPiso, Comprando, Ventana, Arrastrandose, Desmayado }

[RequireComponent(typeof(NavMeshAgent))]
public class PersonaFICCT : MonoBehaviour
{
    [Header("Quién es y qué hace")]
    public TipoPersona tipo = TipoPersona.Estudiante;
    public Actividad actividad = Actividad.Parado;
    public Transform[] rutaRutina;
    public float velocidad = 1.6f;
    public bool conCelular;

    [Header("Comportamiento en la emergencia")]
    public bool desorientada;
    public bool necesitaRescate;
    public bool conAudifonos;
    public int centroInterno;
    public bool esEncargadoCI;
    public bool esGuardia;
    public Transform[] rutaGuardia;
    public float segundosShock;
    public bool bloqueaPuerta;
    public bool vuelveMochila;
    public bool pideAyudaEnVentana;
    public Agarrable mochila;
    public Transform salidaPreferida;
    public GameObject globoAyuda;

    [Header("Puntos y etiqueta de rescate")]
    public int puntosRescate;
    public string rolEtiqueta = "";
    public bool estaHerido;
    public bool globoBillboard;
    public bool requiereTeclaB;

    public string NombreVisible => !string.IsNullOrEmpty(rolEtiqueta) ? rolEtiqueta : name.Replace("_", " ");

    public static readonly List<PersonaFICCT> Caidos = new List<PersonaFICCT>();
    public static readonly List<PersonaFICCT> Todas = new List<PersonaFICCT>();

    bool Ocupado(Vector3 punto, float radio = 0.65f)
    {
        foreach (PersonaFICCT o in Todas)
        {
            if (o == null || o == this || !o.isActiveAndEnabled) continue;
            Vector3 d = (o.saltando ? o.destinoSalto : o.transform.position) - punto;
            if (Mathf.Abs(d.y) > 1f) continue;
            d.y = 0;
            if (d.sqrMagnitude < radio * radio) return true;
        }
        return false;
    }

    enum Estado { Rutina, EsperandoAlarma, Evacuando, EsperandoAyuda, Siguiendo, ASalvo, CorriendoAlPulsador, EnShock, Arrastrandose, AvisandoCI, VolviendoMochila }
    Estado estado = Estado.Rutina;

    NavMeshAgent agente;
    NavMeshObstacle obstaculoPuerta;
    CapsuleCollider capsula;
    Transform cuerpo, caderaI, caderaD, rodillaI, rodillaD, hombroI, hombroD, cabeza;
    int indiceRuta, indiceGuardia, golpesShock, fasesMochila;
    float pausaHasta, siguienteRepath, quietoDesde, retrasoAlarma, shockHasta, empujandoHasta, gritoHasta, faseHasta;
    bool pasoPorSalida, fueGuiada, alarmaSonando, avisado;
    Vector3 destinoFinal, posicionInicial, posMochila;
    float vida = 100f, rapidezSuave;
    Vector3 empuje;
    bool muerta;
    PulsadorAlarma pulsadorObjetivo;
    TextMeshPro textoGlobo;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        obstaculoPuerta = GetComponent<NavMeshObstacle>();
        capsula = GetComponent<CapsuleCollider>();
        cuerpo = Buscar("Cuerpo");
        caderaI = Buscar("CaderaI"); caderaD = Buscar("CaderaD");
        rodillaI = Buscar("RodillaI"); rodillaD = Buscar("RodillaD");
        hombroI = Buscar("HombroI"); hombroD = Buscar("HombroD");
        cabeza = Buscar("Cabeza");
        agente.speed = velocidad;
        agente.radius = 0.3f;
        agente.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        agente.angularSpeed = 400f;
        agente.acceleration = 10f;
        agente.stoppingDistance = 0.3f;
        agente.enabled = actividad == Actividad.Caminar;
        if (obstaculoPuerta != null) obstaculoPuerta.enabled = false;
        if (globoAyuda != null) globoAyuda.SetActive(false);
        posicionInicial = transform.position;
        if (mochila != null) posMochila = mochila.transform.position;
    }

    void Start()
    {
        AplicarPose();
        if (actividad == Actividad.Caminar)
        {
            if (!agente.isOnNavMesh) Reubicar();
            SiguientePunto();
        }
    }

    void OnEnable() { if (!Todas.Contains(this)) Todas.Add(this); }
    void OnDisable() { Caidos.Remove(this); Todas.Remove(this); }

    Transform Buscar(string n)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }

    bool AgenteListo => agente.enabled && agente.isOnNavMesh;

    void Update()
    {
        if (muerta || saltando) return;
        Vigilar();
        if (empuje.sqrMagnitude > 0.0001f)
        {
            if (AgenteListo) agente.Move(empuje * Time.deltaTime);
            empuje = Vector3.MoveTowards(empuje, Vector3.zero, 3f * Time.deltaTime);
        }
        float vel = AgenteListo ? agente.velocity.magnitude : 0f;
        rapidezSuave = Mathf.Lerp(rapidezSuave, vel, 1f - Mathf.Exp(-4f * Time.deltaTime));
        if (AgenteListo && agente.hasPath && agente.remainingDistance > 0.6f && rapidezSuave < 0.2f && vel > 0.02f) rapidezSuave = 0.2f;
        float rapidez = rapidezSuave;
        Animar(rapidez);
        if (gritoHasta > 0 && Time.time > gritoHasta) { gritoHasta = 0; MostrarGlobo(false, null); }

        switch (estado)
        {
            case Estado.Rutina:
                if (actividad == Actividad.Caminar && AgenteListo && !agente.pathPending &&
                    agente.remainingDistance < 0.5f && Time.time > pausaHasta)
                {
                    pausaHasta = Time.time + Random.Range(0.5f, 3f);
                    SiguientePunto();
                }
                break;
            case Estado.EsperandoAlarma:
                if (Time.time > retrasoAlarma) EmpezarEvacuacion();
                break;
            case Estado.Evacuando:
                Evacuar();
                break;
            case Estado.EsperandoAyuda:
                if (desorientada && cabeza != null) cabeza.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.3f) * 70f, 0);
                break;
            case Estado.Siguiendo:
                Seguir();
                break;
            case Estado.CorriendoAlPulsador:
                CorrerAlPulsador();
                break;
            case Estado.EnShock:
                if (cabeza != null) cabeza.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 2f) * 50f, 0);
                if (!bloqueaPuerta && Time.time > shockHasta) Reaccionar();
                break;
            case Estado.Arrastrandose:
                if (AgenteListo && !agente.pathPending && agente.remainingDistance < 0.6f) agente.ResetPath();
                break;
            case Estado.AvisandoCI:
                RondaGuardia();
                break;
            case Estado.VolviendoMochila:
                VolverPorMochila();
                break;
        }
    }

    void SiguientePunto()
    {
        if (rutaRutina == null || rutaRutina.Length == 0) return;
        indiceRuta = (indiceRuta + 1) % rutaRutina.Length;
        agente.SetDestination(rutaRutina[indiceRuta].position);
    }

    public void Alarma()
    {
        alarmaSonando = true;
        if (estado == Estado.ASalvo || estado == Estado.Evacuando || estado == Estado.Siguiendo || estado == Estado.Arrastrandose) return;
        if ((conAudifonos || centroInterno > 0) && !avisado) return;
        if (esGuardia && rutaGuardia != null && rutaGuardia.Length > 0)
        {
            Levantarse();
            estado = Estado.AvisandoCI;
            indiceGuardia = 0;
            agente.speed = 3.0f;
            IrA(rutaGuardia[0].position);
            MostrarGlobo(true, "¡Voy a avisar a los centros internos!");
            gritoHasta = Time.time + 4f;
            return;
        }
        if (segundosShock > 0f || bloqueaPuerta)
        {
            estado = Estado.EnShock;
            shockHasta = Time.time + segundosShock;
            MostrarGlobo(true, bloqueaPuerta ? "..." : "¿Qué hago?");
            if (bloqueaPuerta && obstaculoPuerta != null)
            {
                if (agente.enabled) agente.enabled = false;
                obstaculoPuerta.enabled = true;
            }
            return;
        }
        if (necesitaRescate || desorientada)
        {
            estado = Estado.EsperandoAyuda;
            if (pideAyudaEnVentana) actividad = Actividad.Ventana;
            if (AgenteListo) agente.ResetPath();
            if (globoAyuda != null) globoAyuda.SetActive(true);
            return;
        }
        estado = Estado.EsperandoAlarma;
        retrasoAlarma = Time.time + Random.Range(0.2f, 3.5f);
    }

    public void Avisar()
    {
        if (avisado) return;
        avisado = true;
        conAudifonos = false;
        Transform a = Buscar("Audifonos");
        if (a != null) a.gameObject.SetActive(false);
        if (estado == Estado.Rutina) { estado = Estado.EsperandoAlarma; retrasoAlarma = Time.time + Random.Range(0.3f, 1.5f); }
    }

    public void GritarEvacuacion()
    {
        MostrarGlobo(true, "¡SALGAN TODOS, ES UN INCENDIO!");
        gritoHasta = Time.time + 5f;
        Avisar();
    }

    public void VerFuego()
    {
        if (estado != Estado.Rutina && estado != Estado.EsperandoAlarma) return;
        if (necesitaRescate || desorientada || conAudifonos) return;
        EmpezarEvacuacion();
        if (AgenteListo) agente.speed = Mathf.Max(agente.speed, 3.0f);
    }

    public void IrAlPulsador(PulsadorAlarma p)
    {
        if (p == null || necesitaRescate || desorientada) return;
        pulsadorObjetivo = p;
        Levantarse();
        estado = Estado.CorriendoAlPulsador;
        agente.speed = 3.4f;
        agente.stoppingDistance = 0.2f;
        IrA(p.transform.position + p.transform.rotation * new Vector3(0, -1.4f, -0.6f));
        MostrarGlobo(true, "¡FUEGO! ¡Voy a la alarma!");
        gritoHasta = Time.time + 4f;
    }

    void CorrerAlPulsador()
    {
        if (!AgenteListo) { Reubicar(); return; }
        if (SimulacroFICCT.Instancia != null && SimulacroFICCT.Instancia.Estado != EstadoSimulacro.Incendio) { EmpezarEvacuacion(); return; }
        if (!agente.pathPending && agente.remainingDistance < 0.9f)
        {
            if (hombroD != null) hombroD.localRotation = Quaternion.Euler(-90, 0, 0);
            if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.ActivarAlarmaPorEstudiante(this);
            agente.stoppingDistance = 0.3f;
            EmpezarEvacuacion();
        }
    }

    void IrA(Vector3 p)
    {
        if (!AgenteListo) Reubicar();
        if (!AgenteListo) return;
        NavMeshHit h;
        if (NavMesh.SamplePosition(p, out h, 2f, NavMesh.AllAreas)) agente.SetDestination(h.position);
        else agente.SetDestination(p);
    }

    void RondaGuardia()
    {
        if (!AgenteListo) { Reubicar(); return; }
        if (!agente.pathPending && agente.remainingDistance < 1.2f)
        {
            if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.AvisarCentroInterno(indiceGuardia + 1);
            MostrarGlobo(true, "¡Hay un incendio, salgan!");
            gritoHasta = Time.time + 3f;
            indiceGuardia++;
            if (indiceGuardia >= rutaGuardia.Length) { EmpezarEvacuacion(); return; }
            IrA(rutaGuardia[indiceGuardia].position);
        }
    }

    void EmpezarEvacuacion()
    {
        Levantarse();
        if (!AgenteListo)
        {
            if (estado == Estado.Rutina) { estado = Estado.EsperandoAlarma; retrasoAlarma = Time.time; }
            return;
        }
        estado = Estado.Evacuando;
        agente.speed = velocidad * Random.Range(1.15f, 1.6f);
        agente.stoppingDistance = 0.3f;
        pasoPorSalida = salidaPreferida == null;
        destinoFinal = SimulacroFICCT.Instancia != null ? SimulacroFICCT.Instancia.LugarEnEncuentro() : transform.position;
        quietoDesde = Time.time;
        IrAlSiguienteDestino();
    }

    bool MochilaEnElAula => mochila != null && mochila.gameObject.activeInHierarchy && !mochila.EnMano &&
                            (mochila.transform.position - posMochila).sqrMagnitude < 2.5f;

    void DarMediaVuelta()
    {
        fasesMochila = 2;
        estado = Estado.VolviendoMochila;
        agente.speed = velocidad * 1.5f;
        MostrarGlobo(true, "¡MI MOCHILA! Tengo que volver...");
        gritoHasta = Time.time + 4f;
        IrA(mochila != null ? posMochila : posicionInicial);
    }

    void VolverPorMochila()
    {
        if (!AgenteListo) { Reubicar(); return; }
        if (fasesMochila == 2)
        {
            if (mochila != null && !MochilaEnElAula)
            {
                fasesMochila = 4;
                MostrarGlobo(true, "¡Alguien se llevó mi mochila! Salgo...");
                gritoHasta = Time.time + 3f;
                EmpezarEvacuacion();
                return;
            }
            if (!agente.pathPending && agente.remainingDistance < 1.0f)
            {
                fasesMochila = 3;
                faseHasta = Time.time + 1.5f;
                agente.ResetPath();
            }
        }
        else if (fasesMochila == 3 && Time.time > faseHasta)
        {
            fasesMochila = 4;
            if (mochila != null && MochilaEnElAula) mochila.gameObject.SetActive(false);
            MostrarGlobo(true, "¡Ya la tengo!");
            gritoHasta = Time.time + 2.5f;
            EmpezarEvacuacion();
        }
    }

    void IrAlSiguienteDestino()
    {
        if (!AgenteListo) return;
        Vector3 d = pasoPorSalida ? destinoFinal : salidaPreferida.position;
        if (!pasoPorSalida && !Alcanzable(d)) { CambiarSalida(); d = pasoPorSalida ? destinoFinal : salidaPreferida.position; }
        agente.SetDestination(d);
    }

    bool Alcanzable(Vector3 d)
    {
        NavMeshPath camino = new NavMeshPath();
        return NavMesh.CalculatePath(transform.position, d, NavMesh.AllAreas, camino) && camino.status == NavMeshPathStatus.PathComplete;
    }

    void CambiarSalida()
    {
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (s != null && s.salidas != null)
            foreach (Transform t in s.salidas)
                if (t != null && t != salidaPreferida && Alcanzable(t.position)) { salidaPreferida = t; return; }
        pasoPorSalida = true;
    }

    public void Recalcular()
    {
        if (estado == Estado.Evacuando) IrAlSiguienteDestino();
    }

    void Evacuar()
    {
        if (!AgenteListo) { Reubicar(); return; }
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (vuelveMochila && fasesMochila == 0 && pasoPorSalida && transform.position.y < 0f && s != null && s.puntoEncuentro != null)
        {
            Vector3 dp = transform.position - s.puntoEncuentro.position; dp.y = 0;
            if (dp.magnitude < s.radioEncuentro + 9f)
            {
                if (mochila == null || MochilaEnElAula) { DarMediaVuelta(); return; }
                fasesMochila = 4;
            }
        }
        if (s != null && s.EnPuntoEncuentro(transform.position) && pasoPorSalida && !agente.pathPending && agente.remainingDistance < 1.0f) { Llego(); return; }
        if (!agente.pathPending && agente.remainingDistance < 1.2f)
        {
            if (!pasoPorSalida) { pasoPorSalida = true; IrAlSiguienteDestino(); }
            else if (s != null && s.EnPuntoEncuentro(transform.position)) Llego();
        }
        if (agente.velocity.sqrMagnitude > 0.05f) quietoDesde = Time.time;
        else
        {
            if (Time.time - quietoDesde > 1.2f && agente.remainingDistance > 1.5f) EmpujarAlDeAdelante();
            if (Time.time - quietoDesde > 3f && !destrabando) StartCoroutine(Destrabar());
            if (Time.time - quietoDesde > 6f)
            {
                quietoDesde = Time.time;
                if (agente.pathStatus != NavMeshPathStatus.PathComplete && ReubicarConectado()) { IrAlSiguienteDestino(); return; }
                if (!pasoPorSalida) CambiarSalida();
                IrAlSiguienteDestino();
            }
        }
    }

    Vector3 posControl;
    float tControl;
    bool EsEvacuadoNormal => !necesitaRescate && !desorientada && !bloqueaPuerta && segundosShock <= 0f &&
                             (!conAudifonos || avisado) && (centroInterno == 0 || avisado) && !esGuardia &&
                             (estado == Estado.EsperandoAlarma || estado == Estado.Evacuando || estado == Estado.Rutina);

    void Vigilar()
    {
        if (!alarmaSonando || !EsEvacuadoNormal) { tControl = 0f; return; }
        if (tControl == 0f) { tControl = Time.time + 15f; posControl = transform.position; return; }
        if (Time.time < tControl) return;
        if ((transform.position - posControl).magnitude < 1.2f)
        {
            Debug.Log("[Simulacro] " + name + " estaba trabado en " + transform.position.ToString("F1") + " (estado " + estado + ", camino " + (agente.enabled ? agente.pathStatus.ToString() : "sin agente") + "): buscando otra salida");
            if (estado != Estado.Evacuando) EmpezarEvacuacion();
            else
            {
                if (agente.pathStatus != NavMeshPathStatus.PathComplete) ReubicarConectado();
                if (AgenteListo) { CambiarSalida(); IrAlSiguienteDestino(); }
                if (!destrabando) StartCoroutine(Destrabar());
            }
        }
        tControl = Time.time + 15f;
        posControl = transform.position;
    }

    bool destrabando;
    System.Collections.IEnumerator Destrabar()
    {
        destrabando = true;
        if (Ocupado(transform.position, 0.35f) && AgenteListo)
        {
            Vector2 r = Random.insideUnitCircle.normalized * 0.5f;
            NavMeshHit h;
            if (NavMesh.SamplePosition(transform.position + new Vector3(r.x, 0, r.y), out h, 0.5f, NavMesh.AllAreas)) agente.Move(h.position - transform.position);
        }
        var tipo = agente.obstacleAvoidanceType;
        agente.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
        agente.avoidancePriority = Random.Range(10, 90);
        if (AgenteListo) IrAlSiguienteDestino();
        yield return new WaitForSeconds(2.5f);
        if (agente != null) agente.obstacleAvoidanceType = tipo;
        quietoDesde = Time.time;
        destrabando = false;
    }

    void EmpujarAlDeAdelante()
    {
        if (Time.time < empujandoHasta) return;
        Vector3 haciaDonde = agente.desiredVelocity.sqrMagnitude > 0.01f ? agente.desiredVelocity.normalized : transform.forward;
        foreach (Collider c in Physics.OverlapSphere(transform.position + Vector3.up + haciaDonde * 0.6f, 0.55f))
        {
            PersonaFICCT otra = c.GetComponentInParent<PersonaFICCT>();
            if (otra == null || otra == this) continue;
            otra.Empujar(haciaDonde * 0.25f);
            empujandoHasta = Time.time + 1.2f;
            return;
        }
    }

    public void Empujar(Vector3 desplazamiento)
    {
        if (estado == Estado.EnShock)
        {
            golpesShock++;
            if (golpesShock >= 3) Reaccionar();
            return;
        }
        empuje = Vector3.ClampMagnitude(empuje + desplazamiento * 2.5f, 1.2f);
    }

    void Reaccionar()
    {
        if (obstaculoPuerta != null) obstaculoPuerta.enabled = false;
        bloqueaPuerta = false;
        segundosShock = 0f;
        MostrarGlobo(false, null);
        if (cabeza != null) cabeza.localRotation = Quaternion.identity;
        EmpezarEvacuacion();
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.RecalcularTodos();
    }

    void Llego()
    {
        estado = Estado.ASalvo;
        if (AgenteListo) agente.ResetPath();
        if (globoAyuda != null) globoAyuda.SetActive(false);
        MostrarGlobo(false, null);
        ContarRescate();
    }

    bool contado;
    void ContarRescate()
    {
        if (contado || !fueGuiada || muerta || SimulacroFICCT.Instancia == null) return;
        contado = true;
        if (necesitaRescate) SimulacroFICCT.Instancia.PersonaSalvada(this);
        else SimulacroFICCT.Instancia.PersonaGuiada(this);
    }

    public void ContarSiVieneConmigo(Vector3 jugador)
    {
        if (contado || !fueGuiada || muerta) return;
        bool conmigo = estado == Estado.Siguiendo || estado == Estado.Evacuando || estado == Estado.ASalvo;
        if (conmigo && (transform.position.y < 0f || Vector3.Distance(transform.position, jugador) < 25f)) ContarRescate();
    }

    public bool PuedeCaerse => estado == Estado.Evacuando && !necesitaRescate && actividad != Actividad.Arrastrandose && actividad != Actividad.Desmayado;

    public void Caer(PersonaFICCT alLado)
    {
        if (!PuedeCaerse) return;
        necesitaRescate = true;
        estado = Estado.Arrastrandose;
        actividad = Actividad.Arrastrandose;
        AplicarPose();
        if (capsula != null) capsula.isTrigger = true;
        agente.speed = 0.3f;
        SimulacroFICCT sim = SimulacroFICCT.Instancia;
        Vector3 caida = sim != null ? sim.PuntoDescanso(transform.position, 0f) : DescansoCercano();
        destinoFinal = sim != null ? sim.PuntoDescanso(transform.position, -2.2f) : caida;
        StartCoroutine(RodarHasta(caida, true));
        MostrarGlobo(true, "¡AYUDA! ¡Me caí!");
        Caidos.Add(this);
        if (SimulacroFICCT.Instancia != null)
            SimulacroFICCT.Instancia.NuevaPersonaPorSalvar(alLado != null ? "¡Dos personas se cayeron en las gradas! Ayúdalas (E)." : "¡Alguien se cayó en las gradas y pide ayuda! (E)");
        if (alLado != null) alLado.Desmayarse(transform.forward);
    }

    System.Collections.IEnumerator RodarHasta(Vector3 destino, bool arrastrarseDespues)
    {
        if (agente.enabled) agente.enabled = false;
        Vector3 desde = transform.position;
        Quaternion rot = transform.rotation;
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.8f);
            transform.position = Vector3.Lerp(desde, destino, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f;
            yield return null;
        }
        transform.position = destino;
        transform.rotation = Quaternion.Euler(0, rot.eulerAngles.y + (arrastrarseDespues ? 0 : 90), 0);
        if (arrastrarseDespues)
        {
            agente.enabled = true;
            if (agente.isOnNavMesh) { agente.Warp(destino); agente.speed = 0.3f; agente.SetDestination(destinoFinal); }
        }
    }

    public bool Viva => !muerta;

    public bool PorSalvar => !muerta && (necesitaRescate || desorientada) &&
                             (estado == Estado.EsperandoAyuda || estado == Estado.Arrastrandose);
    public string TipoAyuda
    {
        get
        {
            string baseTipo = actividad == Actividad.Desmayado ? "Desmayado" : actividad == Actividad.Arrastrandose ? "Caído en la escalera" :
                              pideAyudaEnVentana ? "Atrapado en la ventana" : desorientada ? "Desorientado" :
                              estaHerido ? "Herido" : "Necesita ayuda";
            return string.IsNullOrEmpty(rolEtiqueta) ? baseTipo : rolEtiqueta + " (" + baseTipo + ")";
        }
    }
    public string Ubicacion
    {
        get
        {
            int piso = Mathf.Clamp(Mathf.RoundToInt(transform.position.y / 3.6f), 0, 4);
            string p = piso == 0 ? "Planta baja" : "Piso " + piso;
            float resto = Mathf.Repeat(transform.position.y, 3.6f);
            if (transform.position.x > 16.3f && transform.position.x < 25.1f && transform.position.z > 14.6f && resto > 0.6f && resto < 3.0f)
                return "Escalera, descanso entre el piso " + Mathf.FloorToInt(transform.position.y / 3.6f) + " y el " + (Mathf.FloorToInt(transform.position.y / 3.6f) + 1);
            string n = name;
            if (n.Contains("Vicedecano")) return p + " · Vicedecanato";
            if (n.Contains("Decano")) return p + " · Oficina del Decano";
            if (n.Contains("Oficina_Pequena")) return p + " · Pequeña Oficina (Decanato)";
            if (n.Contains("Sala_Auxiliares")) return p + " · Sala de Auxiliares";
            if (n.Contains("Sala_Reuniones")) return p + " · Sala de Reuniones";
            if (n.Contains("Bano_Hombres")) return p + " · Baño de hombres";
            if (n.Contains("Aula35")) return p + " · Aula 35";
            if (n.Contains("Aula37")) return p + " · Aula 37";
            if (n.Contains("Lab48")) return p + " · Lab 48 (Robótica)";
            if (n.Contains("Herido_Auditorio")) return p + " · Auditorio (pasillo del medio)";
            if (n.Contains("Desorientado")) return p + " · Hall, junto a la escalera";
            return p;
        }
    }
    public bool EstaASalvo => estado == Estado.ASalvo;
    public bool CercaDelSuelo => actividad == Actividad.SentadoEnPiso || actividad == Actividad.Desmayado ||
                                 actividad == Actividad.Arrastrandose || actividad == Actividad.Acostado;

    public void RecibirHumo(float dano)
    {
        if (muerta || estado == Estado.ASalvo) return;
        if (EsEvacuadoNormal) dano *= 0.35f;
        vida -= dano;
        if (vida < 35f && vida + dano >= 35f && (necesitaRescate || desorientada)) MostrarGlobo(true, "*cof* *cof* ¡No puedo respirar!");
        if (vida <= 0f) Morir("asfixia de humo");
    }

    void Morir(string causa)
    {
        muerta = true;
        Caidos.Remove(this);
        StopAllCoroutines();
        if (agente.enabled) agente.enabled = false;
        if (obstaculoPuerta != null) obstaculoPuerta.enabled = false;
        estado = Estado.EsperandoAyuda;
        actividad = Actividad.Desmayado;
        AplicarPose();
        if (capsula != null) capsula.isTrigger = true;
        if (globoAyuda != null) globoAyuda.SetActive(false);
        MostrarGlobo(true, "(falleció por " + causa + ")");
        if (textoGlobo != null) textoGlobo.color = new Color(1f, 0.4f, 0.4f);
        gritoHasta = 0;
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.PersonaMurio(this, causa);
    }

    Vector3 DescansoCercano()
    {
        float H = SimulacroFICCT.Instancia != null ? SimulacroFICCT.Instancia.altoPiso : 3.6f;
        Vector3 p = transform.position;
        float medio = H / 2f;
        float hObjetivo = Mathf.Round(p.y / medio) * medio;
        Vector3 mejor = p;
        float mejorD = float.MaxValue;
        for (float dx = -4.5f; dx <= 4.5f; dx += 0.5f)
            for (float dz = -4.5f; dz <= 4.5f; dz += 0.5f)
            {
                NavMeshHit h;
                Vector3 c = new Vector3(p.x + dx, hObjetivo, p.z + dz);
                if (!NavMesh.SamplePosition(c, out h, 0.4f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(h.position.y - hObjetivo) > 0.15f) continue;
                float d = new Vector2(dx, dz).sqrMagnitude + (h.position.y < p.y - 0.3f ? 4f : 0f);
                if (d < mejorD) { mejorD = d; mejor = h.position; }
            }
        return mejor;
    }

    public void Desmayarse(Vector3 empuje)
    {
        if (!PuedeCaerse) return;
        necesitaRescate = true;
        estado = Estado.EsperandoAyuda;
        actividad = Actividad.Desmayado;
        SimulacroFICCT sim = SimulacroFICCT.Instancia;
        Vector3 caida = sim != null ? sim.PuntoDescanso(transform.position, 1.0f) : transform.position + empuje.normalized * 0.4f;
        StartCoroutine(RodarHasta(caida, false));
        AplicarPose();
        if (capsula != null) capsula.isTrigger = true;
        MostrarGlobo(true, "(desmayado)");
        Caidos.Add(this);
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.NuevaPersonaPorSalvar(null);
    }

    public bool PuedeInteractuar =>
        !muerta && (estado == Estado.EsperandoAyuda || estado == Estado.Arrastrandose || estado == Estado.EnShock || estado == Estado.VolviendoMochila ||
        (estado == Estado.Rutina && alarmaSonando && (conAudifonos || centroInterno > 0)));

    public string TextoInteraccion
    {
        get
        {
            if (estado == Estado.EnShock) return "Presiona E para hacerla reaccionar (está en shock)";
            if (estado == Estado.VolviendoMochila) return "Presiona E para agarrarla de la mano y llevarla al lugar seguro";
            if (estado == Estado.Rutina) return conAudifonos ? "Presiona E para avisarle (tiene audífonos)" : "Presiona E para avisarle del incendio";
            if (actividad == Actividad.Desmayado) return "Presiona E para despertarla y ayudarla";
            if (requiereTeclaB && (estado == Estado.EsperandoAyuda || estado == Estado.Arrastrandose))
                return "Presiona B para ayudarle";
            return necesitaRescate ? "Presiona E para ayudar a esta persona" : "Presiona E para guiar a esta persona";
        }
    }

    public void Interactuar()
    {
        if (estado == Estado.EnShock) { Reaccionar(); return; }
        if (estado == Estado.Rutina) { Avisar(); return; }
        if (estado == Estado.VolviendoMochila)
        {
            fasesMochila = 4;
            MostrarGlobo(true, "Está bien... ¡vamos!");
            gritoHasta = Time.time + 2.5f;
        }
        else if (estado != Estado.EsperandoAyuda && estado != Estado.Arrastrandose) return;
        SeguirAlJugador();
        if (SimulacroFICCT.Instancia != null)
        {
            if (requiereTeclaB)
                SimulacroFICCT.Instancia.Aviso("<b>Tú:</b> \"Le ayudo ingeniero, sígame\"", 5f);
            else
                SimulacroFICCT.Instancia.Aviso("La persona te sigue. Llévala afuera del edificio hasta el punto de encuentro.", 5f);
        }
    }

    public bool DeLaMano { get; private set; }
    public bool PuedeTomarDeLaMano => !muerta && estado != Estado.ASalvo;

    public void TomarDeLaMano()
    {
        if (!PuedeTomarDeLaMano) return;
        if (DeLaMano) { SoltarMano(); return; }
        if (obstaculoPuerta != null) obstaculoPuerta.enabled = false;
        bloqueaPuerta = false; segundosShock = 0f; fasesMochila = 4;
        if (conAudifonos || centroInterno > 0) Avisar();
        SeguirAlJugador();
        DeLaMano = true;
        agente.stoppingDistance = 1.0f;
        MostrarGlobo(true, "¡Vamos!");
        gritoHasta = Time.time + 2f;
        if (SimulacroFICCT.Instancia != null)
            SimulacroFICCT.Instancia.Aviso("La llevas de la mano. Presiona M otra vez para soltarla.", 3f);
    }

    public void SoltarMano()
    {
        DeLaMano = false;
        agente.stoppingDistance = 0.3f;
        if (alarmaSonando) EmpezarEvacuacion();
        else { estado = Estado.Rutina; if (AgenteListo) agente.ResetPath(); }
    }

    void SeguirAlJugador()
    {
        fueGuiada = true;
        Caidos.Remove(this);
        estado = Estado.Siguiendo;
        if (globoAyuda != null) globoAyuda.SetActive(false);
        MostrarGlobo(false, null);
        if (cabeza != null) cabeza.localRotation = Quaternion.identity;
        if (capsula != null) capsula.isTrigger = false;
        Levantarse();
        agente.speed = Mathf.Max(velocidad, 2.4f);
        agente.stoppingDistance = 1.6f;
    }

    void Seguir()
    {
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (s == null || s.jugador == null) return;
        if (!AgenteListo) { Reubicar(); return; }
        bool afuera = transform.position.y < -0.1f;
        if (afuera || s.EnPuntoEncuentro(transform.position))
        {
            ContarRescate();
            DeLaMano = false;
            agente.stoppingDistance = 0.3f;
            agente.speed = velocidad * 1.3f;
            estado = Estado.Evacuando;
            pasoPorSalida = true;
            destinoFinal = s.LugarEnEncuentro();
            IrAlSiguienteDestino();
            return;
        }
        if (Time.time > siguienteRepath)
        {
            siguienteRepath = Time.time + 0.3f;
            agente.SetDestination(s.jugador.position);
        }
    }

    void Levantarse()
    {
        if (actividad != Actividad.Caminar && actividad != Actividad.Parado)
        {
            actividad = Actividad.Parado;
            AplicarPose();
        }
        if (!AgenteListo) Reubicar();
    }

    void Reubicar()
    {
        if (obstaculoPuerta != null && obstaculoPuerta.enabled) return;
        if (alarmaSonando && ReubicarConectado()) return;
        Vector3 p = transform.position;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(p, out hit, 0.6f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - p.y) < 0.6f) { Ubicar(hit.position); return; }
        for (float r = 0.5f; r <= 4f; r += 0.5f)
            for (int a = 0; a < 12; a++)
            {
                float ang = a * Mathf.PI / 6f;
                Vector3 c = p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                if (!NavMesh.SamplePosition(c, out hit, 0.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - p.y) > 0.6f) continue;
                if (ParedEntre(p, hit.position)) continue;
                if (Ocupado(hit.position)) continue;
                Ubicar(hit.position);
                return;
            }
    }

    bool saltando;
    Vector3 destinoSalto;
    System.Collections.IEnumerator SaltarHasta(Vector3 destino)
    {
        saltando = true;
        destinoSalto = destino;
        if (agente.enabled) agente.enabled = false;
        if (actividad != Actividad.Parado && actividad != Actividad.Caminar) { actividad = Actividad.Parado; AplicarPose(); }
        Vector3 desde = transform.position;
        Vector3 dir = destino - desde; dir.y = 0;
        if (dir.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(dir);
        float dist = dir.magnitude;
        int saltos = Mathf.Max(1, Mathf.CeilToInt(dist / 1.1f));
        float dur = Mathf.Max(0.6f, dist / 1.6f), t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            float alto = 0.85f * Mathf.Abs(Mathf.Sin(k * saltos * Mathf.PI));
            transform.position = Vector3.Lerp(desde, destino, k) + Vector3.up * alto;
            Rot(hombroI, -120); Rot(hombroD, -120);
            Rot(caderaI, -40 * Mathf.Sin(k * saltos * Mathf.PI)); Rot(caderaD, -40 * Mathf.Sin(k * saltos * Mathf.PI));
            yield return null;
        }
        Rot(hombroI, 0); Rot(hombroD, 0); Rot(caderaI, 0); Rot(caderaD, 0);
        transform.position = destino;
        agente.enabled = true;
        agente.Warp(destino);
        saltando = false;
        if (estado == Estado.Siguiendo && SimulacroFICCT.Instancia != null && SimulacroFICCT.Instancia.jugador != null) agente.SetDestination(SimulacroFICCT.Instancia.jugador.position);
        else if (estado == Estado.Evacuando) IrAlSiguienteDestino();
    }

    static bool ParedEntre(Vector3 a, Vector3 b)
    {
        Vector3 desde = a + Vector3.up * 1.3f, hasta = b + Vector3.up * 1.3f;
        Vector3 d = hasta - desde;
        foreach (RaycastHit h in Physics.RaycastAll(desde, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<PersonaFICCT>() != null) continue;
            if (h.collider.GetComponentInParent<Agarrable>() != null) continue;
            return true;
        }
        return false;
    }

    void Ubicar(Vector3 pos)
    {
        Vector3 dif = pos - transform.position; dif.y = 0;
        if (dif.magnitude > 0.6f && !saltando) { StartCoroutine(SaltarHasta(pos)); return; }
        transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        agente.enabled = true;
        agente.Warp(pos);
    }

    bool ReubicarConectado()
    {
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (s == null || s.puntoEncuentro == null) return false;
        Vector3 p = transform.position, meta = s.puntoEncuentro.position;
        NavMeshHit hm;
        if (NavMesh.SamplePosition(meta, out hm, 4f, NavMesh.AllAreas)) meta = hm.position;
        NavMeshPath camino = new NavMeshPath();
        float[] radios = { 0f, 0.6f, 1.2f, 1.8f, 2.5f, 3.3f, 4.2f, 5.5f, 7f };
        foreach (float r in radios)
        {
            int pasos = r == 0f ? 1 : 12;
            float mejorD = float.MaxValue; Vector3 mejor = Vector3.zero;
            for (int a = 0; a < pasos; a++)
            {
                float ang = a * Mathf.PI * 2f / pasos;
                Vector3 c = p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
                NavMeshHit h;
                if (!NavMesh.SamplePosition(c, out h, 0.6f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(h.position.y - p.y) > 0.6f) continue;
                if (!NavMesh.CalculatePath(h.position, meta, NavMesh.AllAreas, camino) || camino.status != NavMeshPathStatus.PathComplete) continue;
                if (r > 0f && ParedEntre(p, h.position)) continue;
                if (Ocupado(h.position)) continue;
                float d = (h.position - p).sqrMagnitude;
                if (d < mejorD) { mejorD = d; mejor = h.position; }
            }
            if (mejorD < float.MaxValue)
            {
                Ubicar(mejor);
                return true;
            }
        }
        return false;
    }

    void MostrarGlobo(bool ver, string texto)
    {
        if (textoGlobo == null)
        {
            if (!ver) return;
            GameObject g = new GameObject("Globo_Dialogo");
            g.transform.SetParent(transform, false);
            g.transform.localPosition = new Vector3(0, 2.35f, 0);
            textoGlobo = g.AddComponent<TextMeshPro>();
            textoGlobo.fontSize = 3f;
            textoGlobo.alignment = TextAlignmentOptions.Center;
            textoGlobo.color = new Color(1f, 0.95f, 0.5f);
            textoGlobo.fontStyle = FontStyles.Bold;
            textoGlobo.rectTransform.sizeDelta = new Vector2(4f, 1f);
        }
        textoGlobo.gameObject.SetActive(ver);
        if (ver && texto != null) textoGlobo.text = texto;
    }

    void LateUpdate()
    {
        if (Camera.main == null) return;
        Transform cam = Camera.main.transform;
        if (textoGlobo != null && textoGlobo.gameObject.activeSelf)
            textoGlobo.transform.rotation = Quaternion.LookRotation(textoGlobo.transform.position - cam.position);
        if (globoBillboard && globoAyuda != null && globoAyuda.activeSelf)
            globoAyuda.transform.rotation = Quaternion.LookRotation(globoAyuda.transform.position - cam.position);
    }

    void AplicarPose()
    {
        if (cuerpo == null) return;
        cuerpo.localPosition = Vector3.zero;
        cuerpo.localRotation = Quaternion.identity;
        Rot(caderaI, 0); Rot(caderaD, 0); Rot(rodillaI, 0); Rot(rodillaD, 0);
        Rot(hombroI, 0); Rot(hombroD, 0);
        switch (actividad)
        {
            case Actividad.Sentado:
                cuerpo.localPosition = new Vector3(0, -0.43f, 0.05f);
                Rot(caderaI, -90); Rot(caderaD, -90); Rot(rodillaI, 90); Rot(rodillaD, 90);
                Rot(hombroI, -35); Rot(hombroD, -35);
                break;
            case Actividad.SentadoEnPiso:
                cuerpo.localPosition = new Vector3(0, -0.82f, 0);
                Rot(caderaI, -90); Rot(caderaD, -90);
                Rot(hombroI, -20); Rot(hombroD, -60);
                break;
            case Actividad.Acostado:
                cuerpo.localRotation = Quaternion.Euler(-90, 0, 0);
                cuerpo.localPosition = new Vector3(0, 0.6f, 0.9f);
                Rot(hombroD, -150);
                break;
            case Actividad.Desmayado:
                cuerpo.localRotation = Quaternion.Euler(-90, 0, 0);
                cuerpo.localPosition = new Vector3(0, 0.14f, 0.9f);
                Rot(hombroI, -20); Rot(hombroD, 30);
                break;
            case Actividad.Arrastrandose:
                cuerpo.localRotation = Quaternion.Euler(90, 0, 0);
                cuerpo.localPosition = new Vector3(0, 0.15f, -0.9f);
                break;
            case Actividad.TomandoCafe:
                Rot(hombroD, -75);
                break;
        }
    }

    static void Rot(Transform t, float x) { if (t != null) t.localRotation = Quaternion.Euler(x, 0, 0); }

    void Animar(float rapidez)
    {
        if (cuerpo == null) return;
        if (actividad == Actividad.Arrastrandose)
        {
            float f = Time.time * 3f;
            Rot(hombroI, -150 + Mathf.Sin(f) * 30f); Rot(hombroD, -150 - Mathf.Sin(f) * 30f);
            Rot(caderaI, Mathf.Sin(f) * 15f); Rot(caderaD, -Mathf.Sin(f) * 15f);
            return;
        }
        if (actividad == Actividad.Desmayado || actividad == Actividad.Acostado) return;
        if (rapidez > 0.15f)
        {
            float f = Time.time * (4f + rapidez * 2f);
            float a = Mathf.Sin(f) * Mathf.Clamp(rapidez * 18f, 10f, 35f);
            Rot(caderaI, a); Rot(caderaD, -a);
            Rot(rodillaI, Mathf.Max(0, -a)); Rot(rodillaD, Mathf.Max(0, a));
            Rot(hombroI, -a * 0.8f); Rot(hombroD, a * 0.8f);
            float salto = 0f;
            foreach (PersonaFICCT c in Caidos)
            {
                if (c == null || c == this) continue;
                Vector3 d = c.transform.position - transform.position; d.y = 0;
                if (d.magnitude < 0.9f) { salto = 0.35f; break; }
            }
            if (Time.time < empujandoHasta) { Rot(hombroI, -80); Rot(hombroD, -80); }
            if (DeLaMano) Rot(hombroI, -70);
            cuerpo.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(f)) * 0.05f + salto, 0);
            return;
        }
        if (estado == Estado.EnShock)
        {
            Rot(hombroI, -150); Rot(hombroD, -150);
            return;
        }
        if (estado == Estado.Rutina || estado == Estado.ASalvo || estado == Estado.EsperandoAyuda)
        {
            switch (actividad)
            {
                case Actividad.Ensenando: Rot(hombroD, -100 + Mathf.Sin(Time.time * 2f) * 25f); break;
                case Actividad.Exponiendo:
                    if (hombroD != null) hombroD.localRotation = Quaternion.Euler(-85, -40 + Mathf.Sin(Time.time) * 15f, 0);
                    break;
                case Actividad.TomandoCafe: Rot(hombroD, -75 - Mathf.Max(0, Mathf.Sin(Time.time * 0.8f)) * 40f); break;
                case Actividad.Comprando: Rot(hombroD, -60 + Mathf.Sin(Time.time * 1.5f) * 10f); break;
                case Actividad.Ventana:
                    Rot(hombroI, -160 + Mathf.Sin(Time.time * 5f) * 25f); Rot(hombroD, -160 - Mathf.Sin(Time.time * 5f) * 25f);
                    break;
                case Actividad.Parado:
                case Actividad.Caminar:
                    Rot(caderaI, 0); Rot(caderaD, 0); Rot(rodillaI, 0); Rot(rodillaD, 0);
                    Rot(hombroI, 0); Rot(hombroD, 0);
                    cuerpo.localPosition = Vector3.zero;
                    if (estado == Estado.EsperandoAyuda && necesitaRescate && hombroD != null)
                    {
                        if (requiereTeclaB) hombroD.localRotation = Quaternion.Euler(-120f + Mathf.Sin(Time.time * 4f) * 18f, 0, -28f);
                        else Rot(hombroD, -150 + Mathf.Sin(Time.time * 4f) * 20f);
                    }
                    break;
            }
            if (conCelular && estado == Estado.Rutina) Rot(hombroD, actividad == Actividad.Sentado ? -95 : -110);
        }
        if (DeLaMano && hombroI != null) hombroI.localRotation = Quaternion.Euler(-70, 0, 0);
        {
        }
    }
}
