using UnityEngine;
using UnityEngine.InputSystem;

public class Extintor : MonoBehaviour
{
    public ParticleSystem espuma;
    public float alcance = 4.5f;
    public float carga = 14f;
    public float potencia = 1f;

    public bool EnMano { get; private set; }
    Transform camara;
    float cargaRestante;

    void Awake()
    {
        cargaRestante = carga;
        if (espuma != null) espuma.Stop();
    }

    public string TextoInteraccion => "Presiona E para agarrar el extintor";

    public void Recoger(Transform camaraJugador)
    {
        if (EnMano) return;
        EnMano = true;
        camara = camaraJugador;
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        transform.SetParent(camara, false);
        transform.localPosition = new Vector3(0.32f, -0.42f, 0.55f);
        transform.localRotation = Quaternion.Euler(0, 0, 0);
        if (SimulacroFICCT.Instancia != null)
            SimulacroFICCT.Instancia.Aviso("Tienes el extintor: mantén CLIC IZQUIERDO apuntando a un fuego pequeño.", 5f);
    }

    void Update()
    {
        if (!EnMano || Time.timeScale == 0f) return;
        bool usando = Mouse.current != null && Mouse.current.leftButton.isPressed && cargaRestante > 0f;
        if (espuma != null)
        {
            if (usando && !espuma.isPlaying) espuma.Play();
            else if (!usando && espuma.isPlaying) espuma.Stop();
        }
        if (chorro == null)
        {
            chorro = gameObject.AddComponent<AudioSource>();
            chorro.clip = SonidosFICCT.Extintor();
            chorro.loop = true;
            chorro.playOnAwake = false;
            chorro.spatialBlend = 0.6f;
            chorro.volume = 0.7f;
        }
        if (usando && !chorro.isPlaying) chorro.Play();
        else if (!usando && chorro.isPlaying) chorro.Stop();
        if (!usando) return;
        cargaRestante -= Time.deltaTime;
        if (cargaRestante <= 0f && SimulacroFICCT.Instancia != null)
            SimulacroFICCT.Instancia.Aviso("El extintor se quedó vacío. Busca otro junto a la escalera de cada piso.", 4f);
        RaycastHit[] golpes = Physics.SphereCastAll(camara.position, 0.35f, camara.forward, alcance, ~0, QueryTriggerInteraction.Collide);
        foreach (RaycastHit h in golpes)
        {
            FuegoFICCT f = h.collider.GetComponentInParent<FuegoFICCT>();
            if (f != null) f.Extinguir(potencia * Time.deltaTime);
        }
    }

    public bool Vacio => cargaRestante <= 0f;
    AudioSource chorro;
    public void Soltar()
    {
        EnMano = false;
        transform.SetParent(null, true);
        gameObject.SetActive(false);
    }

    public void Lanzar(float fuerza)
    {
        if (!EnMano) return;
        EnMano = false;
        if (espuma != null) espuma.Stop();
        if (chorro != null) chorro.Stop();
        transform.SetParent(null, true);
        foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = true;
        Proyectil.Lanzar(gameObject, camara, 6f, fuerza);
    }
}
