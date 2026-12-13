using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Bocina : MonoBehaviour
{
    AudioSource fuente;

    void Awake()
    {
        fuente = GetComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = true;
        fuente.spatialBlend = 1f;
        fuente.rolloffMode = AudioRolloffMode.Logarithmic;
        fuente.minDistance = 2.5f;
        fuente.maxDistance = 40f;
        fuente.dopplerLevel = 0f;
        fuente.volume = 1f;
    }

    void Update()
    {
        if (fuente == null || !fuente.isPlaying) return;
        AudioListener oido = OidoJugador();
        if (oido == null) return;
        int pisos = Mathf.RoundToInt(Mathf.Abs(oido.transform.position.y - transform.position.y) / 3.6f);
        fuente.volume = Mathf.Pow(0.35f, pisos);
    }

    static AudioListener oidoCache;
    public static AudioListener OidoJugador()
    {
        if (oidoCache == null || !oidoCache.isActiveAndEnabled) oidoCache = FindAnyObjectByType<AudioListener>();
        return oidoCache;
    }

    public void Sonar(AudioClip clip)
    {
        if (fuente == null || clip == null) return;
        fuente.clip = clip;
        fuente.time = Random.Range(0f, 0.5f);
        fuente.Play();
    }

    public void Callar() { if (fuente != null) fuente.Stop(); }
}
