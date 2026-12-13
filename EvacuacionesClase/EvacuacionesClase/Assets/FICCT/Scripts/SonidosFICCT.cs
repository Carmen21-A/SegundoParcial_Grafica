using UnityEngine;

public static class SonidosFICCT
{
    static AudioClip extintor, vidrio;
    const int FREC = 44100;

    public static AudioClip Extintor()
    {
        if (extintor != null) return extintor;
        int n = FREC;
        float[] d = new float[n];
        System.Random r = new System.Random(7);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float ruido = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += (ruido - lp) * 0.55f;
            lp2 += (lp - lp2) * 0.04f;
            float shh = lp - lp2;
            float pulso = 0.85f + 0.15f * Mathf.Sin(i * 2f * Mathf.PI * 9f / FREC);
            d[i] = shh * 0.55f * pulso;
        }
        for (int i = 0; i < 400; i++) { float k = i / 400f; d[i] = d[i] * k + d[n - 400 + i] * (1f - k); }
        extintor = AudioClip.Create("Extintor_Chorro", n, 1, FREC, false);
        extintor.SetData(d, 0);
        return extintor;
    }

    public static AudioClip Vidrio()
    {
        if (vidrio != null) return vidrio;
        int n = (int)(FREC * 1.4f);
        float[] d = new float[n];
        System.Random r = new System.Random(11);
        float hp = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / FREC;
            float ruido = (float)(r.NextDouble() * 2.0 - 1.0);
            hp = 0.6f * (hp + ruido - prev); prev = ruido;
            float golpe = hp * Mathf.Exp(-t * 18f) * 1.1f;
            d[i] = golpe;
        }
        for (int k = 0; k < 38; k++)
        {
            float inicio = (float)(r.NextDouble() * r.NextDouble()) * 1.1f;
            float f = 2200f + (float)r.NextDouble() * 5200f;
            float amp = 0.12f + (float)r.NextDouble() * 0.25f;
            int i0 = (int)(inicio * FREC);
            for (int i = 0; i < (int)(0.18f * FREC) && i0 + i < n; i++)
            {
                float t = (float)i / FREC;
                d[i0 + i] += Mathf.Sin(2f * Mathf.PI * f * t) * amp * Mathf.Exp(-t * 30f);
            }
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        vidrio = AudioClip.Create("Vidrio_Roto", n, 1, FREC, false);
        vidrio.SetData(d, 0);
        return vidrio;
    }

    public static void TocarEn(AudioClip clip, Vector3 pos, float volumen = 1f)
    {
        if (clip == null) return;
        GameObject g = new GameObject("Sonido_" + clip.name);
        g.transform.position = pos;
        AudioSource a = g.AddComponent<AudioSource>();
        a.clip = clip;
        a.spatialBlend = 1f;
        a.rolloffMode = AudioRolloffMode.Logarithmic;
        a.minDistance = 2f;
        a.maxDistance = 30f;
        a.volume = volumen;
        a.Play();
        Object.Destroy(g, clip.length + 0.2f);
    }
}
