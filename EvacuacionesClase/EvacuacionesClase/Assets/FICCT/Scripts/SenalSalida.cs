using UnityEngine;

public enum EstadoSenal { Normal, Emergencia, Bloqueada }

public class SenalSalida : MonoBehaviour
{
    public Renderer placa;
    public EstadoSenal Estado = EstadoSenal.Normal;
    MaterialPropertyBlock bloque;
    bool tieneShaderGraph;
    static readonly int ID_ESTADO = Shader.PropertyToID("_Estado");
    static readonly int ID_EMISION = Shader.PropertyToID("_EmissionColor");
    static readonly int ID_BASE = Shader.PropertyToID("_BaseColor");

    void Start()
    {
        if (placa == null) placa = GetComponentInChildren<Renderer>();
        bloque = new MaterialPropertyBlock();
        tieneShaderGraph = placa != null && placa.sharedMaterial != null && placa.sharedMaterial.HasProperty(ID_ESTADO);
    }

    void Update()
    {
        if (placa == null) return;
        placa.GetPropertyBlock(bloque);
        if (tieneShaderGraph)
        {
            bloque.SetFloat(ID_ESTADO, (float)Estado);
        }
        else
        {
            Color c; float k = 1f;
            switch (Estado)
            {
                case EstadoSenal.Emergencia: c = new Color(0.1f, 1f, 0.3f); k = Mathf.PingPong(Time.time * 2f, 1f) > 0.5f ? 3f : 0.4f; break;
                case EstadoSenal.Bloqueada: c = new Color(1f, 0.1f, 0.05f); k = Mathf.PingPong(Time.time * 4f, 1f) > 0.5f ? 3f : 0.2f; break;
                default: c = new Color(0f, 0.6f, 0.2f); break;
            }
            bloque.SetColor(ID_BASE, Estado == EstadoSenal.Bloqueada ? new Color(0.6f, 0.05f, 0.05f) : new Color(0f, 0.55f, 0.2f));
            bloque.SetColor(ID_EMISION, c * k);
        }
        placa.SetPropertyBlock(bloque);
    }
}
