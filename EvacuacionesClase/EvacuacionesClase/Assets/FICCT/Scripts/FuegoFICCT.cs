using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class FuegoFICCT : MonoBehaviour
{
    [Header("Tipo")]
    public bool pequeno = true;
    public float aguante = 3f;

    [Header("Crecimiento")]
    public float escalaInicial = 0.5f;
    public float escalaFinal = 1.5f;
    public float segundosCrecer = 25f;

    [Header("Expansión")]
    public float segundosParaExpandirse = 120f;
    public float intervaloPropagar = 18f;
    public int hijosMaximos = 3;
    public const int MAX_FUEGOS = 45;

    [Header("Humo")]
    public float radioHumo = 0f;
    public float danoHumoDePie = 6f;
    public float danoHumoAgachado = 1.5f;

    [Header("Partes")]
    public ParticleSystem llamas;
    public ParticleSystem humo;
    public Light luz;

    public static readonly List<FuegoFICCT> Activos = new List<FuegoFICCT>();
    static List<Transform> combustibles;
    static readonly HashSet<Transform> quemados = new HashSet<Transform>();
    static float ultimoAvisoAvivado;
    static float primerIncendio = -1f;
    public const float MINUTOS_POR_PISO = 4f;

    public static string Ubicacion(FuegoFICCT f)
    {
        int piso = Piso(f.transform.position.y);
        string n = f.name.Replace("(Clone)", "");
        string[] partes = n.Split('_');
        string lugar = "";
        bool despuesDelPiso = false;
        foreach (string p in partes)
        {
            if (p == "PB" || (p.Length >= 2 && p[0] == 'P' && char.IsDigit(p[1]))) { despuesDelPiso = true; continue; }
            if (despuesDelPiso) lugar += (lugar == "" ? "" : " ") + System.Text.RegularExpressions.Regex.Replace(p, "(?<=[a-z])(?=[A-Z0-9])", " ");
        }
        return (piso == 0 ? "Planta baja" : "Piso " + piso) + (lugar != "" ? " · " + lugar : "");
    }

    public static int Piso(float y) => Mathf.Clamp(Mathf.RoundToInt(y / 3.6f), 0, 4);

    public static float LlegaAlPiso(int piso)
    {
        if (primerIncendio < 0f) return float.MaxValue;
        float min = SimulacroFICCT.Instancia != null ? SimulacroFICCT.Instancia.minutosPorPiso : MINUTOS_POR_PISO;
        return primerIncendio + min * 60f * (1 + (4 - piso));
    }

    public bool Encendido { get; private set; }
    public bool Apagado { get; private set; }
    public bool Expandido { get; private set; }
    public bool Avivado { get; private set; }
    float vidaFuego, escala, intensidadLuz, encendidoEn;
    int hijos;
    bool jugadorDentro;
    float avisoHumo;

    public float RadioActual => Mathf.Max(radioHumo, Expandido ? 3f : 0f) * Mathf.Max(1f, transform.localScale.x);
    public float FactorHumo => (Expandido ? 2f : 1f) * (Avivado ? 1.5f : 1f);

    void Awake()
    {
        vidaFuego = aguante;
        if (luz != null) { intensidadLuz = luz.intensity; luz.enabled = false; }
        if (llamas != null) llamas.Stop();
        if (humo != null) humo.Stop();
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
        transform.localScale = Vector3.one * escalaInicial;
    }

    void OnDisable() { Activos.Remove(this); }

    public void Encender()
    {
        if (Encendido || Apagado) return;
        Encendido = true;
        encendidoEn = Time.time;
        gameObject.SetActive(true);
        Activos.Add(this);
        if (llamas != null) llamas.Play();
        if (humo != null) humo.Play();
        if (luz != null) luz.enabled = Activos.Count < 22;
        SonarFuego();
        foreach (Collider c in GetComponents<Collider>()) c.enabled = true;
        StartCoroutine(Crecer());
        StartCoroutine(Expandirse());
        if (primerIncendio < 0f) primerIncendio = Time.time;
        if (Time.time >= LlegaAlPiso(Piso(transform.position.y))) RevisarCombustibles();
    }

    IEnumerator Crecer()
    {
        float t = 0f;
        while (t < segundosCrecer && !Apagado)
        {
            t += Time.deltaTime;
            escala = Mathf.Lerp(escalaInicial, escalaFinal, t / segundosCrecer);
            if (!pequeno || vidaFuego >= aguante) transform.localScale = Vector3.one * escala;
            yield return null;
        }
    }

    IEnumerator Expandirse()
    {
        if (pequeno) yield break;
        int piso = Piso(transform.position.y);
        while (!Apagado && (Time.time - encendidoEn < segundosParaExpandirse || Time.time < LlegaAlPiso(piso)))
            yield return new WaitForSeconds(1f);
        if (Apagado) yield break;
        Expandido = true;
        if (humo != null) { var em = humo.emission; em.rateOverTimeMultiplier *= 2.2f; }
        if (llamas != null) { var em = llamas.emission; em.rateOverTimeMultiplier *= 1.6f; }
        if (luz != null) luz.range *= 1.4f;
        StartCoroutine(CrecerMas());
        while (!Apagado)
        {
            yield return new WaitForSeconds(Avivado ? intervaloPropagar * 0.35f : intervaloPropagar);
            if (SimulacroFICCT.Instancia != null && SimulacroFICCT.Instancia.Estado == EstadoSimulacro.Terminado) yield break;
            if (hijos < (Avivado ? hijosMaximos * 2 : hijosMaximos)) Propagar();
            RevisarCombustibles();
        }
    }

    IEnumerator CrecerMas()
    {
        float desde = transform.localScale.x, hasta = Mathf.Max(escalaFinal, 1.2f) * 1.9f, t = 0f;
        while (t < 40f && !Apagado)
        {
            t += Time.deltaTime;
            float e = Mathf.Lerp(desde, hasta * (Avivado ? 1.3f : 1f), t / 40f);
            transform.localScale = Vector3.one * e;
            yield return null;
        }
    }

    void Propagar()
    {
        if (Activos.Count >= MAX_FUEGOS) return;
        Vector3 p = transform.position;
        for (int intento = 0; intento < 8; intento++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector3 c = p + new Vector3(dir.x, 0, dir.y) * Random.Range(1.8f, 3.2f);
            NavMeshHit h;
            if (!NavMesh.SamplePosition(c, out h, 1.2f, NavMesh.AllAreas)) continue;
            if (Mathf.Abs(h.position.y - p.y) > 0.4f) continue;
            if (Physics.Linecast(p + Vector3.up * 0.6f, h.position + Vector3.up * 0.6f, ~0, QueryTriggerInteraction.Ignore)) continue;
            bool ocupado = false;
            foreach (FuegoFICCT f in Activos) if (f != null && (f.transform.position - h.position).sqrMagnitude < 1.6f) { ocupado = true; break; }
            if (ocupado) continue;
            NuevoFoco(h.position, false);
            return;
        }
    }

    FuegoFICCT NuevoFoco(Vector3 pos, bool deCombustible)
    {
        FuegoFICCT f = Instantiate(this, pos, Quaternion.identity, transform.parent);
        f.name = deCombustible ? "Fuego_Computadora" : "Fuego_Propagado";
        Transform cq = f.transform.Find("Computadora_Quemada");
        if (cq != null) Destroy(cq.gameObject);
        if (Expandido)
        {
            if (f.humo != null) { var em = f.humo.emission; em.rateOverTimeMultiplier /= 2.2f; }
            if (f.llamas != null) { var em = f.llamas.emission; em.rateOverTimeMultiplier /= 1.6f; }
            if (f.luz != null) f.luz.range /= 1.4f;
        }
        f.pequeno = false;
        f.escalaInicial = 0.4f;
        f.escalaFinal = deCombustible ? 1.8f : 1.3f;
        f.segundosCrecer = deCombustible ? 8f : 20f;
        f.radioHumo = Mathf.Max(3f, radioHumo);
        f.segundosParaExpandirse = deCombustible ? 30f : 60f;
        f.hijosMaximos = 2;
        hijos++;
        f.Encender();
        return f;
    }

    void RevisarCombustibles()
    {
        if (combustibles == null)
        {
            combustibles = new List<Transform>();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
                if (t.name == "Computadora" || t.name == "Impresora") combustibles.Add(t);
        }
        Vector3 p = transform.position;
        float alcance = 1.6f + transform.localScale.x * 0.6f;
        foreach (Transform t in combustibles)
        {
            if (t == null || quemados.Contains(t) || !t.gameObject.activeInHierarchy) continue;
            Vector3 d = t.position - p;
            if (d.y < -0.3f || d.y > 1.8f) continue;
            d.y = 0;
            if (d.magnitude > alcance) continue;
            if (Physics.Linecast(p + Vector3.up * 0.6f, t.position, ~0, QueryTriggerInteraction.Ignore))
            {
                if (d.magnitude > 1.2f) continue;
            }
            Quemar(t);
            Avivado = true;
            NavMeshHit h;
            Vector3 suelo = new Vector3(t.position.x, p.y, t.position.z);
            if (Activos.Count < MAX_FUEGOS && NavMesh.SamplePosition(suelo, out h, 1.5f, NavMesh.AllAreas)) NuevoFoco(h.position, true);
            SimulacroFICCT s = SimulacroFICCT.Instancia;
            if (s != null && Time.time - ultimoAvisoAvivado > 20f)
            {
                ultimoAvisoAvivado = Time.time;
                s.Aviso("¡El fuego alcanzó una computadora y se AVIVÓ! Se expande más rápido.", 4f);
            }
        }
    }

    AudioSource sonido;
    static AudioClip clipFuego;

    void SonarFuego()
    {
        if (clipFuego == null)
        {
            SimulacroFICCT s = SimulacroFICCT.Instancia;
            clipFuego = s != null && s.sonidoFuego != null ? s.sonidoFuego : SimulacroFICCT.BuscarClip("Fuego");
        }
        if (clipFuego == null) return;
        sonido = GetComponent<AudioSource>();
        if (sonido == null) sonido = gameObject.AddComponent<AudioSource>();
        sonido.clip = clipFuego;
        sonido.loop = true;
        sonido.playOnAwake = false;
        sonido.spatialBlend = 1f;
        sonido.rolloffMode = AudioRolloffMode.Logarithmic;
        sonido.minDistance = pequeno ? 0.8f : 1.5f;
        sonido.maxDistance = pequeno ? 10f : 22f;
        sonido.dopplerLevel = 0f;
        sonido.volume = pequeno ? 0.6f : 1f;
        sonido.time = Random.Range(0f, Mathf.Max(0f, clipFuego.length - 0.1f));
        sonido.Play();
    }

    void ActualizarSonido()
    {
        if (sonido == null || !sonido.isPlaying) return;
        AudioListener oido = Bocina.OidoJugador();
        if (oido == null) return;
        int pisos = Mathf.RoundToInt(Mathf.Abs(oido.transform.position.y - transform.position.y) / 3.6f);
        float baseVol = (pequeno ? 0.6f : 1f) * Mathf.Clamp(transform.localScale.x, 0.6f, 1.6f);
        sonido.volume = baseVol * Mathf.Pow(0.25f, pisos);
    }

    static void Quemar(Transform t)
    {
        quemados.Add(t);
        MaterialPropertyBlock mpb = new MaterialPropertyBlock();
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", new Color(0.05f, 0.04f, 0.035f));
            mpb.SetColor("_Color", new Color(0.05f, 0.04f, 0.035f));
            r.SetPropertyBlock(mpb);
        }
        Agarrable a = t.GetComponent<Agarrable>();
        if (a != null) a.enabled = false;
    }

    void Update()
    {
        if (!Encendido || Apagado) return;
        ActualizarSonido();
        if (luz != null) luz.intensity = intensidadLuz * (0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 8f, transform.position.x));
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (s == null || s.salud == null || s.jugador == null) return;
        if (jugadorDentro) s.salud.Prender();
        float radio = RadioActual;
        if (radio > 0f)
        {
            Vector3 d = s.jugador.position - transform.position;
            float alto = d.y;
            d.y = 0;
            if (d.magnitude < radio && alto > -0.5f && alto < 3.2f)
            {
                bool agachado = s.controlador != null && s.controlador.Agachado;
                s.salud.Danar((agachado ? danoHumoAgachado : danoHumoDePie) * FactorHumo * (s.CaraMojada ? 0.5f : 1f) * Time.deltaTime);
                if (!agachado && Time.time > avisoHumo)
                {
                    avisoHumo = Time.time + 6f;
                    s.Aviso("¡Estás en el humo! Agáchate con C: pierdes vida más lento.", 3f);
                }
            }
        }
    }

    public void Extinguir(float cantidad)
    {
        if (!Encendido || Apagado) return;
        SimulacroFICCT s = SimulacroFICCT.Instancia;
        if (!pequeno)
        {
            if (s != null && Time.time > avisoHumo) { avisoHumo = Time.time + 3f; s.Aviso("Este fuego es demasiado GRANDE: no se puede apagar. ¡Evacúa!", 3f); }
            return;
        }
        vidaFuego -= cantidad;
        transform.localScale = Vector3.one * Mathf.Max(0.15f, escala * Mathf.Clamp01(vidaFuego / aguante));
        if (vidaFuego <= 0f) ApagarDelTodo();
    }

    void ApagarDelTodo()
    {
        Apagado = true;
        Activos.Remove(this);
        if (llamas != null) llamas.Stop();
        if (humo != null) humo.Stop();
        if (luz != null) luz.enabled = false;
        if (sonido != null) sonido.Stop();
        foreach (Collider c in GetComponents<Collider>()) c.enabled = false;
        jugadorDentro = false;
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.FuegoApagado();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Limpiar() { Activos.Clear(); combustibles = null; quemados.Clear(); primerIncendio = -1f; clipFuego = null; }
    public static void LimpiarAlRecargar() { Limpiar(); }

    void OnTriggerEnter(Collider otro) { if (otro.GetComponent<SaludJugador>() != null) jugadorDentro = true; }
    void OnTriggerExit(Collider otro) { if (otro.GetComponent<SaludJugador>() != null) jugadorDentro = false; }
}
