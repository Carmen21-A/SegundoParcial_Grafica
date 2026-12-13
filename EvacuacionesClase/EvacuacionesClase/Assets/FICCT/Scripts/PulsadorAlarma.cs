using UnityEngine;

public class PulsadorAlarma : MonoBehaviour
{
    public void Activar()
    {
        if (SimulacroFICCT.Instancia != null) SimulacroFICCT.Instancia.ActivarAlarma(true);
    }
}
