using UnityEngine;
using UnityEngine.AI;

public class RutaBloqueada : MonoBehaviour
{
    public GameObject escombros;
    public NavMeshObstacle obstaculo;
    public FuegoFICCT fuego;
    public SenalSalida[] senalesAfectadas;
    public bool Activa { get; private set; }

    void Awake()
    {
        if (escombros != null) escombros.SetActive(false);
        if (obstaculo != null) { obstaculo.carving = true; obstaculo.enabled = false; }
    }

    public void Activar()
    {
        if (Activa) return;
        Activa = true;
        if (escombros != null) escombros.SetActive(true);
        if (obstaculo != null) obstaculo.enabled = true;
        if (fuego != null) fuego.Encender();
        foreach (SenalSalida s in senalesAfectadas) if (s != null) s.Estado = EstadoSenal.Bloqueada;
    }

    public void Desbloquear()
    {
        if (obstaculo != null) obstaculo.enabled = false;
        foreach (SenalSalida s in senalesAfectadas) if (s != null) s.Estado = EstadoSenal.Emergencia;
    }
}
