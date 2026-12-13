using UnityEngine;

public class Lavamanos : MonoBehaviour
{
    public ParticleSystem agua;
    float hasta;

    public void Usar()
    {
        if (agua != null) { agua.Play(); hasta = Time.time + 2.5f; }
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.MojarCara();
    }

    void Update()
    {
        if (agua != null && agua.isPlaying && Time.time > hasta) agua.Stop();
    }
}
