using UnityEngine;

public class LuzEmergencia : MonoBehaviour
{
    public float intensidadMaxima = 3f;
    public float velocidad = 1.5f;
    Light luz;
    float desfase;

    void Awake()
    {
        luz = GetComponent<Light>();
        desfase = Random.value;
    }

    void Update()
    {
        if (luz != null) luz.intensity = intensidadMaxima * (0.25f + 0.75f * Mathf.PingPong(Time.time * velocidad + desfase, 1f));
    }
}
