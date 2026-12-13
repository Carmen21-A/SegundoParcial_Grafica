using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GeneradorFICCT
{
    const float LARGO = 64f;
    const float ANCHO = 21.4f;
    const float ALTO_PISO = 3.6f;
    const int PISOS = 5;
    const float LOSA = 0.3f;
    const float MURO = 0.25f;
    const float MODULO = 4f;
    const float DESNIVEL = 0.25f;
    static float PASILLO_X0 => XB(41.0f);
    const float BANCAS_X = 8f;
    const float BANOS_Z0 = 0.4f; static float BANOS_ZM => ZB(9.9f);
    const float OFICINA_X0 = 6.3f, OFICINA_X1 = 10.77f;
    const float VACIO_X0 = 1.5f, VACIO_X1 = 6.3f, VACIO_Z0 = 2.6f, VACIO_Z1 = 13.2f;
    const float ASC_X0 = 18.8f, ASC_X1 = 23.6f, ASC_Z0 = 2.95f, ASC_Z1 = 6.62f;
    const float EXT_X = LARGO + 14f;
    const float SALIDA_X0 = 52f;
    static float PUERTA_INFO_Z => ANCHO - 1.6f;

    static readonly float[] XB_VIEJO = { 21.5f, 25.12f, 29.16f, 29.38f, 34.54f, 34.77f, 38.71f, 38.94f, 41.0f, 44.41f, 48f };
    static readonly float[] XB_NUEVO = { 21.5f, 25.12f, 30.12f, 30.35f, 41.35f, 41.58f, 48.58f, 48.81f, 55.31f, 58.51f, LARGO };
    static float XB(float x)
    {
        if (x <= XB_VIEJO[0]) return x;
        for (int i = 1; i < XB_VIEJO.Length; i++)
            if (x <= XB_VIEJO[i])
                return Mathf.Lerp(XB_NUEVO[i - 1], XB_NUEVO[i], (x - XB_VIEJO[i - 1]) / (XB_VIEJO[i] - XB_VIEJO[i - 1]));
        return XB_NUEVO[XB_NUEVO.Length - 1] + (x - XB_VIEJO[XB_VIEJO.Length - 1]);
    }
    const float ZB_CORTE = 5.2f;
    static float ZB(float z) { return z <= ZB_CORTE ? z : ZB_CORTE + (z - ZB_CORTE) * (ANCHO - ZB_CORTE) / (16f - ZB_CORTE); }
    static readonly float ESC_X0 = (1095f - 730f) * 48f / 1070f, ESC_X1 = 25.0f;
    static float ESC_Z0 => ANCHO - MURO - 2.5f - 4.0f;

    const float ESC2_X0 = 7.2f, ESC2_X1 = 16.2f;
    const float P1_FRENTE = 7.0f, P1_TOP_Z1 = 6.6f;
    const float CAR_X = 3.3f, CAR_Z = 10.7f, CAR_R = 1.3f;
    const float P1_CPD_X1 = 15.6f;
    static readonly bool[] PIZ_T = { true, false, false, false }, PIZ_B = { true, false, true, false };
    const float AUD_X1 = 16.2f;
    const float FRENTE_X1 = 16.2f;
    const float TECHO_X0 = 9.6f, TECHO_X1 = 12.0f;

    const string CARPETA = "Assets/FICCT";

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static System.Random azar;

    [MenuItem("FICCT/Generar Facultad")]
    public static void Generar()
    {
        Borrar(false);
        azar = new System.Random(12);
        CrearMateriales();
        CargarPrefabsIngeniero();

        GameObject raiz = new GameObject("FICCT");
        Undo.RegisterCreatedObjectUndo(raiz, "Generar FICCT");

        Transform estructura = Grupo("Estructura", raiz.transform);
        Transform fachadas = Grupo("Fachadas", raiz.transform);
        Transform techo = Grupo("Techo", raiz.transform);
        Transform exterior = Grupo("Exterior", raiz.transform);
        Transform vegetacion = Grupo("Vegetacion", raiz.transform);
        Transform mobiliario = Grupo("Mobiliario", raiz.transform);
        Transform senales = Grupo("Senales", raiz.transform);
        Transform puntos = Grupo("Puntos", raiz.transform);
        Transform limites = Grupo("Limites", raiz.transform);
        Transform interiores = Grupo("Interiores", raiz.transform);

        Losas(estructura);
        FachadaLargaFrente(fachadas);
        FachadaLargaFondo(fachadas);
        FachadaFrontal(fachadas);
        FachadaFinal(fachadas);
        Techos(techo);
        Exterior(exterior, vegetacion, mobiliario);
        Senales(senales);
        Puntos(puntos);
        Limites(limites);

        Transform[] pisos = new Transform[PISOS];
        for (int n = 0; n < PISOS; n++)
            pisos[n] = Grupo(n == 0 ? "Piso_1_PlantaBaja" : "Piso_" + (n + 1), interiores);
        PlantaBaja(pisos[0]);
        Piso1(pisos[1]);
        Piso2(pisos[2]);
        Piso3(pisos[3]);
        Piso4(pisos[4]);

        foreach (Transform t in new[] { exterior, vegetacion, mobiliario })
            t.position = new Vector3(0, -DESNIVEL, 0);
        foreach (string n in new[] { "PuntoEncuentro_Poste", "Senal_PuntoEncuentro" })
        {
            Transform t = senales.Find(n);
            if (t != null) t.position += Vector3.down * DESNIVEL;
        }
        Zocalo(estructura);

        AjustarEscenaExistente();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = raiz;
        if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        Debug.Log("FICCT generada con " + piezasIngeniero + " piezas de pared/piso del ingeniero (Pared_6m y Piso_6x6). Recuerda guardar la escena (Ctrl+S).");
    }

    [MenuItem("FICCT/Poner Jugador en la Entrada")]
    public static void PonerJugador()
    {
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador == null) { Debug.LogWarning("No se encontró el Jugador en la escena."); return; }
        Undo.RecordObject(jugador.transform, "Mover jugador");
        jugador.transform.position = new Vector3(-8, 0.05f - DESNIVEL, 8);
        jugador.transform.rotation = Quaternion.Euler(0, 90, 0);
        CentrarCamaraJugador(jugador);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Jugador puesto en la plaza de la entrada de la FICCT (cámara a la altura de los ojos).");
    }

    static void CentrarCamaraJugador(GameObject jugador)
    {
        Camera cam = jugador.GetComponentInChildren<Camera>(true);
        if (cam == null) return;
        Undo.RecordObject(cam.transform, "Centrar cámara");
        cam.transform.localPosition = new Vector3(0, 1.65f, 0);
        cam.transform.localRotation = Quaternion.identity;
        Undo.RecordObject(cam, "Cámara en perspectiva");
        cam.orthographic = false;
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 1000f;
        EditorUtility.SetDirty(cam);
    }

    [MenuItem("FICCT/Borrar Facultad")]
    public static void BorrarMenu() { Borrar(true); }

    static void Borrar(bool avisar)
    {
        GameObject viejo = GameObject.Find("FICCT");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        else if (avisar) Debug.Log("No hay facultad generada en la escena.");
    }

    static void Zocalo(Transform p)
    {
        Transform g = Grupo("Zocalo_y_Entrada", p);
        float y0 = -DESNIVEL - 0.05f;
        Caja("Zocalo_Edificio", g, new Vector3(-0.1f, y0, -0.45f), new Vector3(LARGO + 0.45f, -0.05f, ANCHO + 0.45f), M("Concreto"));
        Caja("Plataforma_Entrada", g, new Vector3(-3.2f, y0, -0.45f), new Vector3(-0.1f, 0, ANCHO + 0.45f), M("Ladrillo"));
        Superficie("Adoquin_Plataforma", g, -3.2f, -0.45f, -0.1f, ANCHO + 0.45f, 0.004f, M("Adoquin"), 1f);
        foreach (float[] zz in new[] { new[] { -0.45f, 6.3f }, new[] { 9.7f, ANCHO + 0.45f } })
        {
            Caja("Escalon", g, new Vector3(-3.6f, y0, zz[0]), new Vector3(-3.2f, -DESNIVEL / 2f, zz[1]), M("Ladrillo"));
            Superficie("Adoquin_Escalon", g, -3.6f, zz[0], -3.2f, zz[1], -DESNIVEL / 2f + 0.004f, M("Adoquin"), 1f);
        }
        Caja("Tapete_Entrada", g, new Vector3(-3.2f, 0, 6.3f), new Vector3(0, 0.02f, 9.7f), M("VerdeTapete"), false);
        Superficie("Tapete", g, -3.2f, 6.3f, 0, 9.7f, 0.024f, M("TapeteTex"), 0.5f);
        float largo = 3.0f, ang = Mathf.Atan2(DESNIVEL, largo) * Mathf.Rad2Deg;
        GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cube);
        r.name = "Rampa_Verde";
        r.transform.SetParent(g, false);
        r.transform.position = new Vector3(-3.2f - largo / 2f, -DESNIVEL / 2f - 0.04f, 8f);
        r.transform.rotation = Quaternion.Euler(0, 0, ang);
        r.transform.localScale = new Vector3(largo + 0.05f, 0.08f, 3.4f);
        r.GetComponent<MeshRenderer>().sharedMaterial = M("VerdeTapete");
        Estatico(r);
        Caja("Escalon_Patio", g, new Vector3(PASILLO_X0, y0, ANCHO + 0.3f), new Vector3(XB(43.75f) + 0.3f, -DESNIVEL / 2f, ANCHO + 1.1f), M("Concreto"));
    }

    static void Losas(Transform p)
    {
        Caja("Piso_PlantaBaja", p, new Vector3(0, -0.3f, 0), new Vector3(LARGO, 0, ANCHO), M("PisoInterior"));

        for (int n = 1; n <= PISOS; n++)
        {
            float y = n * ALTO_PISO;
            Material m = n == PISOS ? M("Azotea") : M("PisoInterior");
            List<Rect> huecos = new List<Rect>();
            if (n < PISOS) huecos.Add(Rect.MinMaxRect(ESC_X0, ESC_Z0, ESC_X1, ANCHO));
            if (n == PISOS) huecos.Add(Rect.MinMaxRect(ESC_X0, ESC_Z0, ESC_X1, ANCHO));
            if (n == 3) huecos.Add(Rect.MinMaxRect(CAR_X - CAR_R - 0.1f, CAR_Z - CAR_R - 0.1f, CAR_X + CAR_R + 0.1f, CAR_Z + CAR_R + 0.1f));
            LosaConHuecos(n == PISOS ? "Losa_Azotea" : "Losa_Piso" + (n + 1), p, y, m, huecos);

            Caja("Banda_Frente_" + n, p, new Vector3(0, y - LOSA, -0.35f), new Vector3(LARGO, y, 0), M("Blanco"));
            Caja("Banda_Fondo_" + n, p, new Vector3(0, y - LOSA, ANCHO), new Vector3(LARGO, y, ANCHO + 0.35f), M("Blanco"));
            Caja("Banda_Final_" + n, p, new Vector3(LARGO, y - LOSA, -0.35f), new Vector3(LARGO + 0.35f, y, ANCHO + 0.35f), M("Blanco"));
        }
    }

    static void LosaConHuecos(string n, Transform p, float y, Material m, List<Rect> huecos)
    {
        List<float> zs = new List<float> { 0, ANCHO };
        foreach (Rect h in huecos) { zs.Add(h.yMin); zs.Add(h.yMax); }
        zs.Sort();
        Transform g = Grupo(n, p);
        for (int i = 0; i < zs.Count - 1; i++)
        {
            float za = zs[i], zb = zs[i + 1];
            if (zb - za < 0.01f) continue;
            float zm = (za + zb) / 2f;
            List<Rect> enFranja = huecos.FindAll(hh => zm > hh.yMin && zm < hh.yMax);
            enFranja.Sort((u, v) => u.xMin.CompareTo(v.xMin));
            float x = 0;
            foreach (Rect h in enFranja)
            {
                if (h.xMin > x + 0.01f) Pieza(g, x, za, h.xMin, zb, y, m);
                x = Mathf.Max(x, h.xMax);
            }
            if (LARGO > x + 0.01f) Pieza(g, x, za, LARGO, zb, y, m);
        }
    }

    static void Pieza(Transform g, float x0, float z0, float x1, float z1, float y, Material m)
    {
        Caja("Losa", g, new Vector3(x0, y - LOSA, z0), new Vector3(x1, y, z1), m);
        if (m == M("PisoInterior")) Superficie("Baldosa", g, x0, z0, x1, z1, y + 0.004f, M("Baldosa"), 0.6f);
    }

    static void FachadaLargaFrente(Transform p)
    {
        int modulos = Mathf.RoundToInt(LARGO / MODULO);
        for (int i = 0; i <= modulos; i++)
        {
            float x = i * MODULO;
            Caja("Columna_Frente_" + i, p, new Vector3(x - 0.2f, 0, -0.4f), new Vector3(x + 0.2f, PISOS * ALTO_PISO, 0.05f), M("Blanco"));
        }
        for (int n = 1; n < PISOS; n++)
            for (int i = 0; i < modulos; i++)
            {
                float a0 = Mathf.Max(i * MODULO, MURO), a1 = Mathf.Min((i + 1) * MODULO, LARGO - MURO);
                if (n == 1 && i < 2) continue;
                Ventanal("Ventana_Frente_P" + (n + 1) + "_" + i, p, true, a0, a1, 0, MURO, n * ALTO_PISO);
            }
        Caja("Columna_Bancas_1", p, new Vector3(BANCAS_X - 0.25f, 0, 5.6f), new Vector3(BANCAS_X + 0.25f, ALTO_PISO, 6.1f), M("Blanco"));    }

    static void FachadaLargaFondo(Transform p)
    {
        int modulos = Mathf.RoundToInt(LARGO / MODULO);
        for (int i = 0; i <= modulos; i++)
        {
            float x = i * MODULO;
            Caja("Columna_Fondo_" + i, p, new Vector3(x - 0.2f, 0, ANCHO - 0.05f), new Vector3(x + 0.2f, PISOS * ALTO_PISO, ANCHO + 0.4f), M("Blanco"));
        }
        for (int n = 0; n < PISOS; n++)
        {
            float b = n * ALTO_PISO;
            for (int i = 0; i < modulos; i++)
            {
                float a0 = i * MODULO, a1 = (i + 1) * MODULO;
                if (n == 0 && a1 > SALIDA_X0 + 0.01f) continue;
                if (n == 0 && i < 2) continue;
                if (n == 1 && i < 2) continue;
                Ventanal("Ventana_Fondo_P" + (n + 1) + "_" + i, p, true, Mathf.Max(a0, MURO), Mathf.Min(a1, LARGO - MURO), ANCHO - MURO, ANCHO, b);
            }
        }
        Caja("Muro_Mural_Fondo", p, new Vector3(MURO, 0, ANCHO - MURO), new Vector3(2 * MODULO, ALTO_PISO - LOSA, ANCHO), M("Blanco"));
        MuralComputadora(p, new Vector3(3.6f, 1.7f, ANCHO - MURO), 0);
        Banca(p, new Vector3(3.6f, 0, ANCHO - MURO - 0.65f), 0, 3.6f);
        MuroPuerta("Salida_Patio", p, true, SALIDA_X0, LARGO - MURO, ANCHO - MURO, ANCHO, 0, PASILLO_X0 + 0.3f, XB(43.75f), 2.7f, M("Blanco"));
        Caja("Cortina_Metalica", p, new Vector3(PASILLO_X0 + 0.25f, 2.25f, ANCHO - 0.5f), new Vector3(XB(43.75f) + 0.05f, 2.75f, ANCHO - MURO), M("GrisMedio"), false);
        for (float yy = 2.28f; yy < 2.72f; yy += 0.07f)
            Caja("Cortina_Lama", p, new Vector3(PASILLO_X0 + 0.25f, yy, ANCHO - 0.52f), new Vector3(XB(43.75f) + 0.05f, yy + 0.03f, ANCHO - 0.5f), M("Metal"), false);
    }

    static void FachadaFrontal(Transform p)
    {
        float alto = PISOS * ALTO_PISO;
        for (int n = 2; n < PISOS; n++)
        {
            float b = n * ALTO_PISO;
            Ventanal("Ventana_Frontal_Izq_P" + (n + 1), p, false, MURO, 6.3f, 0, MURO, b);
            Ventanal("Ventana_Frontal_Der_P" + (n + 1), p, false, 9.7f, 15.5f, 0, MURO, b);
            Ventanal("Ventana_Frontal_Der2_P" + (n + 1), p, false, 15.5f, ANCHO - MURO, 0, MURO, b);
            Celosia("Celosia_P" + (n + 1), p, b);
        }
        Caja("Muro_Mural_Galeria", p, new Vector3(0.2f, 0, 0), new Vector3(3.4f, ALTO_PISO - LOSA, 0.3f), M("Blanco"));
        MuralHackea(p, new Vector3(1.8f, 1.7f, 0.3f), 180);
        Caja("Terraza", p, new Vector3(-3.2f, ALTO_PISO - LOSA, -0.45f), new Vector3(0, ALTO_PISO, ANCHO + 0.45f), M("PisoInterior"));
        Superficie("Baldosa_Terraza", p, -3.2f, -0.45f, 0, ANCHO + 0.45f, ALTO_PISO + 0.004f, M("Baldosa"), 0.6f);
        Baranda("Baranda_Terraza", p, new Vector3(-3.1f, ALTO_PISO, -0.4f), new Vector3(-3.1f, ALTO_PISO, ANCHO + 0.4f));
        Baranda("Baranda_Terraza_a", p, new Vector3(-3.1f, ALTO_PISO, -0.4f), new Vector3(-0.8f, ALTO_PISO, -0.4f));
        Baranda("Baranda_Terraza_b", p, new Vector3(-3.1f, ALTO_PISO, ANCHO + 0.4f), new Vector3(-0.8f, ALTO_PISO, ANCHO + 0.4f));
        Caja("Techo_Terraza", p, new Vector3(-3.2f, 2 * ALTO_PISO - LOSA, -0.45f), new Vector3(0, 2 * ALTO_PISO, ANCHO + 0.45f), M("Blanco"));

        Caja("Marco_Izq", p, new Vector3(-0.8f, 0, -0.6f), new Vector3(0.4f, alto + 0.8f, 0.3f), M("GrisOscuro"));
        Caja("Marco_Der", p, new Vector3(-0.8f, 0, ANCHO - 0.3f), new Vector3(0.4f, alto + 0.8f, ANCHO + 0.6f), M("GrisOscuro"));
        Caja("Marco_Sup", p, new Vector3(-0.8f, alto, -0.6f), new Vector3(0.4f, alto + 0.8f, ANCHO + 0.6f), M("GrisOscuro"));
        Caja("Parapeto_Bloque_Frente_a", p, new Vector3(0.4f, alto, -0.6f), new Vector3(12f, alto + 0.8f, 0), M("GrisOscuro"));
        Caja("Parapeto_Bloque_Frente_b", p, new Vector3(0.4f, alto, ANCHO), new Vector3(12f, alto + 0.8f, ANCHO + 0.6f), M("GrisOscuro"));

        foreach (float[] zz in new[] { new[] { -0.45f, 0.15f }, new[] { 5.6f, 6.2f }, new[] { 9.8f, 10.4f }, new[] { ANCHO - 0.15f, ANCHO + 0.45f } })
            Caja("Pilar_Entrada", p, new Vector3(-3.2f, 0, zz[0]), new Vector3(-2.6f, 2 * ALTO_PISO, zz[1]), M("GrisOscuro"));
    }

    static void MuralComputadora(Transform p, Vector3 centro, float yaw)
    {
        GameObject g = Colgante("Mural_Computadora", p, centro, yaw);
        CajaLocal("Fondo", g.transform, new Vector3(0, 0, -0.01f), new Vector3(5.2f, 3.0f, 0.02f), M("Negro"), false);
        System.Random r = new System.Random(9);
        for (int k = 0; k < 30; k++)
        {
            float x = -2.4f + (float)r.NextDouble() * 4.8f, yy = -1.1f + (float)r.NextDouble() * 2.3f;
            bool hor = r.Next(2) == 0;
            CajaLocal("Circuito", g.transform, new Vector3(x, yy, -0.022f), hor ? new Vector3(0.4f + (float)r.NextDouble(), 0.03f, 0.005f) : new Vector3(0.03f, 0.3f + (float)r.NextDouble() * 0.8f, 0.005f), M("LedVerde"), false);
        }
        CajaLocal("Cabeza", g.transform, new Vector3(-1.1f, 0.75f, -0.025f), new Vector3(0.4f, 0.48f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Pelo", g.transform, new Vector3(-1.1f, 0.98f, -0.026f), new Vector3(0.42f, 0.12f, 0.005f), M("GrisMedio"), false);
        CajaLocal("Cuerpo", g.transform, new Vector3(-1.1f, 0.0f, -0.025f), new Vector3(0.8f, 1.0f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Corbata", g.transform, new Vector3(-1.1f, 0.15f, -0.027f), new Vector3(0.08f, 0.5f, 0.005f), M("Negro"), false);
        CajaLocal("Brazo", g.transform, new Vector3(-0.5f, -0.25f, -0.026f), new Vector3(0.8f, 0.14f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Monitor", g.transform, new Vector3(0.5f, 0.15f, -0.025f), new Vector3(0.9f, 0.62f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Mesa", g.transform, new Vector3(0.1f, -0.45f, -0.025f), new Vector3(2.6f, 0.4f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Franja", g.transform, new Vector3(0, -1.3f, -0.024f), new Vector3(5.2f, 0.4f, 0.005f), M("PlasticoBlanco"), false);
        TextoLocal(g.transform, "¿PUEDEN PENSAR LAS MÁQUINAS?", new Vector3(0, -1.22f, -0.03f), 1.5f, Color.black);
        TextoLocal(g.transform, "CUANDO LA LÓGICA SE VUELVE ARTE", new Vector3(0, -1.4f, -0.03f), 1.1f, Color.black);
    }

    static void MuralHackea(Transform p, Vector3 centro, float yaw)
    {
        GameObject g = Colgante("Mural_Hackea", p, centro, yaw);
        CajaLocal("Fondo", g.transform, new Vector3(0, 0, -0.01f), new Vector3(2.9f, 3.0f, 0.02f), M("MuralAzul"), false);
        System.Random r = new System.Random(4);
        for (int k = 0; k < 20; k++)
        {
            float x = -1.3f + (float)r.NextDouble() * 2.6f, yy = -1.0f + (float)r.NextDouble() * 2.2f;
            bool hor = r.Next(2) == 0;
            CajaLocal("Circuito", g.transform, new Vector3(x, yy, -0.022f), hor ? new Vector3(0.3f + (float)r.NextDouble() * 0.6f, 0.025f, 0.005f) : new Vector3(0.025f, 0.3f + (float)r.NextDouble() * 0.6f, 0.005f), M("LedAzul"), false);
        }
        for (int k = 0; k < 7; k++)
            CajaLocal("Cubo", g.transform, new Vector3(-0.9f + (k % 3) * 0.22f, 0.9f - (k / 3) * 0.22f, -0.024f), new Vector3(0.18f, 0.18f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Capucha", g.transform, new Vector3(0.25f, 0.25f, -0.023f), new Vector3(1.2f, 1.6f, 0.005f), M("Negro"), false);
        CajaLocal("Cara", g.transform, new Vector3(0.25f, 0.3f, -0.026f), new Vector3(0.6f, 0.85f, 0.005f), M("PlasticoBlanco"), false);
        CajaLocal("Ojo_1", g.transform, new Vector3(0.12f, 0.45f, -0.028f), new Vector3(0.14f, 0.05f, 0.005f), M("Negro"), false);
        CajaLocal("Ojo_2", g.transform, new Vector3(0.38f, 0.45f, -0.028f), new Vector3(0.14f, 0.05f, 0.005f), M("Negro"), false);
        CajaLocal("Bigote", g.transform, new Vector3(0.25f, 0.18f, -0.028f), new Vector3(0.36f, 0.05f, 0.005f), M("Negro"), false);
        CajaLocal("Barba", g.transform, new Vector3(0.25f, 0.0f, -0.028f), new Vector3(0.06f, 0.18f, 0.005f), M("Negro"), false);
        CajaLocal("Franja", g.transform, new Vector3(0, -1.32f, -0.024f), new Vector3(2.9f, 0.36f, 0.005f), M("PlasticoBlanco"), false);
        TextoLocal(g.transform, "HACKEA TUS SUEÑOS", new Vector3(0, -1.32f, -0.03f), 1.7f, Color.black);
    }

    static void FachadaFinal(Transform p)
    {
        List<float> zc = new List<float>();
        for (float zz = 0; zz < ANCHO - 1f; zz += 4f) zc.Add(zz);
        zc.Add(ANCHO);
        for (int k = 0; k < zc.Count; k++)
        {
            float z = zc[k];
            Caja("Columna_Final_" + k, p, new Vector3(LARGO - 0.05f, 0, z - 0.2f), new Vector3(LARGO + 0.4f, PISOS * ALTO_PISO, z + 0.2f), M("Blanco"));
        }
        for (int n = 1; n < PISOS; n++)
        {
            float b = n * ALTO_PISO;
            Caja("Muro_Final_P" + (n + 1) + "_a", p, new Vector3(LARGO - MURO, b, MURO), new Vector3(LARGO, b + ALTO_PISO - LOSA, 9.6f), M("Blanco"));
            Caja("Muro_Final_P" + (n + 1) + "_b", p, new Vector3(LARGO - MURO, b, 12.0f), new Vector3(LARGO, b + ALTO_PISO - LOSA, ANCHO - MURO), M("Blanco"));
            Ventanal("Ventana_Chica_P" + (n + 1), p, false, 9.6f, 12.0f, LARGO - MURO, LARGO, b);
        }
        Caja("Muro_Final_PB", p, new Vector3(LARGO - MURO, 0, MURO), new Vector3(LARGO, ALTO_PISO - LOSA, ANCHO - MURO), M("Blanco"));
    }

    static void Techos(Transform p)
    {
        float y = PISOS * ALTO_PISO;
        Caja("Parapeto_Frente", p, new Vector3(12f, y, -0.35f), new Vector3(LARGO, y + 0.6f, 0), M("Blanco"));
        Caja("Parapeto_Fondo", p, new Vector3(12f, y, ANCHO), new Vector3(LARGO, y + 0.6f, ANCHO + 0.35f), M("Blanco"));
        Caja("Parapeto_Final", p, new Vector3(LARGO, y, -0.35f), new Vector3(LARGO + 0.35f, y + 0.6f, ANCHO + 0.35f), M("Blanco"));

        Malla("Techo_CuatroAguas_Frente", p, TechoCuatroAguas(0.4f, 12.4f, -0.3f, ANCHO + 0.3f, y + 0.1f, 2.4f), M("Calamina"));
        Malla("Techo_DosAguas_Bloque", p, TechoDosAguas(21f, LARGO - 0.4f, 0.6f, ANCHO - 0.6f, y + 0.1f, 1.8f), M("Calamina"));

        Caja("Caja_Maquinas_1", p, new Vector3(13f, y, 2f), new Vector3(17.5f, y + 2.4f, 8f), M("GrisOscuro"));
        Caja("Caja_Maquinas_2", p, new Vector3(18f, y, 10f), new Vector3(19.8f, y + 1.4f, 12.5f), M("GrisMedio"));
    }

    static void Exterior(Transform ext, Transform veg, Transform mob)
    {
        Caja("Pasto_Base", ext, new Vector3(-14, -0.32f, -14), new Vector3(EXT_X, -0.02f, 82), M("Cesped"));
        Caja("Calle", ext, new Vector3(-14, -0.4f, -26), new Vector3(EXT_X, -0.1f, -14), M("Asfalto"));
        Caja("Cordon", ext, new Vector3(-14, -0.1f, -14.25f), new Vector3(EXT_X, 0.08f, -14), M("Amarillo"));
        for (float x = -12; x < EXT_X - 2; x += 5)
            Caja("Linea_Calle", ext, new Vector3(x, -0.1f, -20.1f), new Vector3(x + 2.5f, -0.088f, -19.9f), M("LineaBlanca"), false);

        Material lad = M("Ladrillo");
        Caja("Piso_Estacionamiento", ext, new Vector3(-14, -0.05f, -14), new Vector3(EXT_X, 0, 0), lad);
        Caja("Piso_PlazaEntrada", ext, new Vector3(-14, -0.05f, 0), new Vector3(0, 0, ANCHO), lad);
        Caja("Piso_LadoFinal", ext, new Vector3(LARGO, -0.05f, 0), new Vector3(EXT_X, 0, ANCHO), lad);
        Caja("Piso_Patio", ext, new Vector3(-14, -0.05f, ANCHO), new Vector3(EXT_X, 0, 44), lad);
        Caja("Camino_Cancha", ext, new Vector3(22, -0.05f, 44), new Vector3(26, 0, 50), lad);

        for (float x = 2; x <= 46; x += 2.8f)
            Caja("Linea_Parqueo", ext, new Vector3(x - 0.05f, 0, -5.5f), new Vector3(x + 0.05f, 0.012f, -0.8f), M("Amarillo"), false);

        Superficie("Adoquin_Estac", ext, -14, -14, EXT_X, 0, 0.004f, M("Adoquin"), 1f);
        Superficie("Adoquin_Plaza", ext, -14, 0, 0, ANCHO, 0.004f, M("Adoquin"), 1f);
        Superficie("Adoquin_Final", ext, LARGO, 0, EXT_X, ANCHO, 0.004f, M("Adoquin"), 1f);
        Superficie("Adoquin_Patio", ext, -14, ANCHO, EXT_X, 44, 0.004f, M("Adoquin"), 1f);
        Superficie("Adoquin_Camino", ext, 22, 44, 26, 50, 0.004f, M("Adoquin"), 1f);

        Estacionamiento(ext);

        Caja("PuntoEncuentro_Zona", ext, new Vector3(28, 0, 28), new Vector3(40, 0.02f, 38), M("PuntoEncuentro"), false);

        Cancha(ext);

        Jardinera(veg, -8f, 2.5f, 6f, 3.5f); Arbol(veg, new Vector3(-9.5f, 0.3f, 2.5f)); Arbol(veg, new Vector3(-6.5f, 0.3f, 2.5f));
        Jardinera(veg, -8f, 13.5f, 6f, 3.5f); Arbol(veg, new Vector3(-9.5f, 0.3f, 13.5f)); Arbol(veg, new Vector3(-6.5f, 0.3f, 13.5f));
        Jardinera(veg, 2f, 30f, 7f, 3f); Arbol(veg, new Vector3(0.5f, 0.3f, 30f)); Arbol(veg, new Vector3(3.5f, 0.3f, 30f));
        Jardinera(veg, 50f, 30f, 7f, 3f); Arbol(veg, new Vector3(48.5f, 0.3f, 30f)); Arbol(veg, new Vector3(51.5f, 0.3f, 30f));
        Jardinera(veg, -8f, 37f, 5f, 5f); Arbol(veg, new Vector3(-8f, 0.3f, 37f));
        Jardinera(veg, 56f, 38f, 5f, 5f); Arbol(veg, new Vector3(56f, 0.3f, 38f));

        float[] fila = { -10, -3, 4, 11, 18, 30, 37, 44, 51, 58, 65, 71 };
        foreach (float x in fila) Arbol(veg, new Vector3(x, 0, 46.2f));
        float[] calle = { 52, 58 };
        foreach (float x in calle) Arbol(veg, new Vector3(x, 0, -13f));

        Banca(mob, new Vector3(2, 0, 27.8f), 0, 3f); Banca(mob, new Vector3(2, 0, 32.2f), 180, 3f);
        Banca(mob, new Vector3(50, 0, 27.8f), 0, 3f); Banca(mob, new Vector3(50, 0, 32.2f), 180, 3f);
        foreach (float x in new float[] { 4, 10, 34 })
            BancaConcreto(mob, new Vector3(x, 0, ANCHO + 1.5f), 0, 2.4f);
        Basurero(mob, new Vector3(8, 0, 27)); Basurero(mob, new Vector3(44, 0, 27)); Basurero(mob, new Vector3(31, 0, ANCHO + 3f));
        foreach (float x in new float[] { -10, -4, 12, 18, 44, 56 })
            BancaConcreto(mob, new Vector3(x, 0, 42.6f), 0, 2.2f);
        BancaConcreto(mob, new Vector3(30, 0, 26.4f), 0, 2.4f);
        BancaConcreto(mob, new Vector3(38, 0, 26.4f), 0, 2.4f);

        Toldo(mob, new Vector3(8, 0, 37.5f), 4f);
        Toldo(mob, new Vector3(16, 0, 35f), 4f);
        Toldo(mob, new Vector3(48, 0, 37f), 4f);
        Palmera(veg, new Vector3(-2, 0, 33));
        Palmera(veg, new Vector3(22, 0, 39));
        Palmera(veg, new Vector3(44, 0, 33));

        Vector3[] postes = { new Vector3(-6, 0, 24), new Vector3(10, 0, 42.5f), new Vector3(26, 0, 25), new Vector3(42, 0, 42.5f), new Vector3(58, 0, 24), new Vector3(-12, 0, -2), new Vector3(20, 0, -7), new Vector3(52, 0, -7), new Vector3(0, 0, 42.5f), new Vector3(52, 0, 42.5f) };
        foreach (Vector3 v in postes) Poste(mob, v);
    }

    static void Cancha(Transform p)
    {
        Transform c = Grupo("Cancha", p);
        Caja("Cancha_Piso", c, new Vector3(6, -0.05f, 50), new Vector3(42, 0, 76), M("CanchaSintetica"));
        Material lb = M("LineaBlanca");
        Linea(c, 7, 51, 41, 51); Linea(c, 7, 75, 41, 75); Linea(c, 7, 51, 7, 75); Linea(c, 41, 51, 41, 75);
        Linea(c, 7, 63, 41, 63);
        Linea(c, 18, 55, 30, 55); Linea(c, 18, 51, 18, 55); Linea(c, 30, 51, 30, 55);
        Linea(c, 18, 71, 30, 71); Linea(c, 18, 71, 18, 75); Linea(c, 30, 71, 30, 75);
        int seg = 32; float r = 3f;
        for (int k = 0; k < seg; k++)
        {
            float t = (k + 0.5f) / seg * Mathf.PI * 2f;
            GameObject s = CajaLocal("Circulo", c, new Vector3(24 + Mathf.Cos(t) * r, 0.006f, 63 + Mathf.Sin(t) * r), new Vector3(2 * Mathf.PI * r / seg + 0.02f, 0.012f, 0.1f), lb, false);
            s.transform.rotation = Quaternion.Euler(0, -(t * Mathf.Rad2Deg + 90f), 0);
        }
        foreach (float z in new float[] { 51f, 75f })
        {
            Caja("Arco_Poste", c, new Vector3(22.4f, 0, z - 0.06f), new Vector3(22.52f, 2f, z + 0.06f), lb);
            Caja("Arco_Poste", c, new Vector3(25.48f, 0, z - 0.06f), new Vector3(25.6f, 2f, z + 0.06f), lb);
            Caja("Arco_Travesano", c, new Vector3(22.4f, 1.94f, z - 0.06f), new Vector3(25.6f, 2.06f, z + 0.06f), lb);
        }
        Cerca(c, new Vector3(5, 0, 49), new Vector3(22, 0, 49));
        Cerca(c, new Vector3(26, 0, 49), new Vector3(43, 0, 49));
        Cerca(c, new Vector3(5, 0, 77), new Vector3(43, 0, 77));
        Cerca(c, new Vector3(5, 0, 49), new Vector3(5, 0, 77));
        Cerca(c, new Vector3(43, 0, 49), new Vector3(43, 0, 77));
    }

    static float SX(float sx) { return XB((1095f - sx) * 48f / 1070f); }
    static float SZ(float sy) { return ZB((sy - 25f) * 16f / 510f); }

    enum Estilo { Muro, Gris, Rejas, Esmerilado, Vidrio }
    const bool LETREROS = false;

    struct Puerta
    {
        public char lado;
        public float pos;
        public float ancho;
        public bool ventanilla;
        public bool blindex;
    }
    static Puerta P(char lado, float pos = 0.5f, float ancho = 1.0f, bool ventanilla = false, bool blindex = false)
    {
        return new Puerta { lado = lado, pos = pos, ancho = ancho, ventanilla = ventanilla, blindex = blindex };
    }

    static void PlantaBaja(Transform p)
    {
        Superficie("Baldosa_PB", p, 0, 0, LARGO, ANCHO, 0.004f, M("Baldosa"), 0.6f);

        Transform salas = Grupo("Salas", p);
        Transform bh = Sala(salas, "Bano_Hombres", "BAÑO HOMBRES", SX(105), LARGO - MURO, BANOS_Z0, BANOS_ZM, 0, Estilo.Muro, Estilo.Muro, P('W', BANOS_ZM - 0.9f, 0.9f));
        Transform bm = Sala(salas, "Bano_Mujeres", "BAÑO MUJERES", SX(105), LARGO - MURO, BANOS_ZM, ANCHO - MURO, 0, Estilo.Muro, Estilo.Muro, P('W', BANOS_ZM + 0.9f, 0.9f));
        Transform kio = Sala(salas, "Kiosco", "KIOSCO", SX(227), PASILLO_X0, SZ(190), SZ(260), 0, Estilo.Muro, Estilo.Muro, P('S', PASILLO_X0 - 0.95f, 1.5f, false, true));
        Transform des = Sala(salas, "Sala_Descanso_Info", "SALA DESCANSO INFO", SX(227), PASILLO_X0, SZ(265), ANCHO - MURO, 0, Estilo.Esmerilado, Estilo.Muro, P('E', 0.45f), P('W', PUERTA_INFO_Z));
        Transform red = Sala(salas, "CI_Redes", "C.I. DE REDES", SX(320), SX(232), SZ(190), SZ(345), 0, Estilo.Muro, Estilo.Muro, P('S'));
        Transform inf = Sala(salas, "CI_Informatica", "C.I. DE INFORMÁTICA", SX(320), SX(232), SZ(350), ANCHO - MURO, 0, Estilo.Muro, Estilo.Muro, P('E', PUERTA_INFO_Z));
        Transform bib = Sala(salas, "Biblioteca", "BIBLIOTECA", SX(440), SX(325), SZ(190), ANCHO - MURO, 0, Estilo.Muro, Estilo.Muro, P('S', 0.5f, 1.6f));
        Transform caj = Sala(salas, "Cajas", "CAJAS DE LA FACULTAD", SX(535), SX(445), SZ(190), SZ(345), 0, Estilo.Muro, Estilo.Muro, P('W', ZB(8.65f), 2.5f, true), P('W', ZB(5.78f), 0.9f));
        Transform sis = Sala(salas, "CI_Sistemas", "C.I. DE SISTEMAS", SX(535), SX(445), SZ(350), ANCHO - MURO, 0, Estilo.Esmerilado, Estilo.Muro, P('W', (SZ(350) + ESC_Z0) / 2f, 1.0f, false, true));
        Transform gua = GuardiaBajoEscalera(salas);
        Transform pro = Sala(salas, "Sala_Profesores", "SALA DE DOCENTES", OFICINA_X1, SX(735), SZ(365), ANCHO - MURO, 0, Estilo.Muro, Estilo.Muro, P('E', (SZ(365) + ESC_Z0) / 2f, 1.0f));
        Transform ofi = Sala(salas, "Oficina", "OFICINA", OFICINA_X0, OFICINA_X1, SZ(365), ANCHO - MURO, 0, Estilo.Muro, Estilo.Muro, P('S'));

        EscaleraHall(p);
        Ascensores(p);

        MueblesBanos(bh, bm);
        MueblesKiosco(kio);
        MueblesDescanso(des);
        MueblesRedes(red);
        MueblesInformatica(inf);
        MueblesBiblioteca(bib);
        MueblesCajas(caj);
        MueblesSistemas(sis);
        MueblesGuardia(gua);
        MueblesProfesores(pro);
        MueblesOficina(ofi);
        HallYGaleria(Grupo("Hall_y_Galeria", p));
    }

    static void EscaleraHall(Transform p)
    {
        Transform g = Grupo("Escalera_Hall", p);
        const float T = 0.12f;
        float x0 = ESC_X0 + T, x1 = ESC_X1 - T, xm = (x0 + x1) / 2f;
        const int PELDANOS = 10;
        const float HUELLA = 0.25f;
        float sube = ALTO_PISO / 2f / PELDANOS;
        float fin = ESC_Z0 + PELDANOS * HUELLA;
        float alto = PISOS * ALTO_PISO - LOSA;

        Caja("Zona_Escalera", g, new Vector3(ESC_X0, 0, SZ(365)), new Vector3(ESC_X1, 0.008f, ANCHO - MURO), M("GrisMedio"), false);
        Caja("Muro_Escalera_Oeste", g, new Vector3(ESC_X0, 0, ESC_Z0), new Vector3(x0, alto, ANCHO - MURO), M("MuroInterior"));
        Caja("Muro_Escalera_Este", g, new Vector3(x1, 0, ESC_Z0), new Vector3(ESC_X1, alto, ANCHO - MURO), M("MuroInterior"));
        Caja("Divisor", g, new Vector3(xm - 0.06f, 0, ESC_Z0), new Vector3(xm + 0.06f, alto, fin), M("MuroInterior"));

        for (int n = 0; n < PISOS; n++)
        {
            float y = n * ALTO_PISO;
            Transform t = Grupo(n == PISOS - 1 ? "Tramos_Al_Techo" : "Tramos_P" + (n + 1), g);
            for (int i = 0; i < PELDANOS; i++)
            {
                float top = y + sube * (i + 1);
                Caja("Peldano_A", t, new Vector3(x0, top - 0.3f, ESC_Z0 + HUELLA * i), new Vector3(xm - 0.06f, top, ESC_Z0 + HUELLA * (i + 1)), M("Concreto"));
                float top2 = y + ALTO_PISO / 2f + sube * (i + 1);
                Caja("Peldano_B", t, new Vector3(xm + 0.06f, top2 - 0.3f, fin - HUELLA * (i + 1)), new Vector3(x1, top2, fin - HUELLA * i), M("Concreto"));
            }
            Caja("Descanso", t, new Vector3(x0, y + ALTO_PISO / 2f - 0.3f, fin), new Vector3(x1, y + ALTO_PISO / 2f, ANCHO - MURO), M("Concreto"));
            if (n == 1)
            {
                Ropero(t, x0 + 1.4f, ANCHO - MURO, y + ALTO_PISO / 2f);
                Ropero(t, x1 - 1.4f, ANCHO - MURO, y + ALTO_PISO / 2f);
            }
            if (n == 2)
                for (float rx = x0 + 0.55f; rx + 0.5f < x1 - 0.05f; rx += 0.97f)
                    Ropero(t, rx + 0.475f, ANCHO - MURO, y + ALTO_PISO / 2f);
            Pasamanos(t, new Vector3(x0 + 0.06f, y + 0.9f, ESC_Z0), new Vector3(x0 + 0.06f, y + ALTO_PISO / 2f + 0.9f, fin));
            Pasamanos(t, new Vector3(x1 - 0.06f, y + ALTO_PISO / 2f + 0.9f, fin), new Vector3(x1 - 0.06f, y + ALTO_PISO + 0.9f, ESC_Z0));
        }
        for (int n = 0; n < PISOS; n++)
        {
            float y = n * ALTO_PISO;
            GabineteIncendio(g, new Vector3(x0, y + 1.3f, ESC_Z0 + 0.65f), -90);
            Caja("Tubo_Rojo_Gabinete", g, new Vector3(x0, y, ESC_Z0 + 0.1f), new Vector3(x0 + 0.1f, y + ALTO_PISO - LOSA, ESC_Z0 + 0.2f), M("RojoTubo"), false);
        }
        for (int n = 0; n < PISOS; n++)
        {
            float y = n * ALTO_PISO;
            if (n > 0)
            {
                float lx = ESC_X1 + 0.55f;
                Caja("Letrero_Piso", g, new Vector3(lx - 0.22f, y + 1.85f, ESC_Z0 - 0.03f), new Vector3(lx + 0.22f, y + 2.25f, ESC_Z0 - 0.005f), M("PlasticoBlanco"), false);
                Texto("Texto_Piso", g, "PISO\n" + n, new Vector3(lx, y + 2.05f, ESC_Z0 - 0.035f), 0, 1.2f, Color.black);
            }
            float yd = y + ALTO_PISO / 2f, xv = x1 - 0.7f;
            Caja("Ventanita_Patio_Marco", g, new Vector3(xv - 0.3f, yd + 0.2f, ANCHO - MURO - 0.04f), new Vector3(xv + 0.3f, yd + 2.6f, ANCHO - MURO - 0.01f), M("Metal"), false);
            Caja("Ventanita_Patio", g, new Vector3(xv - 0.25f, yd + 0.25f, ANCHO - MURO - 0.05f), new Vector3(xv + 0.25f, yd + 2.55f, ANCHO - MURO - 0.04f), M("Vidrio"), false);
        }
        float yr = PISOS * ALTO_PISO, cz0 = ESC_Z0 - 1.4f, hc = yr + 2.7f;
        Caja("Caseta_Oeste", g, new Vector3(ESC_X0, yr, cz0), new Vector3(ESC_X0 + 0.15f, hc, ANCHO), M("Blanco"));
        Caja("Caseta_Este", g, new Vector3(ESC_X1 - 0.15f, yr, cz0), new Vector3(ESC_X1, hc, ANCHO), M("Blanco"));
        Caja("Caseta_Fondo", g, new Vector3(ESC_X0, yr, ANCHO - 0.15f), new Vector3(ESC_X1, hc, ANCHO), M("Blanco"));
        float pxc = x1 - 1.0f;
        Caja("Caseta_Frente_a", g, new Vector3(ESC_X0, yr, cz0), new Vector3(pxc - 0.5f, hc, cz0 + 0.15f), M("Blanco"));
        Caja("Caseta_Frente_b", g, new Vector3(pxc + 0.5f, yr, cz0), new Vector3(ESC_X1, hc, cz0 + 0.15f), M("Blanco"));
        Caja("Caseta_Frente_c", g, new Vector3(pxc - 0.5f, yr + 2.1f, cz0), new Vector3(pxc + 0.5f, hc, cz0 + 0.15f), M("Blanco"));
        Caja("Puerta_Techo_Cerrada", g, new Vector3(pxc - 0.48f, yr, cz0 + 0.03f), new Vector3(pxc + 0.48f, yr + 2.08f, cz0 + 0.12f), M("Madera"));
        Caja("Manija_Puerta_Techo", g, new Vector3(pxc + 0.3f, yr + 1.0f, cz0 + 0.12f), new Vector3(pxc + 0.38f, yr + 1.05f, cz0 + 0.17f), M("Metal"), false);
        Caja("Caseta_Techo", g, new Vector3(ESC_X0 - 0.1f, hc, cz0 - 0.1f), new Vector3(ESC_X1 + 0.1f, hc + 0.15f, ANCHO + 0.1f), M("GrisOscuro"));
        Caja("Muros_Escalera_Caseta_O", g, new Vector3(ESC_X0, alto, ESC_Z0), new Vector3(x0, yr, ANCHO - MURO), M("MuroInterior"));
        Caja("Muros_Escalera_Caseta_E", g, new Vector3(x1, alto, ESC_Z0), new Vector3(ESC_X1, yr, ANCHO - MURO), M("MuroInterior"));
    }

    static void Pasamanos(Transform p, Vector3 a, Vector3 b)
    {
        GameObject h = GameObject.CreatePrimitive(PrimitiveType.Cube);
        h.name = "Pasamanos";
        Object.DestroyImmediate(h.GetComponent<Collider>());
        h.transform.SetParent(p, false);
        h.transform.position = (a + b) / 2f;
        h.transform.rotation = Quaternion.LookRotation(b - a);
        h.transform.localScale = new Vector3(0.07f, 0.05f, (b - a).magnitude);
        h.GetComponent<MeshRenderer>().sharedMaterial = M("MaderaOscura");
        Estatico(h);
    }

    static Transform GuardiaBajoEscalera(Transform p)
    {
        Transform g = Grupo("Oficina_Guardia", p);
        const float T = 0.12f;
        float x0 = (ESC_X0 + ESC_X1) / 2f + 0.06f, x1 = ESC_X1 - T, z0 = ESC_Z0, z1 = ESC_Z0 + 1.75f, h = 2.1f;
        float d0 = x0 + 0.35f, d1 = d0 + 0.85f;
        Caja("Muro_Frente_a", g, new Vector3(x0, 0, z0), new Vector3(d0, h, z0 + T), M("MuroInterior"));
        Caja("Muro_Frente_b", g, new Vector3(d1, 0, z0), new Vector3(x1, h, z0 + T), M("MuroInterior"));
        Caja("Muro_Fondo", g, new Vector3(x0, 0, z1 - T), new Vector3(x1, h, z1), M("MuroInterior"));
        Caja("Hoja_Puerta", g, new Vector3(d0 + 0.02f, 0, z0 + T), new Vector3(d0 + 0.06f, 2.0f, z0 + T + 0.8f), M("Madera"), false);
        Caja("Marco", g, new Vector3(d0, 0, z0 - 0.01f), new Vector3(d0 + 0.05f, 2.05f, z0 + T + 0.01f), M("MaderaOscura"), false);
        Caja("Marco", g, new Vector3(d1 - 0.05f, 0, z0 - 0.01f), new Vector3(d1, 2.05f, z0 + T + 0.01f), M("MaderaOscura"), false);
        Transform lim = Grupo("Interior", g);
        lim.position = new Vector3((x0 + x1) / 2f, 0, (z0 + z1) / 2f);
        lim.localScale = new Vector3(x1 - x0, 1, z1 - z0 - 2 * T);
        return g;
    }

    static void Ascensores(Transform p)
    {
        Transform g = Grupo("Ascensores", p);
        float x0 = ASC_X0, x1 = ASC_X1, z0 = ASC_Z0, z1 = ASC_Z1;
        Caja("Nucleo_Ascensores", g, new Vector3(x0, 0, z0), new Vector3(x1, PISOS * ALTO_PISO + 0.8f, z1), M("GrisVerde"));
        foreach (float z in new float[] { z0 + 0.95f, z1 - 0.95f })
        {
            Corcho(g, new Vector3(x0, 1.55f, z), 90, 1.15f, 1.5f);
            Corcho(g, new Vector3(x1, 1.55f, z), -90, 1.15f, 1.5f);
        }
        Corcho(g, new Vector3(x0 + 1.2f, 1.55f, z0), 0, 1.3f, 1.3f);
        Corcho(g, new Vector3(x1 - 1.2f, 1.55f, z0), 0, 1.3f, 1.3f);
        float xm = (x0 + x1) / 2f;
        for (int n = 0; n < PISOS; n++)
        {
            float y = n * ALTO_PISO;
            foreach (float c in new float[] { xm - 1.2f, xm + 1.2f })
            {
                Caja("Puerta_Ascensor", g, new Vector3(c - 0.9f, y, z1), new Vector3(c + 0.9f, y + 2.2f, z1 + 0.04f), M("Metal"), false);
                Caja("Junta_Puerta", g, new Vector3(c - 0.01f, y, z1 + 0.04f), new Vector3(c + 0.01f, y + 2.2f, z1 + 0.045f), M("Negro"), false);
                Caja("Marco_Ascensor", g, new Vector3(c - 0.98f, y + 2.2f, z1), new Vector3(c + 0.98f, y + 2.3f, z1 + 0.05f), M("Metal"), false);
            }
            Caja("Boton_Ascensor", g, new Vector3(xm - 0.06f, y + 1.1f, z1), new Vector3(xm + 0.06f, y + 1.3f, z1 + 0.03f), M("Negro"), false);
        }
    }

    static Estilo? ESTILO_W = null;
    static bool SIN_MURO_W = false;
    static char? LADO_FRENTE = null;
    static Transform Sala(Transform p, string nombre, string etiqueta, float x0, float x1, float z0, float z1, float y,
                          Estilo frente, Estilo resto, params Puerta[] puertas)
    {
        Transform g = Grupo(nombre, p);
        const float T = 0.12f;
        bool sinS = z0 <= MURO + 0.01f, sinN = z1 >= ANCHO - MURO - 0.01f;
        bool sinW = SIN_MURO_W || x0 <= MURO + 0.01f, sinE = x1 >= LARGO - MURO - 0.01f;
        char ladoFrente = puertas.Length > 0 ? puertas[0].lado : (LADO_FRENTE ?? 'S');
        Estilo E(char l) { if (l == 'W' && ESTILO_W.HasValue) return ESTILO_W.Value; return l == ladoFrente ? frente : resto; }
        if (!sinS) MuroConPuertas(g, true, x0, x1, z0, z0 + T, y, PuertasDe(puertas, 'S', x0, x1), E('S'), +1);
        if (!sinN) MuroConPuertas(g, true, x0, x1, z1 - T, z1, y, PuertasDe(puertas, 'N', x0, x1), E('N'), -1);
        if (!sinW) MuroConPuertas(g, false, z0, z1, x0, x0 + T, y, PuertasDe(puertas, 'W', z0, z1), E('W'), +1);
        if (!sinE) MuroConPuertas(g, false, z0, z1, x1 - T, x1, y, PuertasDe(puertas, 'E', z0, z1), E('E'), -1);

        if (puertas.Length > 0)
        {
            Puerta d = puertas[0];
            bool ejeX = d.lado == 'S' || d.lado == 'N';
            float c = Centro(d, ejeX ? x0 : z0, ejeX ? x1 : z1);
            float ancho = Mathf.Max(1.3f, etiqueta.Length * 0.14f);
            Vector3 pos; float yaw;
            float fuera = (E(d.lado) == Estilo.Rejas) ? 0.1f : 0.04f;
            switch (d.lado)
            {
                case 'S': pos = new Vector3(c, y + 2.62f, z0 - fuera); yaw = 0; break;
                case 'N': pos = new Vector3(c, y + 2.62f, z1 + fuera); yaw = 180; break;
                case 'W': pos = new Vector3(x0 - fuera, y + 2.62f, c); yaw = 90; break;
                default: pos = new Vector3(x1 + fuera, y + 2.62f, c); yaw = -90; break;
            }
            if (LETREROS) Senal("Letrero", g, pos, yaw, ancho, etiqueta, M("PlacaAzul"));
        }
        Transform lim = Grupo("Interior", g);
        lim.position = new Vector3((x0 + x1) / 2f, y, (z0 + z1) / 2f);
        lim.localScale = new Vector3(x1 - x0 - 2 * T, 1, z1 - z0 - 2 * T);
        return g;
    }

    static void LimSala(Transform sala, out float x0, out float x1, out float z0, out float z1, out float y)
    {
        Transform lim = sala.Find("Interior");
        Vector3 c = lim.position, s = lim.localScale;
        x0 = c.x - s.x / 2f; x1 = c.x + s.x / 2f; z0 = c.z - s.z / 2f; z1 = c.z + s.z / 2f; y = c.y;
    }

    static float Centro(Puerta d, float a0, float a1) { return d.pos > 1f ? d.pos : Mathf.Lerp(a0, a1, d.pos); }

    static List<Puerta> PuertasDe(Puerta[] puertas, char lado, float a0, float a1)
    {
        List<Puerta> r = new List<Puerta>();
        foreach (Puerta d in puertas)
            if (d.lado == lado) { Puerta q = d; q.pos = Centro(d, a0, a1); r.Add(q); }
        r.Sort((u, v) => u.pos.CompareTo(v.pos));
        return r;
    }

    static void MuroConPuertas(Transform p, bool ejeX, float a0, float a1, float c0, float c1, float y, List<Puerta> puertas, Estilo e, int adentro)
    {
        float top = y + ALTO_PISO - LOSA, cursor = a0;
        foreach (Puerta d in puertas)
        {
            float d0 = Mathf.Max(a0, d.pos - d.ancho / 2f), d1 = Mathf.Min(a1, d.pos + d.ancho / 2f);
            if (d0 > cursor + 0.01f) Segmento(p, ejeX, cursor, d0, c0, c1, y, top, e, adentro);
            Tramo("Sobre_Puerta", p, ejeX, d0, d1, c0, c1, y + 2.2f, top, MatEstilo(e), true);
            if (d.ventanilla) Ventanilla(p, ejeX, d0, d1, c0, c1, y, adentro);
            else HojaPuerta(p, ejeX, d0, d1, c0, c1, y, d.blindex ? Estilo.Vidrio : e, adentro);
            cursor = d1;
        }
        if (a1 > cursor + 0.01f) Segmento(p, ejeX, cursor, a1, c0, c1, y, top, e, adentro);
    }

    static Material MatEstilo(Estilo e)
    {
        switch (e)
        {
            case Estilo.Gris: return M("GrisMuro");
            case Estilo.Muro: return M("MuroInterior");
            default: return M("Blanco");
        }
    }

    static void Segmento(Transform p, bool ejeX, float s0, float s1, float c0, float c1, float y, float top, Estilo e, int adentro)
    {
        float cm = (c0 + c1) / 2f;
        switch (e)
        {
            case Estilo.Muro:
            case Estilo.Gris:
                Tramo("Muro", p, ejeX, s0, s1, c0, c1, y, top, MatEstilo(e), true);
                break;
            case Estilo.Rejas:
                Tramo("Zocalo", p, ejeX, s0, s1, c0, c1, y, y + 0.9f, M("Blanco"), true);
                Tramo("Vidrio", p, ejeX, s0, s1, cm - 0.02f, cm + 0.02f, y + 0.9f, top, M("Vidrio"), true);
                float cf = adentro > 0 ? c0 : c1;
                float l0 = adentro > 0 ? cf - 0.09f : cf, l1 = adentro > 0 ? cf : cf + 0.09f;
                for (float yy = y + 1.0f; yy < top - 0.05f; yy += 0.17f)
                    Tramo("Lama", p, ejeX, s0, s1, l0, l1, yy, yy + 0.05f, M("Blanco"), false);
                for (float t = s0; t <= s1 + 0.01f; t += 1.2f)
                    Tramo("Parante", p, ejeX, Mathf.Min(t, s1 - 0.05f), Mathf.Min(t + 0.05f, s1), l0, l1, y + 0.9f, top, M("Blanco"), false);
                break;
            case Estilo.Esmerilado:
                Tramo("Zocalo", p, ejeX, s0, s1, c0, c1, y, y + 0.1f, M("Metal"), true);
                Tramo("Vidrio_Esmerilado", p, ejeX, s0, s1, cm - 0.02f, cm + 0.02f, y + 0.1f, y + 2.6f, M("VidrioEsmerilado"), true);
                Tramo("Dintel", p, ejeX, s0, s1, c0, c1, y + 2.6f, top, M("Blanco"), true);
                for (float t = s0; t <= s1 + 0.01f; t += 1.0f)
                    Tramo("Perfil", p, ejeX, Mathf.Min(t, s1 - 0.04f), Mathf.Min(t + 0.04f, s1), cm - 0.035f, cm + 0.035f, y + 0.1f, y + 2.6f, M("Metal"), false);
                break;
            case Estilo.Vidrio:
                Tramo("Zocalo", p, ejeX, s0, s1, c0, c1, y, y + 0.3f, M("Metal"), true);
                Tramo("Vidrio", p, ejeX, s0, s1, cm - 0.02f, cm + 0.02f, y + 0.3f, y + 2.6f, M("Vidrio"), true);
                Tramo("Dintel", p, ejeX, s0, s1, c0, c1, y + 2.6f, top, M("Blanco"), true);
                break;
        }
    }

    static void HojaPuerta(Transform p, bool ejeX, float d0, float d1, float c0, float c1, float y, Estilo e, int adentro)
    {
        bool madera = e == Estilo.Muro || e == Estilo.Gris;
        float w = d1 - d0;
        int hojas = w > 1.3f ? 2 : 1;
        float wh = Mathf.Min(0.95f, w / hojas);
        float ci = adentro > 0 ? c1 : c0;
        for (int k = 0; k < hojas; k++)
        {
            float bis = k == 0 ? d0 + 0.02f : d1 - 0.06f;
            float cA = ci, cB = ci + adentro * wh;
            Material m = madera ? M("Madera") : M("Vidrio");
            Tramo("Hoja_Puerta", p, ejeX, bis, bis + 0.04f, Mathf.Min(cA, cB), Mathf.Max(cA, cB), y, y + 2.1f, m, false);
            if (!madera)
            {
                Tramo("Hoja_Marco_Sup", p, ejeX, bis - 0.005f, bis + 0.045f, Mathf.Min(cA, cB), Mathf.Max(cA, cB), y + 2.02f, y + 2.1f, M("Metal"), false);
                Tramo("Hoja_Tirador", p, ejeX, bis - 0.03f, bis + 0.07f, Mathf.Min(cA, cB) + (adentro > 0 ? wh - 0.15f : 0.08f), Mathf.Min(cA, cB) + (adentro > 0 ? wh - 0.08f : 0.15f), y + 0.8f, y + 1.3f, M("Metal"), false);
            }
            else
                Tramo("Manija", p, ejeX, bis - 0.03f, bis + 0.07f, Mathf.Min(cA, cB) + (adentro > 0 ? wh - 0.12f : 0.06f), Mathf.Min(cA, cB) + (adentro > 0 ? wh - 0.06f : 0.12f), y + 0.95f, y + 1.0f, M("Metal"), false);
        }
        Tramo("Marco", p, ejeX, d0, d0 + 0.05f, c0 - 0.01f, c1 + 0.01f, y, y + 2.2f, madera ? M("MaderaOscura") : M("Metal"), false);
        Tramo("Marco", p, ejeX, d1 - 0.05f, d1, c0 - 0.01f, c1 + 0.01f, y, y + 2.2f, madera ? M("MaderaOscura") : M("Metal"), false);
    }

    static void Ventanilla(Transform p, bool ejeX, float d0, float d1, float c0, float c1, float y, int adentro)
    {
        float cm = (c0 + c1) / 2f;
        Tramo("Antepecho_Ventanilla", p, ejeX, d0, d1, c0, c1, y, y + 1.0f, M("MuroInterior"), true);
        Tramo("Meson_Granito", p, ejeX, d0 - 0.05f, d1 + 0.05f, c0 - 0.28f, c1 + 0.28f, y + 1.0f, y + 1.06f, M("Granito"), true);
        Tramo("Vidrio_Verde", p, ejeX, d0, d1, cm - 0.015f, cm + 0.015f, y + 1.06f, y + 2.2f, M("VidrioVerde"), true);
        float cf = adentro > 0 ? c0 - 0.04f : c1, cf1 = adentro > 0 ? c0 : c1 + 0.04f;
        for (float yy = y + 1.2f; yy < y + 2.15f; yy += 0.17f)
            Tramo("Reja", p, ejeX, d0, d1, cf, cf1, yy, yy + 0.025f, M("Metal"), false);
        foreach (float t in new[] { d0, (d0 + d1) / 2f - 0.02f, d1 - 0.04f })
            Tramo("Parante", p, ejeX, t, t + 0.04f, cf, cf1, y + 1.06f, y + 2.2f, M("Metal"), false);
        Tramo("Marco_Sup", p, ejeX, d0, d1, c0 - 0.02f, c1 + 0.02f, y + 2.18f, y + 2.24f, M("Metal"), false);
        Tramo("Aviso", p, ejeX, (d0 + d1) / 2f + 0.1f, (d0 + d1) / 2f + 0.4f, cf - 0.005f, cf, y + 1.6f, y + 1.85f, M("PlasticoBlanco"), false);
    }

    static void MueblesBanos(Transform bh, Transform bm)
    {
        foreach (Transform b in new[] { bh, bm })
        {
            LimSala(b, out float x0, out float x1, out float z0, out float z1, out float y);
            bool hombres = b == bh;
            Transform g = Grupo("Muebles", b); g.position = new Vector3(0, y, 0);
            float zl0 = z0 + 0.3f, zl1 = zl0 + (hombres ? 1.2f : 1.8f);
            Caja("Meson", g, new Vector3(x1 - 0.55f, y + 0.8f, zl0), new Vector3(x1, y + 0.88f, zl1), M("Granito"));
            Caja("Meson_Base", g, new Vector3(x1 - 0.5f, y, zl0), new Vector3(x1, y + 0.8f, zl1), M("Blanco"));
            Caja("Espejo", g, new Vector3(x1 - 0.02f, y + 1.15f, zl0), new Vector3(x1, y + 2.0f, zl1), M("Espejo"), false);
            for (float z = zl0 + 0.45f; z < zl1; z += 0.9f)
                Caja("Lavamanos", g, new Vector3(x1 - 0.45f, y + 0.82f, z - 0.2f), new Vector3(x1 - 0.1f, y + 0.9f, z + 0.2f), M("Blanco"), false);
            int cub = hombres ? 2 : 3;
            float cw = Mathf.Min(1.05f, (x1 - x0 - 0.2f) / cub), prof = 1.4f;
            float xs = x1 - 0.1f - cub * cw;
            for (int k = 0; k <= cub; k++)
                Caja("Division", g, new Vector3(xs + k * cw - 0.025f, y + 0.15f, z1 - prof), new Vector3(xs + k * cw + 0.025f, y + 1.9f, z1), M("PlasticoBeige"));
            for (int k = 0; k < cub; k++)
            {
                float cx = xs + (k + 0.5f) * cw;
                Caja("Frente_Cubiculo", g, new Vector3(xs + k * cw, y + 0.15f, z1 - prof - 0.025f), new Vector3(cx - 0.32f, y + 1.9f, z1 - prof + 0.025f), M("PlasticoBeige"));
                Inodoro(g, new Vector3(cx, y, z1), 0);
            }
            if (hombres)
                for (int k = 0; k < 2; k++)
                    Caja("Urinario", g, new Vector3(x0 + 1.4f + k * 0.8f, y + 0.45f, z0), new Vector3(x0 + 1.8f + k * 0.8f, y + 1.1f, z0 + 0.35f), M("Blanco"));
            Basurero(g, new Vector3(x0 + 0.35f, y, hombres ? z0 + 0.35f : (z0 + z1) / 2f), M("PlasticoBeige"), 0.35f, 0.6f);
        }
    }

    static void MueblesKiosco(Transform k)
    {
        LimSala(k, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", k); g.position = new Vector3(0, y, 0);
        float xm1 = x1 - 2.1f, xm0 = xm1 - 0.6f;
        Caja("Mostrador_Dulces", g, new Vector3(xm0, y, z0 + 0.25f), new Vector3(xm1, y + 0.9f, z1 - 0.25f), M("Madera"));
        Caja("Mostrador_Vidrio", g, new Vector3(xm0 + 0.05f, y + 0.9f, z0 + 0.4f), new Vector3(xm1 - 0.05f, y + 1.15f, z1 - 0.4f), M("Vidrio"), false);
        for (float zz = z0 + 0.45f; zz < z1 - 0.5f; zz += 0.3f)
            Productos(g, xm0 + 0.08f, xm1 - 0.08f, zz, zz + 0.22f, y + 0.9f, 2);
        Caja("Caja_Registradora", g, new Vector3(xm0 + 0.1f, y + 1.15f, z0 + 0.5f), new Vector3(xm1 - 0.15f, y + 1.35f, z0 + 0.85f), M("Negro"), false);
        Silla(g, new Vector3(xm0 - 0.75f, y, (z0 + z1) / 2f), -90, M("Tela"));
        for (int c = 0; c < 2; c++)
        {
            float za = z0 + 0.25f + c * 1.15f;
            Caja("Congelador", g, new Vector3(x0 + 0.02f, y, za), new Vector3(x0 + 0.75f, y + 1.95f, za + 1.0f), c == 0 ? M("Rojo") : M("AutoBlanco"));
            Caja("Congelador_Vidrio", g, new Vector3(x0 + 0.75f, y + 0.25f, za + 0.08f), new Vector3(x0 + 0.77f, y + 1.75f, za + 0.92f), M("VidrioAuto"), false);
            for (int n = 0; n < 4; n++)
                Productos(g, x0 + 0.4f, x0 + 0.7f, za + 0.12f, za + 0.88f, y + 0.3f + n * 0.37f, 3);
        }
        Caja("Estante_Fondo", g, new Vector3(x0 + 0.85f, y, z1 - 0.38f), new Vector3(xm0 - 0.4f, y + 2.0f, z1 - 0.35f), M("Metal"));
        for (int n = 0; n < 4; n++)
        {
            float yy = y + 0.3f + n * 0.45f;
            Caja("Repisa", g, new Vector3(x0 + 0.85f, yy, z1 - 0.38f), new Vector3(xm0 - 0.4f, yy + 0.03f, z1), M("Metal"), false);
            Productos(g, x0 + 0.9f, xm0 - 0.45f, z1 - 0.33f, z1 - 0.05f, yy + 0.03f, 1);
        }
        Caja("Toldo_Letrero", g, new Vector3(x0, y + 2.88f, z0 - 0.19f), new Vector3(x1, y + 3.1f, z0 - 0.13f), M("Rojo"), false);
    }

    static void MueblesDescanso(Transform d)
    {
        LimSala(d, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", d); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f;
        float zt = z0 + 3.1f;
        foreach (float mx in new float[] { cx - 1.35f, cx + 1.35f })
        {
            Mesa(g, mx, zt, 0.85f, 3.2f);
            for (int k = 0; k < 4; k++)
            {
                float sz = zt - 1.2f + k * 0.8f;
                Silla(g, new Vector3(mx - 0.72f, y, sz), -90, M("PlasticoBlanco"));
                Silla(g, new Vector3(mx + 0.72f, y, sz), 90, M("PlasticoBlanco"));
            }
        }
        Sofa(g, new Vector3(cx, y, z0 + 0.45f), 180, 1.0f);
        Sofa(g, new Vector3(x1 - 0.5f, y, zt + 4.2f), 90, 1.0f);
        Caja("Meson_Micro", g, new Vector3(x0 + 0.05f, y, z0 + 0.05f), new Vector3(x0 + 1.4f, y + 0.9f, z0 + 0.6f), M("Madera"));
        Caja("Microondas", g, new Vector3(x0 + 0.4f, y + 0.9f, z0 + 0.1f), new Vector3(x0 + 1.0f, y + 1.18f, z0 + 0.5f), M("Negro"), false);
        Caja("Expendedora", g, new Vector3(x0 + 0.05f, y, zt + 2.2f), new Vector3(x0 + 0.85f, y + 1.9f, zt + 2.95f), M("AutoAzul"));
        Caja("Expendedora_Vidrio", g, new Vector3(x0 + 0.85f, y + 0.7f, zt + 2.3f), new Vector3(x0 + 0.87f, y + 1.8f, zt + 2.7f), M("VidrioAuto"), false);
        float mx2 = cx + 0.9f, mz2 = z1 - 1.5f;
        Mesa(g, mx2, mz2, 0.85f, 2.0f);
        for (int k = 0; k < 2; k++)
        {
            float sz = mz2 - 0.45f + k * 0.9f;
            Silla(g, new Vector3(mx2 - 0.72f, y, sz), -90, M("PlasticoBlanco"));
            Silla(g, new Vector3(mx2 + 0.72f, y, sz), 90, M("PlasticoBlanco"));
        }
    }

    static void MueblesRedes(Transform r)
    {
        LimSala(r, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", r); g.position = new Vector3(0, y, 0);
        Pizarra(g, new Vector3(x0 + 3.4f, y + 1.5f, z1), 0, 2.0f);
        PinoNavidad(g, new Vector3(x0 + 0.7f, y, z1 - 0.7f));
        float ex = x1 - 1.45f, ez = z0 + 1.3f;
        Mesa(g, ex, ez, 0.8f, 1.6f);
        Computadora(g, new Vector3(ex + 0.05f, y + 0.76f, ez + 0.3f), -90);
        Impresora(g, new Vector3(ex, y + 0.76f, ez - 0.45f));
        Silla(g, new Vector3(ex + 0.75f, y, ez), 90, M("Tela"));
        float zc = z0 + 1.9f;
        TV(g, new Vector3(x0, y + 1.55f, zc), -90, 1.3f);
        Caja("Mueble_TV", g, new Vector3(x0 + 0.05f, y, zc - 0.8f), new Vector3(x0 + 0.45f, y + 0.5f, zc + 0.8f), M("MaderaOscura"));
        Sofa(g, new Vector3(x0 + 2.85f, y, zc + 0.25f), 90, 1.8f);
        Mesa(g, x0 + 1.75f, zc, 0.55f, 1.0f, 0.42f);
        Sofa(g, new Vector3(x0 + 1.75f, y, z0 + 0.45f), 180, 1.0f);
        Sofa(g, new Vector3(x0 + 1.75f, y, zc + 1.45f), 0, 1.0f);
    }

    static void MueblesInformatica(Transform r)
    {
        LimSala(r, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", r); g.position = new Vector3(0, y, 0);
        float dx = x0 + 1.35f, dz = Mathf.Min(PUERTA_INFO_Z, z1 - 0.95f);
        Mesa(g, dx, dz, 0.8f, 1.6f);
        Computadora(g, new Vector3(dx + 0.05f, y + 0.76f, dz + 0.3f), 90);
        Impresora(g, new Vector3(dx, y + 0.76f, dz - 0.45f));
        Silla(g, new Vector3(dx - 0.75f, y, dz), -90, M("Tela"));
        float zc = z0 + 1.95f;
        TV(g, new Vector3(x0, y + 1.55f, zc), -90, 1.4f);
        Caja("Mueble_TV", g, new Vector3(x0 + 0.05f, y, zc - 0.9f), new Vector3(x0 + 0.45f, y + 0.5f, zc + 0.9f), M("MaderaOscura"));
        Sofa(g, new Vector3(x0 + 2.5f, y, zc + 0.2f), 90, 2.0f);
        Mesa(g, x0 + 1.4f, zc, 0.55f, 1.0f, 0.42f);
        Sofa(g, new Vector3(x0 + 1.4f, y, z0 + 0.45f), 180, 1.0f);
        Sofa(g, new Vector3(x0 + 1.4f, y, zc + 1.5f), 0, 1.0f);
        CasillerosSur(g, x1 - 2.25f, x1 - 0.3f, z0, y, 4, 3);
    }

    static void MueblesBiblioteca(Transform b)
    {
        LimSala(b, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", b); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f;
        const float AM = 0.8f, LM = 1.8f;
        float mx0 = x0 + 1.45f, mz0 = z0 + 0.6f, mz1 = z0 + 4.6f;
        Caja("Mostrador", g, new Vector3(mx0, y, mz0), new Vector3(mx0 + 0.6f, y + 0.95f, mz1), M("Madera"));
        Caja("Mostrador_Tapa", g, new Vector3(mx0 - 0.05f, y + 0.95f, mz0 - 0.05f), new Vector3(mx0 + 0.65f, y + 1.0f, mz1 + 0.05f), M("PlasticoBlanco"), false);
        Computadora(g, new Vector3(mx0 + 0.25f, y + 1.0f, (mz0 + mz1) / 2f), 90);
        Silla(g, new Vector3(mx0 - 0.5f, y, (mz0 + mz1) / 2f), -90, M("Tela"));
        Estante(g, x0 + 0.02f, x0 + 0.42f, mz0, mz0 + 1.9f, y, 2.1f, +1, false);
        Estante(g, x0 + 0.02f, x0 + 0.42f, mz0 + 2.1f, mz1, y, 2.1f, +1, false);
        float[] xf = { cx - 4.15f, cx - 1.75f, cx + 1.75f, cx + 4.15f };
        foreach (float fx in xf)
        {
            for (int k = 0; k < 6; k++)
            {
                float zt = z0 + 2.3f + k * (LM + 0.45f);
                if (zt + LM / 2f > z1 - 0.9f) break;
                if (fx < cx && fx - 1.0f < mx0 + 0.7f && zt - LM / 2f < mz1 + 0.8f) continue;
                MesaBiblioteca(g, fx, zt, AM, LM);
                foreach (float dz in new float[] { -0.45f, 0.45f })
                {
                    Silla(g, new Vector3(fx - AM / 2f - 0.33f, y, zt + dz), -90, M("AutoAzul"));
                    Silla(g, new Vector3(fx + AM / 2f + 0.33f, y, zt + dz), 90, M("AutoAzul"));
                }
            }
        }
        List<float> cortes = new List<float> { x0 };
        for (float xx = Mathf.Ceil(x0 / MODULO) * MODULO; xx < x1 - 0.3f; xx += MODULO) cortes.Add(xx);
        cortes.Add(x1);
        for (int i = 0; i < cortes.Count - 1; i++)
        {
            float a = cortes[i] + 0.05f, c = cortes[i + 1] - 0.05f;
            Caja("Riel_Cortina", g, new Vector3(a, y + 2.95f, z1 - 0.14f), new Vector3(c, y + 2.99f, z1 - 0.1f), M("Metal"), false);
            float w = Mathf.Min(0.7f, (c - a) / 2.5f);
            Caja("Cortina", g, new Vector3(a, y + 0.02f, z1 - 0.16f), new Vector3(a + w, y + 2.95f, z1 - 0.08f), M("CortinaAzul"), false);
            Caja("Cortina", g, new Vector3(c - w, y + 0.02f, z1 - 0.16f), new Vector3(c, y + 2.95f, z1 - 0.08f), M("CortinaAzul"), false);
        }
    }

    static void MesaBiblioteca(Transform p, float cx, float cz, float ancho, float largo)
    {
        Transform g = Grupo("Mesa_Biblioteca", p);
        float y = p.position.y, alto = 0.76f;
        Caja("Tablero", g, new Vector3(cx - ancho / 2f, y + alto - 0.04f, cz - largo / 2f), new Vector3(cx + ancho / 2f, y + alto, cz + largo / 2f), M("PlasticoBlanco"));
        Caja("Borde_Azul", g, new Vector3(cx - ancho / 2f - 0.01f, y + alto - 0.08f, cz - largo / 2f - 0.01f), new Vector3(cx + ancho / 2f + 0.01f, y + alto - 0.04f, cz + largo / 2f + 0.01f), M("AutoAzul"), false);
        foreach (float dx in new float[] { -1, 1 })
            foreach (float dz in new float[] { -1, 1 })
            {
                float x = cx + dx * (ancho / 2f - 0.06f), z = cz + dz * (largo / 2f - 0.06f);
                Caja("Pata", g, new Vector3(x - 0.025f, y, z - 0.025f), new Vector3(x + 0.025f, y + alto - 0.08f, z + 0.025f), M("Metal"), false);
            }
    }

    static void MueblesCajas(Transform c)
    {
        LimSala(c, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", c); g.position = new Vector3(0, y, 0);
        Mesa(g, x0 + 0.75f, ZB(8.65f), 0.75f, 2.2f);
        for (int k = -1; k <= 1; k += 2)
        {
            Computadora(g, new Vector3(x0 + 0.65f, y + 0.76f, ZB(8.65f) + k * 0.55f), -90);
            Silla(g, new Vector3(x0 + 1.5f, y, ZB(8.65f) + k * 0.55f), 90, M("Tela"));
        }
        Caja("Archivador", g, new Vector3(x1 - 1.4f, y, z1 - 0.5f), new Vector3(x1 - 0.05f, y + 1.3f, z1 - 0.05f), M("Metal"));
        Caja("Caja_Fuerte", g, new Vector3(x1 - 0.65f, y, z0 + 0.2f), new Vector3(x1 - 0.05f, y + 0.9f, z0 + 0.8f), M("Negro"));
        Caja("Impresora", g, new Vector3(x1 - 1.3f, y + 1.3f, z1 - 0.45f), new Vector3(x1 - 0.8f, y + 1.55f, z1 - 0.1f), M("PlasticoBlanco"), false);
        Caja("Cartel_Caja", g, new Vector3(x0 + 2.2f, y + 1.6f, z0), new Vector3(x0 + 2.9f, y + 1.9f, z0 + 0.01f), M("PlasticoBlanco"), false);
    }

    static void MueblesSistemas(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float rx = x0 + 1.6f, rz = z0 + 2.0f;
        Cilindro("Mesa_Redonda", g, new Vector3(rx, y + 0.73f, rz), 1.2f, 0.04f, M("Madera"));
        Cilindro("Mesa_Pie", g, new Vector3(rx, y + 0.36f, rz), 0.12f, 0.36f, M("Metal"));
        Silla(g, new Vector3(rx, y, rz - 0.85f), 180, M("PlasticoBlanco"));
        Silla(g, new Vector3(rx, y, rz + 0.85f), 0, M("PlasticoBlanco"));
        Silla(g, new Vector3(rx - 0.85f, y, rz), -90, M("PlasticoBlanco"));
        Silla(g, new Vector3(rx + 0.85f, y, rz), 90, M("PlasticoBlanco"));
        Mesa(g, x1 - 0.4f, z1 - 1.5f, 0.75f, 2.4f);
        for (int k = -1; k <= 1; k += 2)
        {
            Computadora(g, new Vector3(x1 - 0.3f, y + 0.76f, z1 - 1.5f + k * 0.6f), 90);
            Silla(g, new Vector3(x1 - 1.15f, y, z1 - 1.5f + k * 0.6f), -90, M("Tela"));
        }
        Pizarra(g, new Vector3((x0 + x1) / 2f + 0.4f, y + 1.5f, z0), 180, 2.0f);
        Caja("Poster", g, new Vector3(x1 - 0.02f, y + 1.3f, z0 + 0.6f), new Vector3(x1, y + 2.1f, z0 + 1.2f), M("AutoAzul"), false);
    }

    static void MueblesGuardia(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f + 0.3f;
        Mesa(g, cx, z1 - 0.35f, 0.9f, 0.5f);
        Silla(g, new Vector3(cx, y, z1 - 0.9f), 180, M("Tela"));
        GameObject t = Colgante("Tablero_Llaves", g, new Vector3(x0 + 0.01f, y + 1.35f, (z0 + z1) / 2f), -90);
        CajaLocal("Tablero", t.transform, new Vector3(0, 0, -0.015f), new Vector3(1.5f, 0.95f, 0.03f), M("PizarraBlanca"), false);
        string[] aulas = { "11", "12", "13", "14", "15", "16", "17", "21", "22", "23", "24", "25", "26", "27", "31", "32", "33", "34", "35", "36", "37", "38" };
        for (int k = 0; k < aulas.Length; k++)
        {
            float lx = -0.62f + (k % 8) * 0.177f, ly = 0.28f - (k / 8) * 0.3f;
            CajaLocal("Gancho", t.transform, new Vector3(lx, ly, -0.04f), new Vector3(0.015f, 0.015f, 0.03f), M("Metal"), false);
            CajaLocal("Llave", t.transform, new Vector3(lx, ly - 0.06f, -0.035f), new Vector3(0.02f, 0.08f, 0.005f), M("Amarillo"), false);
            TextoLocal(t.transform, aulas[k], new Vector3(lx, ly + 0.06f, -0.033f), 0.5f, Color.black);
        }
    }

    static void MueblesProfesores(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f + 0.3f, cz = (z0 + z1) / 2f + 0.3f;
        Mesa(g, cx, cz, Mathf.Min(4.6f, x1 - x0 - 1.6f), 1.3f);
        for (int k = 0; k < 4; k++)
        {
            float sx = cx - 1.65f + k * 1.1f;
            Silla(g, new Vector3(sx, y, cz - 0.95f), 180, M("Tela"));
            Silla(g, new Vector3(sx, y, cz + 0.95f), 0, M("Tela"));
        }
        for (int k = 0; k < 6; k++)
        {
            float lz = z0 + 0.3f + k * 0.62f;
            Caja("Locker", g, new Vector3(x0 + 0.02f, y, lz), new Vector3(x0 + 0.5f, y + 1.9f, lz + 0.6f), M("Metal"));
            Caja("Locker_Manija", g, new Vector3(x0 + 0.5f, y + 1.0f, lz + 0.45f), new Vector3(x0 + 0.52f, y + 1.15f, lz + 0.5f), M("Negro"), false);
        }
        Caja("Meson_Cocina", g, new Vector3(x1 - 0.6f, y, z1 - 2.2f), new Vector3(x1, y + 0.9f, z1 - 0.05f), M("Madera"));
        Caja("Microondas", g, new Vector3(x1 - 0.5f, y + 0.9f, z1 - 1.0f), new Vector3(x1 - 0.1f, y + 1.18f, z1 - 0.45f), M("Negro"), false);
        Caja("Cafetera", g, new Vector3(x1 - 0.4f, y + 0.9f, z1 - 1.8f), new Vector3(x1 - 0.15f, y + 1.25f, z1 - 1.5f), M("Rojo"), false);
        Caja("Dispensador", g, new Vector3(x1 - 0.45f, y, z1 - 3.0f), new Vector3(x1 - 0.1f, y + 1.1f, z1 - 2.6f), M("PlasticoBlanco"));
        Cilindro("Bidon", g, new Vector3(x1 - 0.275f, y + 1.3f, z1 - 2.8f), 0.28f, 0.2f, M("VidrioAgua"));
        Pizarra(g, new Vector3(x1 - 1.5f, y + 1.5f, z0), 180, 1.6f);
        Estante(g, x1 - 2.6f, x1 - 0.8f, z1 - 0.4f, z1, y, 1.9f, -1, true);
        Planta(g, new Vector3(x0 + 0.9f, y, z1 - 0.4f));
    }

    static void MueblesOficina(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f;
        Mesa(g, cx, z1 - 1.5f, Mathf.Min(1.8f, x1 - x0 - 0.3f), 0.85f);
        Computadora(g, new Vector3(cx, y + 0.76f, z1 - 1.65f), 180);
        Silla(g, new Vector3(cx, y, z1 - 0.75f), 0, M("Tela"));
        Silla(g, new Vector3(cx - 0.5f, y, z1 - 2.5f), 180, M("Tela"));
        Silla(g, new Vector3(cx + 0.5f, y, z1 - 2.5f), 180, M("Tela"));
        Caja("Archivador", g, new Vector3(x1 - 1.5f, y, z1 - 0.5f), new Vector3(x1 - 0.05f, y + 1.3f, z1 - 0.05f), M("Metal"));
        Estante(g, x1 - 0.45f, x1, z0 + 0.4f, z0 + 2.2f, y, 2.0f, -1, true);
        Planta(g, new Vector3(x0 + 0.5f, y, z0 + 0.5f));
        Planta(g, new Vector3(x0 + 0.5f, y, z1 - 0.5f));
    }

    static void Piso1(Transform p)
    {
        float y = ALTO_PISO;
        Transform salas = Grupo("Salas", p);
        ESTILO_W = Estilo.Vidrio; LADO_FRENTE = 'N';
        Transform cpd = Sala(salas, "CPD_Facultativo", "CPD FACULTATIVO", P1_FRENTE, P1_CPD_X1, MURO, 8.6f, y, Estilo.Esmerilado, Estilo.Muro);
        LADO_FRENTE = 'S';
        Transform adm = Sala(salas, "Oficina_Admin", "OFICINA ADMIN.", P1_FRENTE, ESC_X0 - 0.17f, 12.8f, ANCHO - MURO, y, Estilo.Esmerilado, Estilo.Muro);
        ESTILO_W = null; LADO_FRENTE = null;
        PuertaCerrada(salas, true, P1_CPD_X1 - 1.2f, 8.6f - 0.06f, y, 1.8f);
        PuertaCerrada(salas, true, (P1_FRENTE + ESC_X0) / 2f, 12.8f + 0.06f, y, 1.8f);
        Ventanal("Ventana_Frente_CPD", salas, true, P1_FRENTE, 2 * MODULO, 0, MURO, y);
        Ventanal("Ventana_Fondo_Oficina", salas, true, P1_FRENTE, 2 * MODULO, ANCHO - MURO, ANCHO, y);
        Baranda("Baranda_Balcon_Frente", salas, new Vector3(-0.8f, y, 0.12f), new Vector3(P1_FRENTE, y, 0.12f));
        Transform pas = Grupo("Pasillo_Acceso_Balcon", salas);
        MuroConPuertas(pas, false, 8.6f, 12.8f, P1_FRENTE, P1_FRENTE + 0.12f, y, new List<Puerta> { P('W', 10.7f, 2.0f, false, true) }, Estilo.Vidrio, +1);
        MueblesCPD(cpd);
        MueblesOficinaAdmin(adm);
        PisoAulas(p, salas, 1, new[] { "11", "13", "15", "17" }, new[] { "12", "14", "16" }, P1_CPD_X1 + 0.2f, PIZ_T, PIZ_B, false);
        Terraza(Grupo("Terraza_Balcon", p));
    }

    static void Piso2(Transform p)
    {
        int n = 2;
        float y = n * ALTO_PISO;
        Transform salas = Grupo("Salas", p);
        const float XA = 7.0f, XB2 = 7.2f, XF = FRENTE_X1;
        Transform red = Sala(salas, "Dir_Redes_Telecom", "DIR. REDES Y TELECOM.", MURO, XA, MURO, 8.6f, y, Estilo.Muro, Estilo.Muro, P('N', 5.8f, 1.0f, false, true));
        Transform reu = Sala(salas, "Sala_Reuniones", "SALA DE REUNIONES", XB2, XF, MURO, 8.6f, y, Estilo.Muro, Estilo.Muro, P('N', 11.7f, 1.2f, false, true));
        Transform inf = Sala(salas, "Dir_Ing_Informatica", "DIR. ING. INFORMÁTICA", MURO, XA, 12.8f, ANCHO - MURO, y, Estilo.Muro, Estilo.Muro, P('S', 5.8f, 1.0f, false, true));
        Transform sis = Sala(salas, "Dir_Ing_Sistemas", "DIR. ING. EN SISTEMAS", XB2, XF, 12.8f, ANCHO - MURO, y, Estilo.Muro, Estilo.Muro, P('S', 11.7f, 1.0f, false, true));
        Transform ves = Grupo("Vestibulo_Caracol", salas);
        MuroConPuertas(ves, false, 8.6f, 12.8f, XF - 0.12f, XF, y, new List<Puerta> { P('E', 10.7f, 1.6f, false, true) }, Estilo.Vidrio, -1);
        EscaleraCaracol(Grupo("Escalera_Caracol_Decanato", salas), CAR_X, CAR_Z, CAR_R, y);
        MueblesDireccion(red); MueblesDireccion(inf); MueblesDireccion(sis);
        MueblesReuniones(reu);
        PisoAulas(p, salas, n, new[] { "21", "23", "25", "27" }, new[] { "22", "24", "26" }, FRENTE_X1 + 0.2f, PIZ_T, PIZ_B, false);
    }

    static void Piso3(Transform p)
    {
        int n = 3;
        float y = n * ALTO_PISO;
        Transform salas = Grupo("Salas", p);
        const float XF = FRENTE_X1;
        const float X_DIV = 10.6f;

        Transform vic = Sala(salas, "Vicedecanato", "VICEDECANATO", MURO, X_DIV - 0.12f, MURO, 8.6f, y, Estilo.Muro, Estilo.Muro, P('N', 6.2f, 1.2f, false, true));
        Transform ofiPeq = Sala(salas, "Oficina_Pequena_Decanato", "PEQUEÑA OFICINA", X_DIV + 0.08f, XF, MURO, 8.6f, y, Estilo.Muro, Estilo.Muro, P('N', 13.5f, 1.2f, false, true));

        Transform dec = Sala(salas, "Decanato", "DECANATO", MURO, X_DIV, 12.8f, ANCHO - MURO, y, Estilo.Muro, Estilo.Muro, P('S', 6.2f, 1.2f, false, true), P('E', 17.0f, 1.2f, false, true));
        SIN_MURO_W = true;
        Transform ofiDec = Sala(salas, "Oficina_Decano", "OFICINA DEL DECANO", X_DIV, XF, 12.8f, ANCHO - MURO, y, Estilo.Muro, Estilo.Muro);
        SIN_MURO_W = false;

        Transform ves = Grupo("Vestibulo_Caracol", salas);
        MuroConPuertas(ves, false, 8.6f, 12.8f, XF - 0.12f, XF, y, new List<Puerta> { P('E', 10.7f, 1.6f, false, true) }, Estilo.Vidrio, -1);
        float h0x = CAR_X - CAR_R - 0.1f, h1x = CAR_X + CAR_R + 0.1f, h0z = CAR_Z - CAR_R - 0.1f, h1z = CAR_Z + CAR_R - 0.1f;
        Baranda("Baranda_Caracol_1", ves, new Vector3(h0x, y, h0z), new Vector3(h0x, y, h1z));
        Baranda("Baranda_Caracol_2", ves, new Vector3(h0x, y, h1z), new Vector3(h1x, y, h1z));
        Baranda("Baranda_Caracol_3", ves, new Vector3(h0x, y, h0z), new Vector3(h1x - 0.9f, y, h0z));
        Texto("Letrero_Decanato", ves, "DECANATO - VICEDECANATO", new Vector3(XF + 0.02f, y + 2.45f, 10.7f), -90, 2.5f, Color.black);

        MueblesVicedecanato(vic);
        MueblesOficinaPequena(ofiPeq);
        MueblesSecretariaDecanato(dec);
        MueblesOficinaDecano(ofiDec);
        PisoAulas(p, salas, n, new[] { "31", "33", "35", "37" }, new[] { "32", "34", "36", "38" }, FRENTE_X1 + 0.2f, PIZ_T, PIZ_B, false);
    }

    static void MueblesVicedecanato(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float ex = x0 + 2.6f, ez = (z0 + z1) / 2f;
        Mesa(g, ex, ez, 1.0f, 2.2f);
        Computadora(g, new Vector3(ex - 0.1f, y + 0.76f, ez + 0.5f), 90);
        Caja("Papeles", g, new Vector3(ex - 0.05f, y + 0.76f, ez - 0.7f), new Vector3(ex + 0.3f, y + 0.84f, ez - 0.4f), M("PlasticoBlanco"), false);
        Sofa(g, new Vector3(ex - 0.95f, y, ez), -90, 0.8f);
        Silla(g, new Vector3(ex + 0.85f, y, ez - 0.5f), 90, M("Tela"));
        Silla(g, new Vector3(ex + 0.85f, y, ez + 0.5f), 90, M("Tela"));
        Estante(g, x0, x0 + 0.45f, z0 + 0.4f, z1 - 0.4f, y, 2.2f, 1, false);
        Estante(g, x0 + 1.0f, x0 + 5.0f, z0, z0 + 0.45f, y, 2.2f, 1, false);
        foreach (float bz in new float[] { ez - 1.7f, ez - 1.3f })
        {
            Cilindro("Asta", g, new Vector3(x0 + 0.85f, y + 1.0f, bz), 0.04f, 1.0f, M("Metal"));
            Caja("Bandera", g, new Vector3(x0 + 0.4f, y + 1.3f, bz - 0.01f), new Vector3(x0 + 0.83f, y + 1.95f, bz + 0.01f), bz < ez - 1.5f ? M("Rojo") : M("VerdeBanner"), false);
        }
        float sx = x1 - 1.8f;
        Sofa(g, new Vector3(sx, y, z0 + 0.6f), 180, 2.0f);
        Mesa(g, sx, z0 + 1.6f, 1.0f, 0.6f, 0.42f);
        for (int k = 0; k < 3; k++)
            Silla(g, new Vector3(x1 - 2.3f + k * 0.65f, y, z1 - 0.45f), 0, M("Tela"));
        Planta(g, new Vector3(x1 - 0.45f, y, z0 + 0.5f));
    }

    static void MueblesOficinaPequena(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f - 0.6f;
        Mesa(g, cx, cz, 1.8f, 0.85f);
        Computadora(g, new Vector3(cx - 0.25f, y + 0.76f, cz - 0.1f), 0);
        Caja("Papeles", g, new Vector3(cx + 0.25f, y + 0.76f, cz - 0.2f), new Vector3(cx + 0.55f, y + 0.85f, cz + 0.1f), M("PlasticoBlanco"), false);
        Silla(g, new Vector3(cx, y, cz - 0.72f), 180, M("Tela"));
        Silla(g, new Vector3(cx - 0.45f, y, cz + 0.75f), 0, M("Tela"));
        Silla(g, new Vector3(cx + 0.45f, y, cz + 0.75f), 0, M("Tela"));
        Estante(g, x1 - 0.45f, x1, z0 + 0.6f, z0 + 3.0f, y, 2.0f, -1, true);
        Caja("Archivador", g, new Vector3(x0 + 0.05f, y, z0 + 0.4f), new Vector3(x0 + 0.5f, y + 1.3f, z0 + 1.8f), M("Metal"));
        Planta(g, new Vector3(x0 + 0.5f, y, z1 - 0.5f));
        Planta(g, new Vector3(x1 - 0.5f, y, z0 + 0.5f));
    }

    static void MueblesSecretariaDecanato(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float sxs = 7.97f, szs = z0 + 1.6f;
        Mesa(g, sxs, szs, 1.8f, 0.8f);
        Computadora(g, new Vector3(sxs - 0.3f, y + 0.76f, szs - 0.15f), 180);
        Impresora(g, new Vector3(sxs + 0.55f, y + 0.76f, szs));
        Caja("Papeles", g, new Vector3(sxs + 0.1f, y + 0.76f, szs - 0.25f), new Vector3(sxs + 0.3f, y + 0.9f, szs + 0.05f), M("PlasticoBlanco"), false);
        Silla(g, new Vector3(sxs, y, szs + 0.7f), 0, M("Tela"));
        for (int k = 0; k < 3; k++)
            Caja("Archivador", g, new Vector3(x0 + 1.2f + k * 1.0f, y, z1 - 0.5f), new Vector3(x0 + 2.1f + k * 1.0f, y + 1.3f, z1), M("Metal"));
        Sofa(g, new Vector3(x0 + 2.6f, y, z1 - 1.6f), 0, 2.2f);
        Mesa(g, x0 + 2.6f, z1 - 2.6f, 1.1f, 0.6f, 0.42f);
        for (int k = 0; k < 3; k++)
            Silla(g, new Vector3(x0 + 1.6f + k * 0.65f, y, z0 + 0.45f), 180, M("Tela"));
        Planta(g, new Vector3(x0 + 0.5f, y, z1 - 0.5f));
        Planta(g, new Vector3(x1 - 0.5f, y, z0 + 0.5f));
    }

    static void MueblesOficinaDecano(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float ex = x1 - 2.5f, ez = (z0 + z1) / 2f;
        Mesa(g, ex, ez, 1.0f, 2.2f);
        Computadora(g, new Vector3(ex + 0.1f, y + 0.76f, ez - 0.5f), -90);
        Caja("Papeles", g, new Vector3(ex - 0.3f, y + 0.76f, ez + 0.4f), new Vector3(ex + 0.05f, y + 0.84f, ez + 0.7f), M("PlasticoBlanco"), false);
        Sofa(g, new Vector3(ex + 0.95f, y, ez), 90, 0.8f);
        Silla(g, new Vector3(ex - 0.85f, y, ez - 0.5f), -90, M("Tela"));
        Silla(g, new Vector3(ex - 0.85f, y, ez + 0.5f), -90, M("Tela"));
        Estante(g, x1 - 0.45f, x1, z0 + 0.4f, z1 - 0.4f, y, 2.2f, -1, false);
        Estante(g, x0 + 0.5f, x1 - 0.8f, z1 - 0.45f, z1, y, 2.2f, -1, false);
        foreach (float bz in new float[] { ez - 1.7f, ez - 1.3f })
        {
            Cilindro("Asta", g, new Vector3(x1 - 1.0f, y + 1.0f, bz), 0.04f, 1.0f, M("Metal"));
            Caja("Bandera", g, new Vector3(x1 - 0.98f, y + 1.3f, bz - 0.01f), new Vector3(x1 - 0.4f, y + 1.95f, bz + 0.01f), bz < ez - 1.5f ? M("Rojo") : M("VerdeBanner"), false);
        }
        Sofa(g, new Vector3((x0 + x1) / 2f, y, z0 + 0.6f), 0, 2.0f);
        Mesa(g, (x0 + x1) / 2f, z0 + 1.6f, 1.0f, 0.6f, 0.42f);
        Planta(g, new Vector3(x0 + 0.5f, y, z1 - 0.5f));
    }

    static void Piso4(Transform p)
    {
        int n = 4;
        float y = n * ALTO_PISO;
        Transform salas = Grupo("Salas", p);
        Transform aud = Sala(salas, "Auditorio", "AUDITORIO", MURO, AUD_X1, MURO, ANCHO - MURO, y, Estilo.Muro, Estilo.Muro, P('E', 10.0f, 2.4f, false, true));
        MueblesAuditorio(aud);
        bool[] pizT = { true, false, true, true };
        bool[] pizB = { true, false, true, false };
        PisoAulas(p, salas, n, new[] { "41", "43", "45", "47" }, new[] { "42", "44", "46", "48" }, AUD_X1 + 0.2f, pizT, pizB, true);
    }

    static void Laboratorio(Transform p, string numero, float x0, float x1, float z0, float z1, float y, char ladoPuerta, bool pizarraEnXmin)
    {
        float xp = pizarraEnXmin ? x1 - 0.85f : x0 + 0.85f;
        Transform s = Sala(p, "Lab_" + numero, "LAB " + numero, x0, x1, z0, z1, y, Estilo.Muro, Estilo.Muro, P(ladoPuerta, xp, 1.0f));
        LimSala(s, out float ix0, out float ix1, out float iz0, out float iz1, out float iy);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, iy, 0);
        int dir = pizarraEnXmin ? -1 : 1;
        float xf = pizarraEnXmin ? ix0 : ix1, zc = (iz0 + iz1) / 2f;
        float yawAlumno = pizarraEnXmin ? 90 : -90;
        Pizarra(g, new Vector3(xf, iy + 1.45f, zc), pizarraEnXmin ? -90 : 90, 3.0f);
        float zPuerta = ladoPuerta == 'N' ? z1 + 0.02f : z0 - 0.02f;
        Texto("Numero_Lab", g, "LAB " + numero, new Vector3(xp, iy + 2.45f, zPuerta), ladoPuerta == 'N' ? 180 : 0, 3.0f, Color.black);
        float xd = xf - dir * 1.25f;
        Mesa(g, xd, zc, 0.7f, 1.2f);
        Computadora(g, new Vector3(xd, iy + 0.76f, zc), pizarraEnXmin ? 90 : -90);
        Silla(g, new Vector3(xf - dir * 0.6f, iy, zc), pizarraEnXmin ? -90 : 90, M("Tela"));
        const float LM = 2.25f, PAS = 1.1f;
        for (int f = 0; f < 4; f++)
        {
            float xm = xf - dir * (2.4f + f * 1.25f);
            foreach (int lado in new[] { -1, 1 })
            {
                float zm = zc + lado * (PAS / 2f + LM / 2f);
                bool ladoDeLaPuerta = (ladoPuerta == 'N') == (lado > 0);
                if (ladoDeLaPuerta && Mathf.Abs(xm - xp) < 1.6f) continue;
                MesaColor(g, xm, zm, 0.65f, LM, M("PlasticoBlanco"), M("Negro"));
                for (int k = -1; k <= 1; k++)
                {
                    float zz = zm + k * 0.72f;
                    Computadora(g, new Vector3(xm + dir * 0.05f, iy + 0.75f, zz), -yawAlumno);
                    Silla(g, new Vector3(xm - dir * 0.6f, iy, zz), yawAlumno, M("AutoAzul"));
                }
            }
        }
        float yt = iy + ALTO_PISO - LOSA;
        float xpr = xf - dir * 3.0f;
        Caja("Proyector_Soporte", g, new Vector3(xpr - 0.03f, yt - 0.6f, zc - 0.03f), new Vector3(xpr + 0.03f, yt, zc + 0.03f), M("Negro"), false);
        Caja("Proyector", g, new Vector3(xpr - 0.2f, yt - 0.75f, zc - 0.17f), new Vector3(xpr + 0.2f, yt - 0.6f, zc + 0.17f), M("GrisMedio"), false);
        bool fachadaFrente = z0 <= MURO + 0.01f;
        float zcort = fachadaFrente ? MURO + 0.03f : ANCHO - MURO - 0.06f;
        Caja("Cortina_Blanca", g, new Vector3(ix0 + 0.2f, iy + 1.5f, zcort), new Vector3(ix1 - 0.2f, iy + 2.85f, zcort + 0.03f), M("PlasticoBlanco"), false);
    }

    static void LaboratorioRobotica(Transform p, string numero, float x0, float x1, float z0, float z1, float y, char ladoPuerta, bool pizarraEnXmin)
    {
        float xp = pizarraEnXmin ? x1 - 0.85f : x0 + 0.85f;
        Transform s = Sala(p, "Lab_" + numero + "_Robotica", "LAB " + numero + " ROBÓTICA", x0, x1, z0, z1, y, Estilo.Muro, Estilo.Muro, P(ladoPuerta, xp, 1.0f));
        LimSala(s, out float ix0, out float ix1, out float iz0, out float iz1, out float iy);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, iy, 0);
        float xf = pizarraEnXmin ? ix0 : ix1, zc = (iz0 + iz1) / 2f;
        Pizarra(g, new Vector3(xf, iy + 1.45f, zc), pizarraEnXmin ? -90 : 90, 3.0f);
        float zPuerta = ladoPuerta == 'N' ? z1 + 0.02f : z0 - 0.02f;
        Texto("Numero_Lab", g, "LAB " + numero + " ROBÓTICA", new Vector3(xp, iy + 2.45f, zPuerta), ladoPuerta == 'N' ? 180 : 0, 3.0f, Color.black);
        System.Random r = new System.Random(48);
        float xa = ix0 + 1.6f, xb = ix1 - 1.6f, lx = xb - xa;
        foreach (float zm in new float[] { zc - 1.3f, zc + 1.3f })
        {
            MesaColor(g, (xa + xb) / 2f, zm, lx, 1.0f, M("PlasticoBlanco"), M("Metal"), 0.9f);
            for (float xx = xa + 0.4f; xx < xb - 0.3f; xx += 0.85f)
            {
                float ya = iy + 0.9f;
                Caja("Robot_Cuerpo", g, new Vector3(xx - 0.12f, ya, zm - 0.1f), new Vector3(xx + 0.12f, ya + 0.16f, zm + 0.1f), r.Next(2) == 0 ? M("AutoAzul") : M("Rojo"), false);
                Caja("Robot_Cabeza", g, new Vector3(xx - 0.06f, ya + 0.16f, zm - 0.06f), new Vector3(xx + 0.06f, ya + 0.26f, zm + 0.06f), M("GrisMedio"), false);
                Caja("Placa", g, new Vector3(xx + 0.18f, ya, zm - 0.3f), new Vector3(xx + 0.38f, ya + 0.02f, zm - 0.15f), M("LedVerde"), false);
                Caja("Cable", g, new Vector3(xx - 0.3f, ya, zm + 0.25f), new Vector3(xx + 0.3f, ya + 0.01f, zm + 0.27f), M("Amarillo"), false);
            }
            for (float xx = xa + 0.3f; xx < xb - 0.2f; xx += 0.7f)
            {
                Silla(g, new Vector3(xx, iy, zm - 0.8f), 180, M("AutoAzul"));
                Silla(g, new Vector3(xx, iy, zm + 0.8f), 0, M("AutoAzul"));
            }
        }
        Estante(g, ix1 - 0.45f, ix1, iz0 + 0.3f, iz0 + 1.8f, iy, 1.9f, -1, true);
    }

    static void MueblesAuditorio(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f;
        Caja("Escenario", g, new Vector3(cx - 4.5f, y, z0), new Vector3(cx + 4.5f, y + 0.3f, z0 + 2.0f), M("MaderaOscura"));
        Caja("Pantalla", g, new Vector3(cx - 2.2f, y + 1.1f, z0 + 0.05f), new Vector3(cx + 2.2f, y + 3.0f, z0 + 0.09f), M("PizarraBlanca"), false);
        Caja("Mesa_Presentacion", g, new Vector3(cx - 1.6f, y + 0.3f, z0 + 1.0f), new Vector3(cx + 1.0f, y + 1.06f, z0 + 1.6f), M("PlasticoBlanco"));
        for (int k = 0; k < 3; k++) SillaPlastico(g, new Vector3(cx - 1.2f + k * 0.9f, y + 0.3f, z0 + 0.6f), 180);
        Caja("Podio", g, new Vector3(cx + 2.4f, y + 0.3f, z0 + 1.0f), new Vector3(cx + 2.95f, y + 1.4f, z0 + 1.5f), M("Madera"));
        Caja("Parlante", g, new Vector3(cx - 3.8f, y + 0.3f, z0 + 0.4f), new Vector3(cx - 3.4f, y + 1.3f, z0 + 0.8f), M("Negro"));
        Cilindro("Asta_Bandera", g, new Vector3(cx - 4.2f, y + 1.3f, z0 + 0.5f), 0.04f, 1.0f, M("Metal"));
        Caja("Bandera", g, new Vector3(cx - 4.18f, y + 1.55f, z0 + 0.49f), new Vector3(cx - 3.6f, y + 2.25f, z0 + 0.51f), M("Rojo"), false);
        Caja("Cortina_Roja", g, new Vector3(x0 + 0.1f, y, z0 + 0.02f), new Vector3(x1 - 0.1f, y + 3.2f, z0 + 0.06f), M("Rojo"), false);
        Caja("Cortina_Azul_Frente", g, new Vector3(x0 + 0.02f, y, z0 + 0.1f), new Vector3(x0 + 0.06f, y + 3.2f, z1 - 0.1f), M("CortinaAzul"), false);
        Caja("Cortina_Azul_Fondo", g, new Vector3(x0 + 0.1f, y, z1 - 0.06f), new Vector3(x1 - 2.6f, y + 3.2f, z1 - 0.02f), M("CortinaAzul"), false);
        for (float zz = z0 + 0.6f; zz < z1; zz += 0.5f)
            Caja("Pliegue", g, new Vector3(x0 + 0.06f, y, zz), new Vector3(x0 + 0.09f, y + 3.2f, zz + 0.12f), M("CortinaAzul"), false);
        for (int f = 0; f < 10; f++)
        {
            float zf = z0 + 3.0f + f * 1.15f;
            for (int k = 0; k < 10; k++)
            {
                float xs = cx + (k < 5 ? -0.85f - (4 - k) * 0.68f : 0.85f + (k - 5) * 0.68f);
                SillaPaleta(g, new Vector3(xs, y, zf));
            }
        }
        foreach (float zz in new float[] { z0 + 3.0f, z0 + 13.8f, z1 - 3.5f })
        {
            AireAcondicionado(g, new Vector3(x0, y + 2.5f, zz), -90);
            AireAcondicionado(g, new Vector3(x1, y + 2.5f, zz), 90);
        }
        for (int c = 0; c < 3; c++)
            for (int k = 0; k < 10; k++)
                SillaPlastico(g, new Vector3(x0 + 1.5f + c * 0.75f, y + k * 0.09f, z1 - 0.55f), 180);
    }

    static void SillaPaleta(Transform p, Vector3 pos)
    {
        GameObject s = new GameObject("Silla_Paleta");
        s.transform.SetParent(p, false);
        s.transform.position = pos;
        s.transform.rotation = Quaternion.Euler(0, 0, 0);
        CajaLocal("Asiento", s.transform, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.42f), M("AutoAzul"));
        CajaLocal("Respaldo", s.transform, new Vector3(0, 0.75f, 0.22f), new Vector3(0.45f, 0.42f, 0.04f), M("AutoAzul"), false);
        CajaLocal("Paleta", s.transform, new Vector3(0.22f, 0.72f, -0.12f), new Vector3(0.3f, 0.02f, 0.4f), M("PlasticoBlanco"), false);
        CajaLocal("Brazo_Paleta", s.transform, new Vector3(0.3f, 0.58f, 0.05f), new Vector3(0.03f, 0.28f, 0.03f), M("Metal"), false);
        CajaLocal("Canasta", s.transform, new Vector3(0, 0.2f, 0), new Vector3(0.38f, 0.02f, 0.34f), M("Metal"), false);
        foreach (float dx in new float[] { -0.2f, 0.2f })
            foreach (float dz in new float[] { -0.18f, 0.18f })
                CajaLocal("Pata", s.transform, new Vector3(dx, 0.22f, dz), new Vector3(0.025f, 0.44f, 0.025f), M("Metal"), false);
    }

    static void SillaPlastico(Transform p, Vector3 pos, float yaw)
    {
        GameObject s = new GameObject("Silla_Plastico");
        s.transform.SetParent(p, false);
        s.transform.position = pos;
        s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Asiento", s.transform, new Vector3(0, 0.44f, 0), new Vector3(0.46f, 0.04f, 0.44f), M("PlasticoBlanco"));
        CajaLocal("Respaldo", s.transform, new Vector3(0, 0.75f, 0.24f), new Vector3(0.46f, 0.5f, 0.04f), M("PlasticoBlanco"), false);
        foreach (float dx in new float[] { -0.21f, 0.21f })
            foreach (float dz in new float[] { -0.19f, 0.19f })
                CajaLocal("Pata", s.transform, new Vector3(dx, 0.22f, dz), new Vector3(0.04f, 0.44f, 0.04f), M("PlasticoBlanco"), false);
    }

    static void AireAcondicionado(Transform p, Vector3 centro, float yaw)
    {
        GameObject a = Colgante("Aire_Acondicionado", p, centro, yaw);
        CajaLocal("Cuerpo", a.transform, new Vector3(0, 0, -0.12f), new Vector3(0.95f, 0.3f, 0.22f), M("PlasticoBlanco"), false);
        CajaLocal("Rejilla", a.transform, new Vector3(0, -0.11f, -0.235f), new Vector3(0.8f, 0.05f, 0.01f), M("GrisMedio"), false);
    }

    static void Butaca(Transform p, Vector3 pos)
    {
        GameObject b = new GameObject("Butaca");
        b.transform.SetParent(p, false);
        b.transform.position = pos;
        b.transform.rotation = Quaternion.Euler(0, 90, 0);
        CajaLocal("Asiento", b.transform, new Vector3(0, 0.45f, 0), new Vector3(0.52f, 0.12f, 0.48f), M("AutoRojo"));
        CajaLocal("Respaldo", b.transform, new Vector3(0, 0.8f, 0.24f), new Vector3(0.52f, 0.6f, 0.08f), M("AutoRojo"), false);
        CajaLocal("Pie", b.transform, new Vector3(0, 0.2f, 0), new Vector3(0.08f, 0.4f, 0.3f), M("MetalOscuro"), false);
    }

    static void PisoAulas(Transform p, Transform salas, int n, string[] nt, string[] nb, float am1x0, bool[] pizT, bool[] pizB, bool labs)
    {
        float y = n * ALTO_PISO;
        float bot0 = ESC_Z0, top1 = P1_TOP_Z1;
        Transform am1, am2;
        if (!labs)
        {
            LADO_FRENTE = 'N';
            am1 = Sala(salas, "Ambiente_Sin_Asignar_1", "AMBIENTE", am1x0, ASC_X0 - 0.16f, MURO, 5.1f, y, Estilo.Vidrio, Estilo.Muro);
            am2 = Sala(salas, "Ambiente_Sin_Asignar_2", "AMBIENTE", ASC_X1 + 0.16f, 26.5f, MURO, 5.1f, y, Estilo.Vidrio, Estilo.Muro);
            LADO_FRENTE = null;
            PuertaCerrada(salas, true, (am1x0 + ASC_X0) / 2f, 5.1f - 0.06f, y, 1.6f);
            PuertaCerrada(salas, true, (ASC_X1 + 26.5f) / 2f, 5.1f - 0.06f, y, 1.6f);
        }
        else
        {
            am1 = Sala(salas, "Sala_Auxiliares", "SALA DE AUXILIARES", am1x0, ASC_X0 - 0.16f, MURO, 5.1f, y, Estilo.Muro, Estilo.Muro, P('N', am1x0 + 0.9f, 1.0f, false, true));
            am2 = Sala(salas, "Sala_Encargado_Computo", "SALA ENCARGADO DE CÓMPUTO", ASC_X1 + 0.16f, 26.5f, MURO, 5.1f, y, Estilo.Muro, Estilo.Muro, P('N', 26.5f - 0.75f, 1.0f, false, true));
        }
        foreach (Transform a in new[] { am1, am2 })
        {
            LimSala(a, out float ax0, out float ax1, out float az0, out float az1, out float ay);
            Transform g = Grupo("Muebles", a); g.position = new Vector3(0, ay, 0);
            float cx = (ax0 + ax1) / 2f, cz = (az0 + az1) / 2f - 0.3f;
            Mesa(g, cx, cz, Mathf.Min(1.6f, ax1 - ax0 - 0.4f), 0.8f);
            if (labs) Computadora(g, new Vector3(cx, ay + 0.76f, cz + 0.1f), 180);
            Silla(g, new Vector3(cx, ay, cz + 0.65f), 0, M("Tela"));
        }
        float[] xt = { 26.7f, 34.45f, 34.65f, 42.4f, 42.6f, 50.35f, 50.55f, 58.3f };
        for (int i = 0; i < 4; i++)
        {
            if (labs) Laboratorio(salas, nt[i], xt[2 * i], xt[2 * i + 1], MURO, top1, y, 'N', pizT[i]);
            else Aula(salas, nt[i], xt[2 * i], xt[2 * i + 1], MURO, top1, y, 'N', pizT[i]);
        }
        float[] xb = { ESC_X1 + 0.2f, 34.24f, 34.44f, 42.48f, 42.68f, 50.28f, 50.48f, 58.3f };
        for (int i = 0; i < nb.Length; i++)
        {
            if (labs && nb[i] == "48") LaboratorioRobotica(salas, nb[i], xb[2 * i], xb[2 * i + 1], bot0, ANCHO - MURO, y, 'S', pizB[i]);
            else if (labs) Laboratorio(salas, nb[i], xb[2 * i], xb[2 * i + 1], bot0, ANCHO - MURO, y, 'S', pizB[i]);
            else Aula(salas, nb[i], xb[2 * i], xb[2 * i + 1], bot0, ANCHO - MURO, y, 'S', pizB[i]);
        }
        if (nb.Length < 4) EspacioComun(Grupo("Espacio_Comun", salas), xb[6], 58.3f, bot0, ANCHO - MURO, y);
        float xb0 = SX(105);
        Transform bm = Sala(salas, "Bano_Mujeres_P" + n, "BAÑO MUJERES", xb0, LARGO - MURO, MURO, 8.3f, y, Estilo.Muro, Estilo.Muro, P('N', xb0 + 2.6f, 0.9f));
        Transform bh = Sala(salas, "Bano_Hombres_P" + n, "BAÑO HOMBRES", xb0, LARGO - MURO, 13.3f, ANCHO - MURO, y, Estilo.Muro, Estilo.Muro, P('S', xb0 + 2.6f, 0.9f));
        MueblesBanoAlto(bm, false);
        MueblesBanoAlto(bh, true);
        Transform h = Grupo("Hall_Pasillo_P" + n, p);
        float yt = y + ALTO_PISO - LOSA - 0.12f;
        Caja("Tuberia_Roja_P" + n, h, new Vector3(7.5f, yt, 7.0f), new Vector3(xb0, yt + 0.1f, 7.1f), M("RojoTubo"), false);
        for (float x = 9f; x < xb0 - 1f; x += 4f)
            foreach (float z in new float[] { 8.2f, 11.2f, 13.6f })
                Caja("Lampara", h, new Vector3(x - 0.3f, yt + 0.07f, z - 0.3f), new Vector3(x + 0.3f, yt + 0.12f, z + 0.3f), M("LuzTecho"), false);
        Corcho(h, new Vector3(ASC_X0, y + 1.55f, 4.5f), 90, 1.15f, 1.3f);
        Corcho(h, new Vector3(ASC_X1, y + 1.55f, 4.5f), -90, 1.15f, 1.3f);
        GabineteIncendio(h, new Vector3(26.5f, y + 1.3f, 5.6f), -90);
        Basurero(h, new Vector3(27.0f, y, top1 + 0.4f), M("AzulBasurero"));
        Basurero(h, new Vector3(xb[0] + 0.5f, y, bot0 - 0.4f), M("Rojo"));
        Basurero(h, new Vector3(49.9f, y, bot0 - 0.4f), M("AzulBasurero"));
        Pulsador(h, new Vector3(xt[3] - 0.15f, y + 1.4f, top1), 180);
        Pulsador(h, new Vector3(LARGO - MURO, y + 1.4f, 9.1f), 90);
        if (labs)
        {
            Basurero(h, new Vector3(42.0f, y, top1 + 0.4f), M("AzulBasurero"));
            Basurero(h, new Vector3(43.0f, y, top1 + 0.4f), M("Rojo"));
        }
        Transform luces = Grupo("Luces_Normales_P" + n, h);
        List<Vector3> pl = new List<Vector3> { new Vector3(4.4f, y + 2.9f, 10.7f), new Vector3(4.4f, y + 2.9f, 4f), new Vector3(4.4f, y + 2.9f, 17f),
            new Vector3(12f, y + 2.9f, 10.5f), new Vector3(24f, y + 2.9f, 10.5f), new Vector3(36f, y + 2.9f, 10.5f), new Vector3(48f, y + 2.9f, 10.5f), new Vector3(58f, y + 2.9f, 10.5f) };
        if (n == 3)
        {
            pl.Add(new Vector3(13.5f, y + 2.9f, 4.4f));
            pl.Add(new Vector3(13.5f, y + 2.9f, 17.0f));
        }
        for (int i = 0; i < 4; i++) pl.Add(new Vector3((xt[2 * i] + xt[2 * i + 1]) / 2f, y + 2.9f, (MURO + top1) / 2f));
        for (int i = 0; i < 4; i++) pl.Add(new Vector3((xb[2 * i] + xb[2 * i + 1]) / 2f, y + 2.9f, (bot0 + ANCHO) / 2f));
        foreach (Vector3 v in pl)
        {
            GameObject l = new GameObject("Luz_Normal");
            l.transform.SetParent(luces, false);
            l.transform.position = v;
            Light li = l.AddComponent<Light>();
            li.type = LightType.Point; li.range = 8f; li.intensity = 1.1f; li.color = Color.white;
        }
    }

    static void MueblesBanoAlto(Transform b, bool hombres)
    {
        LimSala(b, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", b); g.position = new Vector3(0, y, 0);
        float zl0 = z0 + 0.4f, zl1 = z1 - 0.4f;
        Caja("Meson", g, new Vector3(x1 - 0.55f, y + 0.8f, zl0), new Vector3(x1, y + 0.88f, zl1), M("Granito"));
        Caja("Meson_Base", g, new Vector3(x1 - 0.5f, y, zl0), new Vector3(x1, y + 0.8f, zl1), M("Blanco"));
        Caja("Espejo", g, new Vector3(x1 - 0.02f, y + 1.15f, zl0), new Vector3(x1, y + 2.1f, zl1), M("Espejo"), false);
        for (float z = zl0 + 0.5f; z < zl1 - 0.2f; z += 0.9f)
            Caja("Lavamanos", g, new Vector3(x1 - 0.45f, y + 0.82f, z - 0.2f), new Vector3(x1 - 0.1f, y + 0.9f, z + 0.2f), M("Blanco"), false);
        int cub = hombres ? 3 : 4;
        float cw = 1.05f, prof = 1.45f;
        float zs = hombres ? z1 - 0.1f - cub * cw : z0 + 0.1f;
        for (int k = 0; k <= cub; k++)
            Caja("Division", g, new Vector3(x0, y + 0.15f, zs + k * cw - 0.025f), new Vector3(x0 + prof, y + 1.9f, zs + k * cw + 0.025f), M("PlasticoBeige"));
        for (int k = 0; k < cub; k++)
        {
            float cz = zs + (k + 0.5f) * cw;
            Caja("Frente_Cubiculo", g, new Vector3(x0 + prof - 0.025f, y + 0.15f, zs + k * cw), new Vector3(x0 + prof + 0.025f, y + 1.9f, cz - 0.32f), M("PlasticoBeige"));
            Inodoro(g, new Vector3(x0, y, cz), -90);
        }
        if (hombres)
            for (int k = 0; k < 2; k++)
                Caja("Urinario", g, new Vector3(x0, y + 0.45f, z0 + 0.8f + k * 0.8f), new Vector3(x0 + 0.35f, y + 1.1f, z0 + 1.2f + k * 0.8f), M("Blanco"));
        Basurero(g, new Vector3(x1 - 0.8f, y, hombres ? z0 + 0.35f : z1 - 0.35f), M("PlasticoBeige"), 0.35f, 0.6f);
    }

    static void EscaleraCaracol(Transform g, float cx, float cz, float r, float y)
    {
        Cilindro("Columna_Caracol", g, new Vector3(cx, y + ALTO_PISO / 2f, cz), 0.22f, ALTO_PISO / 2f, M("Metal"));
        const int N = 18;
        float sube = ALTO_PISO / N;
        for (int i = 0; i < N; i++)
        {
            float ang = i * 360f / N;
            float rad = ang * Mathf.Deg2Rad;
            GameObject s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = "Peldano_Caracol";
            s.transform.SetParent(g, false);
            s.transform.position = new Vector3(cx + Mathf.Cos(rad) * r / 2f, y + sube * (i + 1) - 0.04f, cz + Mathf.Sin(rad) * r / 2f);
            s.transform.rotation = Quaternion.Euler(0, -ang, 0);
            s.transform.localScale = new Vector3(r, 0.08f, 0.5f);
            s.GetComponent<MeshRenderer>().sharedMaterial = M("Metal");
            Estatico(s);
            Cilindro("Poste_Caracol", g, new Vector3(cx + Mathf.Cos(rad) * (r - 0.05f), y + sube * (i + 1) + 0.45f, cz + Mathf.Sin(rad) * (r - 0.05f)), 0.04f, 0.45f, M("Metal"));
        }
        Texto("Letrero_Direccion_Carreras", g, "DIRECCIÓN DE CARRERAS", new Vector3(FRENTE_X1 + 0.02f, y + 2.45f, cz), -90, 2.5f, Color.black);
    }
    const float XF_VESTIBULO = 7.0f;

    static void MueblesDireccion(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
        Mesa(g, cx, cz, 1.6f, 0.8f);
        Computadora(g, new Vector3(cx, y + 0.76f, cz + 0.15f), 0);
        Silla(g, new Vector3(cx, y, cz + 0.75f), 0, M("Tela"));
        Silla(g, new Vector3(cx - 0.4f, y, cz - 0.8f), 180, M("Tela"));
        Silla(g, new Vector3(cx + 0.4f, y, cz - 0.8f), 180, M("Tela"));
        Caja("Archivador", g, new Vector3(x0 + 0.05f, y, z1 - 1.6f), new Vector3(x0 + 0.5f, y + 1.3f, z1 - 0.3f), M("Metal"));
        Estante(g, x1 - 0.45f, x1, z0 + 0.3f, z0 + 1.6f, y, 1.9f, -1, true);
        Planta(g, new Vector3(x1 - 0.45f, y, z1 - 0.45f));
    }

    static void MueblesReuniones(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f - 0.2f, L = 4.4f, A = 0.75f;
        Mesa(g, cx, cz - L / 2f + A / 2f, L, A);
        Mesa(g, cx, cz + L / 2f - A / 2f, L, A);
        Mesa(g, cx - L / 2f + A / 2f, cz, A, L - 2 * A);
        Mesa(g, cx + L / 2f - A / 2f, cz, A, L - 2 * A);
        for (int k = 0; k < 4; k++)
        {
            float t = -1.5f + k * 1.0f;
            Silla(g, new Vector3(cx + t, y, cz - L / 2f - 0.4f), 180, M("Tela"));
            Silla(g, new Vector3(cx + t, y, cz + L / 2f + 0.4f), 0, M("Tela"));
            Silla(g, new Vector3(cx - L / 2f - 0.4f, y, cz + t), -90, M("Tela"));
            Silla(g, new Vector3(cx + L / 2f + 0.4f, y, cz + t), 90, M("Tela"));
        }
        float yt = y + ALTO_PISO - LOSA;
        Caja("Proyector_Soporte", g, new Vector3(cx - 0.03f, yt - 0.6f, cz - 0.03f), new Vector3(cx + 0.03f, yt, cz + 0.03f), M("Negro"), false);
        Caja("Proyector", g, new Vector3(cx - 0.2f, yt - 0.75f, cz - 0.17f), new Vector3(cx + 0.2f, yt - 0.6f, cz + 0.17f), M("GrisMedio"), false);
        Caja("Pantalla_Proyeccion", g, new Vector3(x1 - 0.04f, y + 1.0f, cz - 1.5f), new Vector3(x1, y + 2.7f, cz + 1.5f), M("PizarraBlanca"), false);
        Planta(g, new Vector3(x0 + 0.45f, y, z1 - 0.45f));
        Planta(g, new Vector3(x0 + 0.45f, y, z0 + 0.45f));
    }

    static void Aula(Transform p, string numero, float x0, float x1, float z0, float z1, float y, char ladoPuerta, bool pizarraEnXmin)
    {
        float xp = pizarraEnXmin ? x1 - 0.85f : x0 + 0.85f;
        Transform s = Sala(p, "Aula_" + numero, "AULA " + numero, x0, x1, z0, z1, y, Estilo.Muro, Estilo.Muro, P(ladoPuerta, xp, 1.0f));
        LimSala(s, out float ix0, out float ix1, out float iz0, out float iz1, out float iy);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, iy, 0);
        int dir = pizarraEnXmin ? -1 : 1;
        float xf = pizarraEnXmin ? ix0 : ix1;
        float zc = (iz0 + iz1) / 2f;
        Pizarra(g, new Vector3(xf, iy + 1.45f, zc), pizarraEnXmin ? -90 : 90, 3.2f);
        float zPuerta = ladoPuerta == 'N' ? z1 + 0.02f : z0 - 0.02f;
        Texto("Numero_Aula", g, "AULA " + numero, new Vector3(xp, iy + 2.45f, zPuerta), ladoPuerta == 'N' ? 180 : 0, 3.0f, Color.black);
        float xd = xf - dir * 1.3f;
        Mesa(g, xd, zc + 1.2f, 0.7f, 1.3f);
        Silla(g, new Vector3(xf - dir * 0.65f, iy, zc + 1.2f), pizarraEnXmin ? -90 : 90, M("Tela"));
        float yt = iy + ALTO_PISO - LOSA;
        float xpr = xf - dir * 3.2f;
        Caja("Proyector_Soporte", g, new Vector3(xpr - 0.03f, yt - 0.6f, zc - 0.03f), new Vector3(xpr + 0.03f, yt, zc + 0.03f), M("Negro"), false);
        Caja("Proyector", g, new Vector3(xpr - 0.2f, yt - 0.75f, zc - 0.17f), new Vector3(xpr + 0.2f, yt - 0.6f, zc + 0.17f), M("GrisMedio"), false);
        float zpa = ladoPuerta == 'N' ? iz0 + 0.2f : iz1 - 0.2f;
        Caja("Parlante", g, new Vector3(xf - dir * 0.05f - 0.2f, iy + 2.0f, zpa - 0.2f), new Vector3(xf - dir * 0.05f + 0.2f, iy + 2.6f, zpa + 0.2f), M("Negro"), false);
        float margenPuerta = 1.0f, margenMuro = 0.35f;
        float za = ladoPuerta == 'N' ? iz0 + margenMuro : iz0 + margenPuerta;
        float zb = ladoPuerta == 'N' ? iz1 - margenPuerta : iz1 - margenMuro;
        float hueco = Mathf.Max(0.3f, ((zb - za) - 3 * 1.2f) / 2f);
        for (float d = 2.5f; d < (ix1 - ix0) - 0.75f; d += 1.1f)
        {
            float xm = xf - dir * d;
            for (int c = 0; c < 3; c++)
            {
                float zm = za + 0.6f + c * (1.2f + hueco);
                bool ladoPuertaCol = ladoPuerta == 'N' ? c == 2 : c == 0;
                if (ladoPuertaCol && Mathf.Abs(xm - xp) < 1.3f) continue;
                MesaColor(g, xm, zm, 0.5f, 1.2f, M("PlasticoBlanco"), M("Negro"));
                Silla(g, new Vector3(xm - dir * 0.48f, iy, zm - 0.3f), pizarraEnXmin ? 90 : -90, M("AutoAzul"));
                Silla(g, new Vector3(xm - dir * 0.48f, iy, zm + 0.3f), pizarraEnXmin ? 90 : -90, M("AutoAzul"));
            }
        }
        bool fachadaFrente = z0 <= MURO + 0.01f;
        float zcort = fachadaFrente ? MURO + 0.03f : ANCHO - MURO - 0.06f;
        Caja("Cortina_Blanca", g, new Vector3(ix0 + 0.2f, iy + 1.5f, zcort), new Vector3(ix1 - 0.2f, iy + 2.85f, zcort + 0.03f), M("PlasticoBlanco"), false);
    }

    static void Pulsador(Transform p, Vector3 centro, float yaw)
    {
        GameObject a = Colgante("Pulsador_Alarma", p, centro, yaw);
        CajaLocal("Caja", a.transform, new Vector3(0, 0, -0.025f), new Vector3(0.14f, 0.14f, 0.05f), M("Rojo"), false);
        CajaLocal("Vidrio", a.transform, new Vector3(0, 0.01f, -0.052f), new Vector3(0.08f, 0.08f, 0.005f), M("PlasticoBlanco"), false);
    }

    static void MesaColor(Transform p, float cx, float cz, float largo, float fondo, Material tablero, Material patas, float alto = 0.75f)
    {
        Transform g = Grupo("Mesa", p);
        float y = p.position.y;
        Caja("Tablero", g, new Vector3(cx - largo / 2f, y + alto - 0.04f, cz - fondo / 2f), new Vector3(cx + largo / 2f, y + alto, cz + fondo / 2f), tablero);
        foreach (float dx in new float[] { -1, 1 })
            foreach (float dz in new float[] { -1, 1 })
            {
                float x = cx + dx * (largo / 2f - 0.04f), z = cz + dz * (fondo / 2f - 0.04f);
                Caja("Pata", g, new Vector3(x - 0.02f, y, z - 0.02f), new Vector3(x + 0.02f, y + alto - 0.04f, z + 0.02f), patas, false);
            }
        Caja("Travesano", g, new Vector3(cx - largo / 2f + 0.04f, y + alto - 0.12f, cz - fondo / 2f + 0.02f), new Vector3(cx + largo / 2f - 0.04f, y + alto - 0.04f, cz - fondo / 2f + 0.04f), patas, false);
    }

    static void PuertaCerrada(Transform p, bool ejeX, float centro, float c, float y, float ancho)
    {
        Transform g = Grupo("Puerta_Blindex_Cerrada", p);
        float a0 = centro - ancho / 2f, a1 = centro + ancho / 2f;
        Tramo("Marco", g, ejeX, a0 - 0.03f, a0 + 0.03f, c - 0.05f, c + 0.05f, y, y + 2.2f, M("Metal"), false);
        Tramo("Marco", g, ejeX, a1 - 0.03f, a1 + 0.03f, c - 0.05f, c + 0.05f, y, y + 2.2f, M("Metal"), false);
        Tramo("Marco_Sup", g, ejeX, a0, a1, c - 0.05f, c + 0.05f, y + 2.17f, y + 2.23f, M("Metal"), false);
        Tramo("Junta", g, ejeX, centro - 0.01f, centro + 0.01f, c - 0.04f, c + 0.04f, y, y + 2.2f, M("Metal"), false);
        foreach (float t in new float[] { centro - 0.12f, centro + 0.1f })
            Tramo("Tirador", g, ejeX, t, t + 0.02f, c - 0.09f, c + 0.09f, y + 0.8f, y + 1.4f, M("Metal"), false);
    }

    static void EspacioComun(Transform g, float x0, float x1, float z0, float z1, float y)
    {
        g.position = new Vector3(0, y, 0);
        float top = y + ALTO_PISO - LOSA;
        Caja("Pared_Verde", g, new Vector3(x0 - 0.2f, y, z0), new Vector3(x0 - 0.18f, top, z1), M("VerdePared"), false);
        Caja("Pared_Azul", g, new Vector3(x1 + 0.19f, y, z0), new Vector3(x1 + 0.21f, top, z1), M("AzulPared"), false);
        Caja("Zocalo_Guindo", g, new Vector3(x0 - 0.18f, y, z1 - 0.02f), new Vector3(x1 + 0.19f, y + 0.9f, z1), M("GuindoPared"), false);
        float za = z0 + 0.8f, zb = z1 - 0.3f;
        Caja("Meson_Verde", g, new Vector3(x0 - 0.18f, y + 0.72f, za), new Vector3(x0 + 0.35f, y + 0.76f, zb), M("GrisOscuro"));
        Caja("Meson_Azul", g, new Vector3(x1 - 0.35f, y + 0.72f, za), new Vector3(x1 + 0.19f, y + 0.76f, zb), M("GrisOscuro"));
        foreach (float zz in new float[] { za + 0.3f, (za + zb) / 2f, zb - 0.3f })
        {
            Caja("Soporte", g, new Vector3(x0 + 0.25f, y, zz - 0.03f), new Vector3(x0 + 0.3f, y + 0.72f, zz + 0.03f), M("Metal"), false);
            Caja("Soporte", g, new Vector3(x1 - 0.3f, y, zz - 0.03f), new Vector3(x1 - 0.25f, y + 0.72f, zz + 0.03f), M("Metal"), false);
        }
        Banca(g, new Vector3(x0 + 0.85f, y, (za + zb) / 2f), 90, zb - za - 0.4f);
        Banca(g, new Vector3(x1 - 0.85f, y, (za + zb) / 2f), 90, zb - za - 0.4f);
        Banca(g, new Vector3((x0 + x1) / 2f - 0.9f, y, z0 + 2.4f), 90, 2.0f);
        Banca(g, new Vector3((x0 + x1) / 2f + 0.3f, y, z0 + 2.4f), 90, 2.0f);
    }

    static void Ropero(Transform p, float cx, float zMuro, float y)
    {
        Transform g = Grupo("Ropero_Casilleros", p);
        float w = 0.95f, prof = 0.45f, alto = 1.85f;
        Caja("Cuerpo", g, new Vector3(cx - w / 2f, y, zMuro - prof), new Vector3(cx + w / 2f, y + alto, zMuro), M("MetalOscuro"));
        Caja("Tapa", g, new Vector3(cx - w / 2f - 0.01f, y + alto, zMuro - prof - 0.01f), new Vector3(cx + w / 2f + 0.01f, y + alto + 0.03f, zMuro), M("PlasticoBlanco"), false);
        float cw = w / 3f, ch = (alto - 0.15f) / 6f;
        for (int f = 0; f < 6; f++)
            for (int c = 0; c < 3; c++)
            {
                float xa = cx - w / 2f + c * cw, yb = y + 0.12f + f * ch;
                Caja("Puerta", g, new Vector3(xa + 0.015f, yb + 0.015f, zMuro - prof - 0.012f), new Vector3(xa + cw - 0.015f, yb + ch - 0.015f, zMuro - prof), M("GrisOscuro"), false);
                Caja("Cerradura", g, new Vector3(xa + cw - 0.07f, yb + ch / 2f - 0.02f, zMuro - prof - 0.025f), new Vector3(xa + cw - 0.04f, yb + ch / 2f + 0.02f, zMuro - prof - 0.012f), M("Metal"), false);
            }
    }

    static void MueblesCPD(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        for (int k = 0; k < 4; k++)
        {
            float rz = z0 + 0.4f + k * 0.8f;
            Caja("Rack", g, new Vector3(x1 - 0.9f, y, rz), new Vector3(x1 - 0.05f, y + 2.0f, rz + 0.7f), M("Negro"));
            for (int n = 0; n < 6; n++)
                Caja("Led", g, new Vector3(x1 - 0.92f, y + 0.5f + n * 0.22f, rz + 0.1f), new Vector3(x1 - 0.9f, y + 0.53f + n * 0.22f, rz + 0.16f), n % 2 == 0 ? M("LedVerde") : M("LedAzul"), false);
        }
        Mesa(g, x0 + 1.6f, z1 - 1.6f, 1.6f, 0.8f);
        Computadora(g, new Vector3(x0 + 1.6f, y + 0.76f, z1 - 1.75f), 180);
        Silla(g, new Vector3(x0 + 1.6f, y, z1 - 0.95f), 0, M("Tela"));
        Caja("Aire_CPD", g, new Vector3(x0 + 0.05f, y, z0 + 0.3f), new Vector3(x0 + 0.65f, y + 1.8f, z0 + 1.1f), M("PlasticoBlanco"));
    }

    static void MueblesOficinaAdmin(Transform s)
    {
        LimSala(s, out float x0, out float x1, out float z0, out float z1, out float y);
        Transform g = Grupo("Muebles", s); g.position = new Vector3(0, y, 0);
        foreach (float zz in new float[] { z0 + 2.0f, z0 + 4.6f })
        {
            Mesa(g, (x0 + x1) / 2f, zz, 1.6f, 0.8f);
            Computadora(g, new Vector3((x0 + x1) / 2f, y + 0.76f, zz - 0.15f), 0);
            Silla(g, new Vector3((x0 + x1) / 2f, y, zz + 0.65f), 0, M("Tela"));
            Silla(g, new Vector3((x0 + x1) / 2f, y, zz - 0.75f), 180, M("Tela"));
        }
        Caja("Archivador", g, new Vector3(x1 - 0.5f, y, z1 - 2.0f), new Vector3(x1 - 0.05f, y + 1.3f, z1 - 0.1f), M("Metal"));
        Estante(g, x1 - 0.45f, x1, z0 + 0.3f, z0 + 1.5f, y, 2.0f, -1, true);
        Planta(g, new Vector3(x0 + 0.5f, y, z1 - 0.5f));
    }

    static void Terraza(Transform g)
    {
        float y = ALTO_PISO;
        Caja("Pasamanos_Madera", g, new Vector3(-3.18f, y + 1.06f, -0.4f), new Vector3(-3.02f, y + 1.14f, ANCHO + 0.4f), M("Madera"), false);
        Caja("Pasamanos_Madera_a", g, new Vector3(-3.1f, y + 1.06f, -0.48f), new Vector3(-0.8f, y + 1.14f, -0.32f), M("Madera"), false);
        foreach (float[] zz in new[] { new[] { 5.6f, 6.2f }, new[] { 9.8f, 10.4f }, new[] { 15.6f, 16.2f } })
            Caja("Columna_Blanca", g, new Vector3(0.0f, y, zz[0]), new Vector3(0.6f, 2 * ALTO_PISO - LOSA, zz[1]), M("Blanco"));
        foreach (float z in new float[] { 2.8f, 8.0f, 13.0f, 18.4f })
        {
            Banca(g, new Vector3(-1.5f, y, z), 90, 3.0f);
            Banca(g, new Vector3(3.3f, y, z), 90, 3.0f);
        }
        Basurero(g, new Vector3(-2.5f, y, 5.0f), M("Amarillo"));
        Basurero(g, new Vector3(-2.5f, y, 11.2f), M("VerdeBanner"));
        Basurero(g, new Vector3(-2.5f, y, 16.9f), M("Amarillo"));
        Caja("Muro_Mural_Terraza", g, new Vector3(-3.1f, y, ANCHO + 0.15f), new Vector3(P1_FRENTE, 2 * ALTO_PISO - LOSA, ANCHO + 0.45f), M("Blanco"));
        GameObject m = Colgante("Mural_Terraza", g, new Vector3(-0.65f, y + 1.7f, ANCHO + 0.15f), 0);
        CajaLocal("Fondo", m.transform, new Vector3(0, 0, -0.01f), new Vector3(3.6f, 1.8f, 0.02f), M("Negro"), false);
        System.Random r = new System.Random(21);
        for (int k = 0; k < 24; k++)
        {
            float x = -1.6f + (float)r.NextDouble() * 3.2f, yy = -0.75f + (float)r.NextDouble() * 1.5f;
            bool hor = r.Next(2) == 0;
            CajaLocal("Linea", m.transform, new Vector3(x, yy, -0.022f), hor ? new Vector3(0.3f + (float)r.NextDouble() * 0.6f, 0.025f, 0.005f) : new Vector3(0.025f, 0.2f + (float)r.NextDouble() * 0.5f, 0.005f), M("LedVerde"), false);
        }
        TextoLocal(m.transform, "FICCT", new Vector3(0, 0, -0.03f), 2.2f, Color.white);
    }

    static void HallYGaleria(Transform g)
    {
        foreach (float x in new float[] { 1.9f, 3.5f, 5.1f, 6.7f })
            Banca(g, new Vector3(x, 0, 2.75f), 90, 4.2f);
        Basurero(g, new Vector3(7.6f, 0, 5.1f), M("AzulBasurero"));
        Basurero(g, new Vector3(9.0f, 0, 5.1f), M("Rojo"));
        Basurero(g, new Vector3(14.8f, 0, SZ(365) - 0.4f), M("AzulBasurero"));
        Basurero(g, new Vector3(SX(535) - 0.35f, 0, SZ(345) - 0.45f), M("Rojo"));
        Basurero(g, new Vector3(XB(26.4f), 0, 4.6f), M("AzulBasurero"));
        Basurero(g, new Vector3(XB(34.6f), 0, 4.6f), M("Rojo"));
        Basurero(g, new Vector3(XB(43.9f), 0, 4.7f), M("AzulBasurero"));

        float xc = SX(535);
        TV(g, new Vector3(xc, 2.72f, ZB(8.65f)), 90, 1.1f);
        Corcho(g, new Vector3(xc, 1.55f, ZB(6.83f)), 90, 0.75f, 1.35f);

        float xb = SX(105);
        Pizarra(g, new Vector3(xb, 1.5f, ZB(13.45f)), 90, 2.1f);
        Caja("Aire_Acondicionado", g, new Vector3(xb - 0.6f, 0, 6.0f), new Vector3(xb, 1.7f, 6.8f), M("PlasticoBlanco"));
        for (float yy = 0.3f; yy < 1.0f; yy += 0.12f)
            Caja("Rejilla_AC", g, new Vector3(xb - 0.62f, yy, 6.1f), new Vector3(xb - 0.6f, yy + 0.05f, 6.7f), M("GrisMedio"), false);
        Caja("Cajas_Carton", g, new Vector3(xb - 0.6f, 0, 5.3f), new Vector3(xb - 0.05f, 0.6f, 5.9f), M("Corcho"));
        Caja("Armario", g, new Vector3(xb - 0.55f, 0, ANCHO - 1.25f), new Vector3(xb, 1.9f, ANCHO - 0.3f), M("PlasticoBeige"));
        Caja("Tubo_Rojo_Vertical", g, new Vector3(xb - 0.1f, 0, 7.2f), new Vector3(xb, ALTO_PISO - LOSA, 7.3f), M("RojoTubo"), false);
        Banca(g, new Vector3(PASILLO_X0 + 0.45f, 0, ZB(9.4f)), 90, 2.0f);
        TV(g, new Vector3(12.2f, 2.75f, SZ(365) - 0.01f), 0, 1.0f);

        GabineteIncendio(g, new Vector3(BANCAS_X + 0.25f, 1.3f, 5.85f), -90);
        GabineteIncendio(g, new Vector3(PASILLO_X0, 1.3f, ZB(8.0f)), -90);

        float yt = ALTO_PISO - LOSA - 0.12f;
        Caja("Tuberia_Roja", g, new Vector3(0.5f, yt, 4.95f), new Vector3(SX(105), yt + 0.1f, 5.05f), M("RojoTubo"), false);
        Caja("Tuberia_Roja_Pasillo", g, new Vector3(SX(105) - 0.15f, yt, 5.05f), new Vector3(SX(105) - 0.05f, yt + 0.1f, ANCHO - MURO), M("RojoTubo"), false);

        for (float x = 2; x < LARGO - 1; x += 4)
            foreach (float z in new float[] { 1.6f, 3.6f, 6.6f, 9.0f, 11.4f, 13.8f, 16.2f, 18.6f })
            {
                bool vacio = x > VACIO_X0 - 0.4f && x < VACIO_X1 + 0.4f && z > VACIO_Z0 - 0.4f && z < VACIO_Z1 + 0.4f;
                bool nucleo = x > ASC_X0 - 0.6f && x < ASC_X1 + 0.6f && z > ASC_Z0 - 0.6f && z < ASC_Z1 + 0.6f;
                bool salas = z > 5.2f && x > SX(535) - 0.2f && (x < PASILLO_X0 - 0.2f || x > SX(105) - 0.3f);
                bool escalera = x > ESC_X0 - 0.3f && x < ESC_X1 + 0.3f && z > ESC_Z0 - 0.4f;
                if (vacio || nucleo || salas || escalera) continue;
                Caja("Lampara", g, new Vector3(x - 0.3f, yt + 0.07f, z - 0.3f), new Vector3(x + 0.3f, yt + 0.12f, z + 0.3f), M("LuzTecho"), false);
            }

        Banner(g, new Vector3(XB(30.3f) + 0.6f, 0, SZ(190) - 0.03f), "INGENIERÍA\nINFORMÁTICA", M("AutoAzul"));
        Banner(g, new Vector3(XB(37.7f), 0, SZ(190) - 0.03f), "REDES Y\nTELECOM.", M("Rojo"));
        Banner(g, new Vector3(XB(25.9f) + 0.4f, 0, SZ(190) - 0.03f), "INGENIERÍA\nEN SISTEMAS", M("VerdeBanner"));

        Transform luces = Grupo("Luces_Normales_PB", g);
        float XBIB = (SX(440) + SX(325)) / 2f, XRED = (SX(320) + SX(232)) / 2f, XDES = (SX(227) + PASILLO_X0) / 2f;
        Vector3[] pl = { new Vector3(4, 2.9f, 3), new Vector3(12, 2.9f, 9.5f), new Vector3(20, 2.9f, 2.5f), new Vector3(30, 2.9f, 2.5f), new Vector3(40, 2.9f, 2.5f), new Vector3(50, 2.9f, 2.5f),
                         new Vector3(23.3f, 2.9f, 12f), new Vector3(PASILLO_X0 + 1.5f, 2.9f, 9f), new Vector3(PASILLO_X0 + 1.5f, 2.9f, 17f),
                         new Vector3(XBIB, 2.9f, 9f), new Vector3(XBIB, 2.9f, 17f), new Vector3(XRED, 2.9f, 9f), new Vector3(XRED, 2.9f, 17f),
                         new Vector3(XDES, 2.9f, 12f), new Vector3(XDES, 2.9f, 18f), new Vector3(27.6f, 2.9f, 9f), new Vector3(27.6f, 2.9f, 17f), new Vector3(13.5f, 2.9f, 17.5f), new Vector3(60, 2.9f, 2.5f) };
        foreach (Vector3 v in pl)
        {
            GameObject l = new GameObject("Luz_Normal");
            l.transform.SetParent(luces, false);
            l.transform.position = v;
            Light li = l.AddComponent<Light>();
            li.type = LightType.Point;
            li.range = 9f;
            li.intensity = 1.2f;
            li.color = Color.white;
        }
    }

    static void Estacionamiento(Transform p)
    {
        Transform g = Grupo("Estacionamiento", p);
        Material[] colores = { M("AutoBlanco"), M("AutoGris"), M("AutoRojo"), M("AutoNegro"), M("AutoBlanco"), M("AutoPlata"), M("AutoAzul"), M("AutoBlanco") };
        int c = 0;
        int[] conAuto = { 1, 3, 4, 9 };
        for (int k = 0; k < 16; k++)
        {
            float cx = 2 + 2.8f * k + 1.4f;
            if (cx > 46) break;
            Caja("Tope", g, new Vector3(cx - 0.8f, 0, -1.25f), new Vector3(cx + 0.8f, 0.12f, -1.05f), M("Amarillo"));
            if (k == 14)
                Caja("Parqueo_Discapacitados", g, new Vector3(cx - 1.35f, 0, -5.5f), new Vector3(cx + 1.35f, 0.01f, -0.8f), M("AzulBasurero"), false);
            if (System.Array.IndexOf(conAuto, k) >= 0)
                Auto(g, new Vector3(cx, 0, -3.4f), 90, colores[c++ % colores.Length]);
        }
        TechoParqueo(g, 4f, 26f, -12.6f, -9.6f, 2.6f);
        TechoParqueo(g, 30f, 46f, -13.4f, -10.4f, 2.6f);
        foreach (float x in new float[] { 8f, 15f, 22f })
            BancaPlaza(g, new Vector3(x, 0, -11.1f), 180);
        foreach (float x in new float[] { 33.5f, 38f, 42.5f })
            BancaPlaza(g, new Vector3(x, 0, -11.9f), 180);
        TechoParqueo(g, 47.6f, 50.0f, -11.5f, -1.2f, 2.4f);
        Moto(g, new Vector3(48.8f, 0, -4.0f), 0, M("AutoRojo"));
        Moto(g, new Vector3(48.8f, 0, -5.4f), 0, M("Negro"));
    }

    static void Auto(Transform p, Vector3 pos, float yaw, Material color)
    {
        GameObject a = new GameObject("Auto");
        a.transform.SetParent(p, false);
        a.transform.position = pos;
        a.transform.rotation = Quaternion.Euler(0, yaw, 0);
        Transform t = a.transform;
        CajaLocal("Carroceria", t, new Vector3(0, 0.6f, 0), new Vector3(4.3f, 0.65f, 1.8f), color);
        CajaLocal("Cabina", t, new Vector3(-0.2f, 1.18f, 0), new Vector3(2.3f, 0.55f, 1.62f), M("VidrioAuto"), false);
        CajaLocal("Techo", t, new Vector3(-0.2f, 1.47f, 0), new Vector3(2.0f, 0.05f, 1.5f), color, false);
        CajaLocal("Faro_I", t, new Vector3(2.15f, 0.7f, -0.6f), new Vector3(0.03f, 0.15f, 0.35f), M("LuzTecho"), false);
        CajaLocal("Faro_D", t, new Vector3(2.15f, 0.7f, 0.6f), new Vector3(0.03f, 0.15f, 0.35f), M("LuzTecho"), false);
        CajaLocal("Stop_I", t, new Vector3(-2.15f, 0.75f, -0.65f), new Vector3(0.03f, 0.12f, 0.3f), M("Rojo"), false);
        CajaLocal("Stop_D", t, new Vector3(-2.15f, 0.75f, 0.65f), new Vector3(0.03f, 0.12f, 0.3f), M("Rojo"), false);
        foreach (float wx in new float[] { -1.35f, 1.35f })
            foreach (float wz in new float[] { -0.82f, 0.82f })
            {
                GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = "Llanta";
                Object.DestroyImmediate(w.GetComponent<Collider>());
                w.transform.SetParent(t, false);
                w.transform.localPosition = new Vector3(wx, 0.33f, wz);
                w.transform.localRotation = Quaternion.Euler(90, 0, 0);
                w.transform.localScale = new Vector3(0.66f, 0.12f, 0.66f);
                w.GetComponent<MeshRenderer>().sharedMaterial = M("Llanta");
                Estatico(w);
            }
    }

    static void Moto(Transform p, Vector3 pos, float yaw, Material color)
    {
        GameObject a = new GameObject("Moto");
        a.transform.SetParent(p, false);
        a.transform.position = pos;
        a.transform.rotation = Quaternion.Euler(0, yaw, 0);
        Transform t = a.transform;
        CajaLocal("Cuerpo", t, new Vector3(0, 0.65f, 0), new Vector3(1.1f, 0.35f, 0.28f), color);
        CajaLocal("Asiento", t, new Vector3(-0.2f, 0.88f, 0), new Vector3(0.6f, 0.1f, 0.26f), M("Negro"), false);
        CajaLocal("Manubrio", t, new Vector3(0.6f, 1.05f, 0), new Vector3(0.05f, 0.05f, 0.7f), M("Metal"), false);
        CajaLocal("Horquilla", t, new Vector3(0.62f, 0.65f, 0), new Vector3(0.06f, 0.8f, 0.06f), M("Metal"), false);
        foreach (float wx in new float[] { -0.62f, 0.68f })
        {
            GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            w.name = "Rueda";
            Object.DestroyImmediate(w.GetComponent<Collider>());
            w.transform.SetParent(t, false);
            w.transform.localPosition = new Vector3(wx, 0.3f, 0);
            w.transform.localRotation = Quaternion.Euler(90, 0, 0);
            w.transform.localScale = new Vector3(0.6f, 0.05f, 0.6f);
            w.GetComponent<MeshRenderer>().sharedMaterial = M("Llanta");
            Estatico(w);
        }
    }

    static void BancaPlaza(Transform p, Vector3 pos, float yaw)
    {
        GameObject g = new GameObject("Banca_Plaza");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Colision", g.transform, new Vector3(0, 0.23f, 0), new Vector3(1.8f, 0.46f, 0.5f), M("Madera"), true).GetComponent<MeshRenderer>().enabled = false;
        for (int k = 0; k < 4; k++)
            CajaLocal("Liston_Asiento", g.transform, new Vector3(0, 0.44f, -0.18f + k * 0.11f), new Vector3(1.8f, 0.035f, 0.09f), M("Madera"), false);
        for (int k = 0; k < 3; k++)
            CajaLocal("Liston_Respaldo", g.transform, new Vector3(0, 0.6f + k * 0.12f, 0.26f), new Vector3(1.8f, 0.09f, 0.035f), M("Madera"), false);
        foreach (float x in new float[] { -0.75f, 0.75f })
        {
            CajaLocal("Pata", g.transform, new Vector3(x, 0.21f, -0.1f), new Vector3(0.05f, 0.42f, 0.05f), M("MetalOscuro"), false);
            CajaLocal("Pata_Tras", g.transform, new Vector3(x, 0.45f, 0.24f), new Vector3(0.05f, 0.9f, 0.05f), M("MetalOscuro"), false);
            CajaLocal("Brazo", g.transform, new Vector3(x, 0.62f, 0.02f), new Vector3(0.05f, 0.04f, 0.5f), M("MetalOscuro"), false);
        }
    }

    static void TechoParqueo(Transform p, float x0, float x1, float z0, float z1, float h)
    {
        Transform g = Grupo("Techo_Parqueo", p);
        Caja("Cubierta", g, new Vector3(x0, h, z0), new Vector3(x1, h + 0.08f, z1), M("TechoAzul"));
        bool largoEnX = (x1 - x0) >= (z1 - z0);
        float a0 = largoEnX ? x0 : z0, a1 = largoEnX ? x1 : z1, b0 = largoEnX ? z0 : x0, b1 = largoEnX ? z1 : x1;
        Tramo("Viga_1", g, largoEnX, a0, a1, b0 + 0.3f, b0 + 0.42f, h - 0.15f, h, M("Metal"), false);
        Tramo("Viga_2", g, largoEnX, a0, a1, b1 - 0.42f, b1 - 0.3f, h - 0.15f, h, M("Metal"), false);
        int n = Mathf.Max(1, Mathf.RoundToInt((a1 - a0 - 0.6f) / 5f));
        for (int i = 0; i <= n; i++)
        {
            float t = Mathf.Lerp(a0 + 0.3f, a1 - 0.3f, (float)i / n);
            Tramo("Poste", g, largoEnX, t - 0.06f, t + 0.06f, b0 + 0.3f, b0 + 0.42f, 0, h, M("Metal"), true);
            Tramo("Poste", g, largoEnX, t - 0.06f, t + 0.06f, b1 - 0.42f, b1 - 0.3f, 0, h, M("Metal"), true);
        }
    }

    static void Silla(Transform p, Vector3 pos, float yaw, Material m)
    {
        GameObject s = new GameObject("Silla");
        s.transform.SetParent(p, false);
        s.transform.position = pos;
        s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Asiento", s.transform, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.45f), m);
        CajaLocal("Respaldo", s.transform, new Vector3(0, 0.72f, 0.2f), new Vector3(0.45f, 0.45f, 0.04f), m, false);
        foreach (float dx in new float[] { -0.19f, 0.19f })
            foreach (float dz in new float[] { -0.19f, 0.19f })
                CajaLocal("Pata", s.transform, new Vector3(dx, 0.22f, dz), new Vector3(0.03f, 0.44f, 0.03f), M("Metal"), false);
    }

    static void Mesa(Transform p, float cx, float cz, float largo, float fondo, float alto = 0.76f)
    {
        Transform g = Grupo("Mesa", p);
        float y = p.position.y;
        Caja("Tablero", g, new Vector3(cx - largo / 2f, y + alto - 0.05f, cz - fondo / 2f), new Vector3(cx + largo / 2f, y + alto, cz + fondo / 2f), M("Madera"));
        foreach (float dx in new float[] { -1, 1 })
            foreach (float dz in new float[] { -1, 1 })
            {
                float x = cx + dx * (largo / 2f - 0.06f), z = cz + dz * (fondo / 2f - 0.06f);
                Caja("Pata", g, new Vector3(x - 0.025f, y, z - 0.025f), new Vector3(x + 0.025f, y + alto - 0.05f, z + 0.025f), M("Metal"), false);
            }
    }

    static void Computadora(Transform p, Vector3 pos, float yaw)
    {
        GameObject c = new GameObject("Computadora");
        c.transform.SetParent(p, false);
        c.transform.position = pos;
        c.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Pantalla", c.transform, new Vector3(0, 0.3f, 0.05f), new Vector3(0.55f, 0.34f, 0.03f), M("Negro"), false);
        CajaLocal("Brillo", c.transform, new Vector3(0, 0.3f, 0.034f), new Vector3(0.5f, 0.29f, 0.005f), M("PantallaOn"), false);
        CajaLocal("Base", c.transform, new Vector3(0, 0.07f, 0.1f), new Vector3(0.06f, 0.14f, 0.04f), M("Negro"), false);
        CajaLocal("Pie", c.transform, new Vector3(0, 0.01f, 0.1f), new Vector3(0.22f, 0.02f, 0.16f), M("Negro"), false);
        CajaLocal("Teclado", c.transform, new Vector3(0, 0.01f, -0.22f), new Vector3(0.44f, 0.02f, 0.14f), M("Negro"), false);
        CajaLocal("CPU", c.transform, new Vector3(0.42f, 0.2f, 0.05f), new Vector3(0.18f, 0.4f, 0.4f), M("Negro"), false);
    }

    static void Estante(Transform p, float x0, float x1, float z0, float z1, float y, float alto, int lado, bool pocos)
    {
        Transform g = Grupo("Estante", p);
        bool largoEnZ = (z1 - z0) > (x1 - x0);
        Caja("Lateral_1", g, largoEnZ ? new Vector3(x0, y, z0) : new Vector3(x0, y, z0), largoEnZ ? new Vector3(x1, y + alto, z0 + 0.03f) : new Vector3(x0 + 0.03f, y + alto, z1), M("Madera"));
        Caja("Lateral_2", g, largoEnZ ? new Vector3(x0, y, z1 - 0.03f) : new Vector3(x1 - 0.03f, y, z0), largoEnZ ? new Vector3(x1, y + alto, z1) : new Vector3(x1, y + alto, z1), M("Madera"));
        float xm = (x0 + x1) / 2f, zm = (z0 + z1) / 2f;
        Caja("Fondo", g, largoEnZ ? new Vector3(xm - 0.01f, y, z0) : new Vector3(x0, y, zm - 0.01f), largoEnZ ? new Vector3(xm + 0.01f, y + alto, z1) : new Vector3(x1, y + alto, zm + 0.01f), M("Madera"));
        int niveles = Mathf.Max(3, Mathf.RoundToInt(alto / 0.4f));
        for (int n = 0; n <= niveles; n++)
        {
            float yy = y + n * (alto - 0.03f) / niveles;
            Caja("Repisa", g, new Vector3(x0, yy, z0), new Vector3(x1, yy + 0.025f, z1), M("Madera"), false);
            if (n == niveles) break;
            float a0 = largoEnZ ? z0 + 0.04f : x0 + 0.04f, a1 = largoEnZ ? z1 - 0.04f : x1 - 0.04f;
            int[] caras = lado == 0 ? new[] { 1, -1 } : new[] { lado };
            foreach (int cara in caras)
            {
                bool frente = cara > 0;
                float c0, c1;
                if (largoEnZ) { c0 = frente ? xm + 0.01f : x0 + 0.02f; c1 = frente ? x1 - 0.02f : xm - 0.01f; }
                else { c0 = frente ? zm + 0.01f : z0 + 0.02f; c1 = frente ? z1 - 0.02f : zm - 0.01f; }
                float a = a0;
                while (a < a1 - 0.05f)
                {
                    float w = pocos ? 0.15f + (float)azar.NextDouble() * 0.25f : 0.08f + (float)azar.NextDouble() * 0.18f;
                    float h = 0.2f + (float)azar.NextDouble() * 0.12f;
                    float b = Mathf.Min(a + w, a1);
                    Material mc = M("Libro" + azar.Next(6));
                    if (largoEnZ) Caja("Libros", g, new Vector3(c0, yy + 0.025f, a), new Vector3(c1, yy + 0.025f + h, b - 0.01f), mc, false);
                    else Caja("Libros", g, new Vector3(a, yy + 0.025f, c0), new Vector3(b - 0.01f, yy + 0.025f + h, c1), mc, false);
                    a = b + (pocos ? 0.08f : 0.0f);
                }
            }
        }
    }

    static void Productos(Transform p, float x0, float x1, float z0, float z1, float y, int tipo)
    {
        float x = x0;
        while (x < x1 - 0.05f)
        {
            float w = 0.06f + (float)azar.NextDouble() * 0.1f;
            float h = tipo == 3 ? 0.25f : 0.08f + (float)azar.NextDouble() * 0.18f;
            Caja("Producto", p, new Vector3(x, y, z0), new Vector3(Mathf.Min(x + w, x1), y + h, z1), M("Libro" + azar.Next(6)), false);
            x += w + 0.02f;
        }
    }

    static void Sofa(Transform p, Vector3 pos, float yaw, float largo)
    {
        GameObject s = new GameObject("Sofa");
        s.transform.SetParent(p, false);
        s.transform.position = pos;
        s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Base", s.transform, new Vector3(0, 0.22f, 0), new Vector3(largo, 0.44f, 0.85f), M("Tela"));
        CajaLocal("Respaldo", s.transform, new Vector3(0, 0.62f, 0.33f), new Vector3(largo, 0.5f, 0.2f), M("Tela"), false);
        CajaLocal("Brazo_1", s.transform, new Vector3(-largo / 2f + 0.1f, 0.55f, 0), new Vector3(0.2f, 0.3f, 0.85f), M("Tela"), false);
        CajaLocal("Brazo_2", s.transform, new Vector3(largo / 2f - 0.1f, 0.55f, 0), new Vector3(0.2f, 0.3f, 0.85f), M("Tela"), false);
    }

    static void Casilleros(Transform p, float xMuro, float z0, float z1, float y, int filas, int cols)
    {
        Transform g = Grupo("Casilleros", p);
        float prof = 0.45f, alto = 1.9f, w = (z1 - z0) / cols, h = alto / filas;
        Caja("Cuerpo", g, new Vector3(xMuro - prof, y, z0), new Vector3(xMuro, y + alto, z1), M("Metal"));
        for (int f = 0; f < filas; f++)
            for (int c = 0; c < cols; c++)
            {
                float za = z0 + c * w, yb = y + f * h;
                Caja("Puerta_Casillero", g, new Vector3(xMuro - prof - 0.015f, yb + 0.03f, za + 0.03f), new Vector3(xMuro - prof, yb + h - 0.03f, za + w - 0.03f), (f + c) % 2 == 0 ? M("AutoAzul") : M("GrisMedio"), false);
                Caja("Manija", g, new Vector3(xMuro - prof - 0.035f, yb + h / 2f - 0.05f, za + w - 0.12f), new Vector3(xMuro - prof - 0.015f, yb + h / 2f + 0.05f, za + w - 0.09f), M("Negro"), false);
                for (int r = 0; r < 3; r++)
                    Caja("Ventilacion", g, new Vector3(xMuro - prof - 0.02f, yb + h - 0.12f - r * 0.03f, za + 0.12f), new Vector3(xMuro - prof - 0.015f, yb + h - 0.11f - r * 0.03f, za + w - 0.2f), M("Negro"), false);
            }
    }

    static void CasillerosSur(Transform p, float x0, float x1, float zMuro, float y, int filas, int cols)
    {
        Transform g = Grupo("Casilleros", p);
        float prof = 0.45f, alto = 1.9f, w = (x1 - x0) / cols, h = alto / filas;
        Caja("Cuerpo", g, new Vector3(x0, y, zMuro), new Vector3(x1, y + alto, zMuro + prof), M("Metal"));
        for (int f = 0; f < filas; f++)
            for (int c = 0; c < cols; c++)
            {
                float xa = x0 + c * w, yb = y + f * h;
                Caja("Puerta_Casillero", g, new Vector3(xa + 0.03f, yb + 0.03f, zMuro + prof), new Vector3(xa + w - 0.03f, yb + h - 0.03f, zMuro + prof + 0.015f), (f + c) % 2 == 0 ? M("AutoAzul") : M("GrisMedio"), false);
                Caja("Manija", g, new Vector3(xa + w - 0.12f, yb + h / 2f - 0.05f, zMuro + prof + 0.015f), new Vector3(xa + w - 0.09f, yb + h / 2f + 0.05f, zMuro + prof + 0.035f), M("Negro"), false);
                for (int r = 0; r < 3; r++)
                    Caja("Ventilacion", g, new Vector3(xa + 0.12f, yb + h - 0.12f - r * 0.03f, zMuro + prof + 0.015f), new Vector3(xa + w - 0.2f, yb + h - 0.11f - r * 0.03f, zMuro + prof + 0.02f), M("Negro"), false);
            }
    }

    static void Impresora(Transform p, Vector3 pos)
    {
        Caja("Impresora", p, pos + new Vector3(-0.25f, 0, -0.2f), pos + new Vector3(0.25f, 0.22f, 0.2f), M("PlasticoBlanco"), false);
        Caja("Impresora_Bandeja", p, pos + new Vector3(-0.18f, 0.22f, -0.12f), pos + new Vector3(0.18f, 0.24f, 0.12f), M("GrisMedio"), false);
        Caja("Impresora_Hoja", p, pos + new Vector3(-0.1f, 0.24f, -0.14f), pos + new Vector3(0.1f, 0.245f, 0.14f), M("Blanco"), false);
    }

    static void PinoNavidad(Transform p, Vector3 pos)
    {
        Transform g = Grupo("Pino_Navidad", p);
        Cilindro("Maceta", g, pos + new Vector3(0, 0.15f, 0), 0.45f, 0.15f, M("Rojo"));
        Cilindro("Tronco", g, pos + new Vector3(0, 0.38f, 0), 0.1f, 0.1f, M("Tronco"));
        float[] radio = { 0.95f, 0.75f, 0.55f, 0.32f };
        for (int k = 0; k < radio.Length; k++)
            Cilindro("Ramas", g, pos + new Vector3(0, 0.6f + k * 0.26f, 0), radio[k], 0.14f, M("Hojas2"));
        Caja("Estrella", g, pos + new Vector3(-0.07f, 1.5f, -0.07f), pos + new Vector3(0.07f, 1.64f, 0.07f), M("Amarillo"), false);
        System.Random r = new System.Random(7);
        Material[] bolas = { M("Rojo"), M("Amarillo"), M("AutoAzul"), M("PlasticoBlanco") };
        for (int k = 0; k < 14; k++)
        {
            int nivel = k % 4;
            float ang = k * 2.4f, rr = radio[nivel] / 2f + 0.02f;
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Esfera";
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(g, false);
            b.transform.position = pos + new Vector3(Mathf.Cos(ang) * rr, 0.55f + nivel * 0.26f, Mathf.Sin(ang) * rr);
            b.transform.localScale = Vector3.one * 0.07f;
            b.GetComponent<MeshRenderer>().sharedMaterial = bolas[r.Next(bolas.Length)];
            Estatico(b);
        }
    }

    static void Inodoro(Transform p, Vector3 posPared, float yaw)
    {
        GameObject s = new GameObject("Inodoro");
        s.transform.SetParent(p, false);
        s.transform.position = posPared;
        s.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Taza", s.transform, new Vector3(0, 0.2f, -0.45f), new Vector3(0.38f, 0.4f, 0.55f), M("Blanco"));
        CajaLocal("Tanque", s.transform, new Vector3(0, 0.6f, -0.12f), new Vector3(0.42f, 0.38f, 0.18f), M("Blanco"), false);
        CajaLocal("Tapa", s.transform, new Vector3(0, 0.42f, -0.47f), new Vector3(0.36f, 0.03f, 0.48f), M("PlasticoBlanco"), false);
    }

    static void Planta(Transform p, Vector3 pos)
    {
        Cilindro("Maceta", p, pos + new Vector3(0, 0.22f, 0), 0.4f, 0.22f, M("Terracota"));
        GameObject h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        h.name = "Planta";
        Object.DestroyImmediate(h.GetComponent<Collider>());
        h.transform.SetParent(p, false);
        h.transform.position = pos + new Vector3(0, 0.85f, 0);
        h.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
        h.GetComponent<MeshRenderer>().sharedMaterial = M("Hojas2");
        Estatico(h);
    }

    static GameObject Colgante(string n, Transform p, Vector3 centro, float yaw)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.position = centro;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        return g;
    }

    static void TV(Transform p, Vector3 centro, float yaw, float ancho)
    {
        GameObject g = Colgante("TV", p, centro, yaw);
        CajaLocal("Marco", g.transform, new Vector3(0, 0, -0.04f), new Vector3(ancho, ancho * 0.58f, 0.06f), M("Negro"), false);
        CajaLocal("Pantalla", g.transform, new Vector3(0, 0, -0.072f), new Vector3(ancho * 0.94f, ancho * 0.52f, 0.005f), M("PantallaOn"), false);
    }

    static void Pizarra(Transform p, Vector3 centro, float yaw, float ancho)
    {
        GameObject g = Colgante("Pizarra", p, centro, yaw);
        CajaLocal("Marco", g.transform, new Vector3(0, 0, -0.02f), new Vector3(ancho + 0.06f, 1.26f, 0.03f), M("Metal"), false);
        CajaLocal("Blanco", g.transform, new Vector3(0, 0, -0.036f), new Vector3(ancho, 1.2f, 0.005f), M("PizarraBlanca"), false);
        CajaLocal("Bandeja", g.transform, new Vector3(0, -0.64f, -0.06f), new Vector3(ancho * 0.6f, 0.03f, 0.08f), M("Metal"), false);
    }

    static void Corcho(Transform p, Vector3 centro, float yaw, float ancho, float alto)
    {
        GameObject g = Colgante("Corcho", p, centro, yaw);
        CajaLocal("Marco", g.transform, new Vector3(0, 0, -0.02f), new Vector3(ancho + 0.06f, alto + 0.06f, 0.03f), M("MaderaOscura"), false);
        CajaLocal("Corcho", g.transform, new Vector3(0, 0, -0.036f), new Vector3(ancho, alto, 0.005f), M("Corcho"), false);
        for (int k = 0; k < 4; k++)
            CajaLocal("Hoja", g.transform, new Vector3(-ancho / 3f + (k % 2) * ancho / 2.2f, alto / 5f - (k / 2) * alto / 2.4f, -0.04f), new Vector3(0.21f, 0.29f, 0.003f), M("PlasticoBlanco"), false);
    }

    static void GabineteIncendio(Transform p, Vector3 centro, float yaw)
    {
        GameObject g = Colgante("Gabinete_Incendio", p, centro, yaw);
        CajaLocal("Caja", g.transform, new Vector3(0, 0, -0.1f), new Vector3(0.65f, 0.85f, 0.2f), M("RojoTubo"));
        CajaLocal("Vidrio", g.transform, new Vector3(0, 0.05f, -0.201f), new Vector3(0.5f, 0.6f, 0.005f), M("Vidrio"), false);
    }

    static void Banner(Transform p, Vector3 basePos, string texto, Material color)
    {
        GameObject g = Colgante("Banner", p, basePos + new Vector3(0, 1.75f, 0), 0);
        CajaLocal("Lona", g.transform, Vector3.zero, new Vector3(1.3f, 2.1f, 0.02f), color, false);
        TextoLocal(g.transform, texto, new Vector3(0, 0.6f, -0.015f), 1.6f, Color.white);
    }

    static void TextoLocal(Transform p, string texto, Vector3 pos, float tam, Color color)
    {
        GameObject t = new GameObject("Texto");
        t.transform.SetParent(p, false);
        t.transform.localPosition = pos;
        TextMeshPro tmp = t.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = tam;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(3.2f, 1f);
    }

    static void Cilindro(string n, Transform p, Vector3 centro, float diametro, float medioAlto, Material m)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        c.name = n;
        c.transform.SetParent(p, false);
        c.transform.position = centro;
        c.transform.localScale = new Vector3(diametro, medioAlto, diametro);
        c.GetComponent<MeshRenderer>().sharedMaterial = m;
        Estatico(c);
    }

    static void BancaConcreto(Transform p, Vector3 pos, float yaw, float largo)
    {
        GameObject g = new GameObject("Banca_Concreto");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Base", g.transform, new Vector3(0, 0.2f, 0), new Vector3(largo, 0.4f, 0.45f), M("Concreto"));
        CajaLocal("Asiento", g.transform, new Vector3(0, 0.43f, 0), new Vector3(largo + 0.05f, 0.06f, 0.5f), M("Terracota"), false);
    }

    static void Toldo(Transform p, Vector3 c, float lado)
    {
        Transform g = Grupo("Toldo", p);
        float h = lado / 2f;
        foreach (float dx in new float[] { -1, 1 })
            foreach (float dz in new float[] { -1, 1 })
                Caja("Poste", g, new Vector3(c.x + dx * h - 0.04f, 0, c.z + dz * h - 0.04f), new Vector3(c.x + dx * h + 0.04f, 2.3f, c.z + dz * h + 0.04f), M("Metal"));
        Malla("Toldo_" + Mathf.RoundToInt(c.x) + "_" + Mathf.RoundToInt(c.z), g, TechoCuatroAguas(c.x - h - 0.2f, c.x + h + 0.2f, c.z - h - 0.2f, c.z + h + 0.2f, 2.3f, 1.0f), M("Lona"));
        Mesa(g, c.x, c.z, 2.0f, 0.9f);
        Banca(g, new Vector3(c.x, 0, c.z - 0.85f), 0, 2.0f);
        Banca(g, new Vector3(c.x, 0, c.z + 0.85f), 180, 2.0f);
    }

    static void Palmera(Transform p, Vector3 pos)
    {
        GameObject g = new GameObject("Palmera");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        GameObject tronco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tronco.name = "Tronco";
        tronco.transform.SetParent(g.transform, false);
        tronco.transform.localPosition = new Vector3(0, 3.5f, 0);
        tronco.transform.localScale = new Vector3(0.32f, 3.5f, 0.32f);
        tronco.GetComponent<MeshRenderer>().sharedMaterial = M("Tronco");
        Estatico(tronco);
        for (int k = 0; k < 8; k++)
        {
            GameObject piv = new GameObject("Hoja");
            piv.transform.SetParent(g.transform, false);
            piv.transform.localPosition = new Vector3(0, 7f, 0);
            piv.transform.localRotation = Quaternion.Euler(28 + (k % 2) * 12, k * 45f, 0);
            CajaLocal("Fronda", piv.transform, new Vector3(0, 0, 1.4f), new Vector3(0.5f, 0.04f, 2.8f), M("Hojas"), false);
        }
    }

    static int contSup = 0;
    static void Superficie(string n, Transform p, float x0, float z0, float x1, float z1, float y, Material m, float tile)
    {
        Mesh mesh = new Mesh { name = n };
        Vector3[] v = { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };
        Vector2[] uv = new Vector2[4];
        for (int i = 0; i < 4; i++) uv[i] = new Vector2(v[i].x / tile, v[i].z / tile);
        mesh.vertices = v;
        mesh.uv = uv;
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.RecalculateBounds();
        Malla("Sup_" + (contSup++) + "_" + n, p, mesh, m);
    }

    static Texture2D TexturaProc(string nombre, int w, int h, System.Func<int, int, Color> f)
    {
        Carpeta(CARPETA + "/Texturas");
        string ruta = CARPETA + "/Texturas/" + nombre + ".png";
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                tex.SetPixel(x, y, f(x, y));
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (ti != null)
        {
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Texture2D TexBaldosa()
    {
        System.Random r = new System.Random(3);
        return TexturaProc("Baldosa", 64, 64, (x, y) =>
        {
            if (x < 1 || y < 1 || x > 62 || y > 62) return new Color(0.66f, 0.66f, 0.65f);
            float n = 0.86f + (float)r.NextDouble() * 0.03f;
            return new Color(n, n, n * 0.985f);
        });
    }

    static Texture2D TexAdoquin()
    {
        System.Random r = new System.Random(5);
        float[,] tono = new float[8, 16];
        for (int i = 0; i < 8; i++) for (int j = 0; j < 16; j++) tono[i, j] = (float)r.NextDouble();
        return TexturaProc("Adoquin", 128, 128, (x, y) =>
        {
            int fila = y / 8;
            int xs = x + (fila % 2 == 0 ? 0 : 8);
            int col = (xs / 16) % 8;
            bool junta = (y % 8) == 0 || (xs % 16) == 0;
            if (junta) return new Color(0.72f, 0.55f, 0.5f);
            float t = tono[col, fila];
            return new Color(0.62f + t * 0.12f, 0.29f + t * 0.06f, 0.24f + t * 0.05f);
        });
    }

    static Texture2D TexTapete()
    {
        return TexturaProc("TapeteVerde", 64, 64, (x, y) =>
        {
            bool linea = (x % 8) < 1 || (y % 8) < 1;
            return linea ? new Color(0.12f, 0.36f, 0.24f) : new Color(0.25f, 0.6f, 0.42f);
        });
    }

    static void Senales(Transform p)
    {
        float y = PISOS * ALTO_PISO;
        Texto("Letrero_FICCT", p, "FICCT", new Vector3(-0.85f, y + 0.4f, ANCHO / 2f), 90, 7f, Color.white);

        Senal("Senal_Salida_Principal_Fuera", p, new Vector3(-2.9f, 3.05f, 8f), 90, 1.4f, "SALIDA");
        Senal("Senal_Salida_Principal_Dentro", p, new Vector3(0.3f, 3.0f, 8f), -90, 1.4f, "SALIDA");
        Senal("Senal_Salida_Galeria_1", p, new Vector3(XB(30f), 3.0f, 0.3f), 180, 1.4f, "SALIDA");
        Senal("Senal_Salida_Galeria_2", p, new Vector3(12f, 3.0f, 0.3f), 180, 1.4f, "SALIDA");
        float xPatio = (PASILLO_X0 + 0.3f + XB(43.75f)) / 2f;
        Senal("Senal_Salida_Patio_Dentro", p, new Vector3(xPatio, 3.0f, ANCHO - MURO - 0.05f), 0, 1.4f, "SALIDA");
        Senal("Senal_Salida_Patio_Fuera", p, new Vector3(xPatio, 3.0f, ANCHO + 0.05f), 180, 1.4f, "SALIDA");

        Caja("PuntoEncuentro_Poste", p, new Vector3(33.95f, 0, 38.45f), new Vector3(34.05f, 2.2f, 38.55f), M("Metal"));
        Senal("Senal_PuntoEncuentro", p, new Vector3(34f, 2.6f, 38.5f), 0, 4.2f, "PUNTO DE ENCUENTRO");
    }

    static void Puntos(Transform p)
    {
        Punto("PuntoEncuentro", p, new Vector3(34, -DESNIVEL, 33));
        Punto("Salida_Principal", p, new Vector3(-1.5f, 0, 8));
        Punto("Salida_Galeria", p, new Vector3(XB(30f), 0, -1.5f));
        Punto("Salida_Patio", p, new Vector3((PASILLO_X0 + 0.3f + XB(43.75f)) / 2f, -DESNIVEL, ANCHO + 1.5f));
        Punto("Spawn_Jugador", p, new Vector3(-8, 0.05f - DESNIVEL, 8));
    }

    static void Limites(Transform p)
    {
        GameObject[] l =
        {
            Caja("Limite_Oeste", p, new Vector3(-14.5f, -1, -26), new Vector3(-14, 12, 82)),
            Caja("Limite_Este", p, new Vector3(EXT_X, -1, -26), new Vector3(EXT_X + 0.5f, 12, 82)),
            Caja("Limite_Sur", p, new Vector3(-14, -1, -26.5f), new Vector3(EXT_X, 12, -26)),
            Caja("Limite_Norte", p, new Vector3(-14, -1, 82), new Vector3(EXT_X, 12, 82.5f)),
        };
        foreach (GameObject g in l) g.GetComponent<MeshRenderer>().enabled = false;
    }

    static void AjustarEscenaExistente()
    {
        GameObject viejo = GameObject.Find("Edificio");
        if (viejo != null)
        {
            Undo.RecordObject(viejo, "Ocultar edificio de clase");
            viejo.SetActive(false);
        }
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador != null)
        {
            Undo.RecordObject(jugador.transform, "Mover jugador");
            jugador.transform.position = new Vector3(-8, 0.05f - DESNIVEL, 8);
            jugador.transform.rotation = Quaternion.Euler(0, 90, 0);
            CentrarCamaraJugador(jugador);
        }
        LimiteEscenario lim = Object.FindAnyObjectByType<LimiteEscenario>();
        if (lim != null)
        {
            SerializedObject so = new SerializedObject(lim);
            SerializedProperty prop = so.FindProperty("limites");
            if (prop != null)
            {
                prop.boundsValue = new Bounds(new Vector3((EXT_X - 16f) / 2f, 10, 28), new Vector3(EXT_X + 18f, 40, 112));
                so.ApplyModifiedProperties();
            }
        }
    }

    static void Ventanal(string n, Transform p, bool ejeX, float a0, float a1, float c0, float c1, float b)
    {
        Transform g = Grupo(n, p);
        float am = (a0 + a1) / 2f;
        Tramo("Antepecho", g, ejeX, a0, a1, c0, c1, b, b + 0.9f, M("Blanco"), true);
        Tramo("Vidrio", g, ejeX, a0, a1, c0 + 0.1f, c1 - 0.1f, b + 0.9f, b + ALTO_PISO - 0.8f, M("Vidrio"), true);
        Tramo("Dintel", g, ejeX, a0, a1, c0, c1, b + ALTO_PISO - 0.8f, b + ALTO_PISO - LOSA, M("Blanco"), true);
        Tramo("Parante", g, ejeX, am - 0.04f, am + 0.04f, c0 + 0.05f, c1 - 0.05f, b + 0.9f, b + ALTO_PISO - 0.8f, M("GrisOscuro"), false);
    }

    static void MuroPuerta(string n, Transform p, bool ejeX, float a0, float a1, float c0, float c1, float b, float d0, float d1, float altoPuerta, Material m)
    {
        Transform g = Grupo(n, p);
        float top = b + ALTO_PISO - LOSA;
        Tramo("Muro_a", g, ejeX, a0, d0, c0, c1, b, top, m, true);
        Tramo("Muro_b", g, ejeX, d1, a1, c0, c1, b, top, m, true);
        Tramo("Sobre_Puerta", g, ejeX, d0, d1, c0, c1, b + altoPuerta, top, m, true);
    }

    static void Celosia(string n, Transform p, float b, float desde = 0f)
    {
        Transform g = Grupo(n, p);
        float y0 = b + desde, y1 = b + ALTO_PISO - LOSA;
        Caja("Panel", g, new Vector3(0, y0, 6.3f), new Vector3(MURO, y1, 9.7f), M("GrisMedio"));
        for (float y = y0 + 0.2f; y < y1 - 0.1f; y += 0.4f)
            Caja("Lama", g, new Vector3(-0.18f, y, 6.45f), new Vector3(0, y + 0.07f, 9.55f), M("GrisOscuro"), false);
    }

    static void Baranda(string n, Transform p, Vector3 a, Vector3 b)
    {
        Transform g = Grupo(n, p);
        bool ejeX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
        float a0 = ejeX ? Mathf.Min(a.x, b.x) : Mathf.Min(a.z, b.z);
        float a1 = ejeX ? Mathf.Max(a.x, b.x) : Mathf.Max(a.z, b.z);
        float c = ejeX ? a.z : a.x;
        float y = a.y;
        foreach (float h in new float[] { 0.35f, 0.7f, 1.05f })
            Tramo("Barra", g, ejeX, a0, a1, c - 0.03f, c + 0.03f, y + h - 0.03f, y + h + 0.03f, M("Metal"), false);
        for (float t = a0; t <= a1 + 0.01f; t += 1.2f)
            Tramo("Poste", g, ejeX, t - 0.03f, t + 0.03f, c - 0.03f, c + 0.03f, y, y + 1.08f, M("Metal"), false);
        GameObject col = Tramo("Colision", g, ejeX, a0, a1, c - 0.05f, c + 0.05f, y, y + 1.1f, M("Metal"), true);
        col.GetComponent<MeshRenderer>().enabled = false;
    }

    static void Banca(Transform p, Vector3 pos, float yaw, float largo)
    {
        GameObject g = new GameObject("Banca");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Colision", g.transform, new Vector3(0, 0.23f, 0), new Vector3(largo, 0.46f, 0.6f), M("Madera"), true).GetComponent<MeshRenderer>().enabled = false;
        for (int k = 0; k < 5; k++)
            CajaLocal("Liston", g.transform, new Vector3(0, 0.44f, -0.24f + k * 0.12f), new Vector3(largo, 0.05f, 0.105f), M("Madera"), false);
        CajaLocal("Larguero", g.transform, new Vector3(0, 0.39f, 0), new Vector3(largo - 0.3f, 0.05f, 0.08f), M("MetalGris"), false);
        int patas = largo > 3.5f ? 3 : 2;
        for (int k = 0; k < patas; k++)
        {
            float x = Mathf.Lerp(-largo / 2f + 0.3f, largo / 2f - 0.3f, (float)k / (patas - 1));
            CajaLocal("Pata", g.transform, new Vector3(x, 0.2f, 0), new Vector3(0.07f, 0.4f, 0.5f), M("MetalGris"), false);
            CajaLocal("Pie", g.transform, new Vector3(x, 0.02f, 0), new Vector3(0.1f, 0.04f, 0.56f), M("MetalGris"), false);
        }
    }

    static void Arbol(Transform p, Vector3 pos)
    {
        GameObject g = new GameObject("Arbol");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        float alto = 2.2f + (float)azar.NextDouble() * 1.2f;
        GameObject tronco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tronco.name = "Tronco";
        tronco.transform.SetParent(g.transform, false);
        tronco.transform.localPosition = new Vector3(0, alto / 2f, 0);
        tronco.transform.localScale = new Vector3(0.28f, alto / 2f, 0.28f);
        tronco.GetComponent<MeshRenderer>().sharedMaterial = M("Tronco");
        Estatico(tronco);
        int copas = 3 + azar.Next(2);
        for (int k = 0; k < copas; k++)
        {
            GameObject h = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            h.name = "Copa";
            Object.DestroyImmediate(h.GetComponent<Collider>());
            h.transform.SetParent(g.transform, false);
            float s = 2.0f + (float)azar.NextDouble() * 1.4f;
            h.transform.localPosition = new Vector3(((float)azar.NextDouble() - 0.5f) * 1.6f, alto + 0.6f + (float)azar.NextDouble() * 0.9f, ((float)azar.NextDouble() - 0.5f) * 1.6f);
            h.transform.localScale = new Vector3(s, s * 0.8f, s);
            h.GetComponent<MeshRenderer>().sharedMaterial = (k % 2 == 0) ? M("Hojas") : M("Hojas2");
            Estatico(h);
        }
    }

    static void Jardinera(Transform p, float cx, float cz, float sx, float sz)
    {
        Transform g = Grupo("Jardinera", p);
        float x0 = cx - sx / 2f, x1 = cx + sx / 2f, z0 = cz - sz / 2f, z1 = cz + sz / 2f, t = 0.15f, h = 0.35f;
        Caja("Borde", g, new Vector3(x0, 0, z0), new Vector3(x1, h, z0 + t), M("Amarillo"));
        Caja("Borde", g, new Vector3(x0, 0, z1 - t), new Vector3(x1, h, z1), M("Amarillo"));
        Caja("Borde", g, new Vector3(x0, 0, z0 + t), new Vector3(x0 + t, h, z1 - t), M("Amarillo"));
        Caja("Borde", g, new Vector3(x1 - t, 0, z0 + t), new Vector3(x1, h, z1 - t), M("Amarillo"));
        Caja("Tierra", g, new Vector3(x0 + t, 0, z0 + t), new Vector3(x1 - t, 0.3f, z1 - t), M("Cesped"));
    }

    static void Basurero(Transform p, Vector3 pos, Material m = null, float ancho = 0.45f, float alto = 0.75f)
    {
        GameObject g = new GameObject("Basurero");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        CajaLocal("Cuerpo", g.transform, new Vector3(0, alto / 2f, 0), new Vector3(ancho, alto, ancho), m != null ? m : M("Rojo"));
        CajaLocal("Tapa", g.transform, new Vector3(0, alto + 0.02f, 0), new Vector3(ancho + 0.03f, 0.04f, ancho + 0.03f), M("Negro"), false);
    }

    static void Poste(Transform p, Vector3 pos)
    {
        GameObject g = new GameObject("Poste_Luz");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        GameObject palo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        palo.name = "Palo";
        palo.transform.SetParent(g.transform, false);
        palo.transform.localPosition = new Vector3(0, 2.25f, 0);
        palo.transform.localScale = new Vector3(0.12f, 2.25f, 0.12f);
        palo.GetComponent<MeshRenderer>().sharedMaterial = M("MetalOscuro");
        Estatico(palo);
        GameObject f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        f.name = "Farol";
        Object.DestroyImmediate(f.GetComponent<Collider>());
        f.transform.SetParent(g.transform, false);
        f.transform.localPosition = new Vector3(0, 4.6f, 0);
        f.transform.localScale = new Vector3(0.35f, 0.35f, 0.35f);
        f.GetComponent<MeshRenderer>().sharedMaterial = M("LuzTecho");
        Estatico(f);
    }

    static void Linea(Transform p, float x0, float z0, float x1, float z1)
    {
        float w = 0.05f;
        Caja("Linea", p, new Vector3(Mathf.Min(x0, x1) - w, 0, Mathf.Min(z0, z1) - w), new Vector3(Mathf.Max(x0, x1) + w, 0.012f, Mathf.Max(z0, z1) + w), M("LineaBlanca"), false);
    }

    static void Cerca(Transform p, Vector3 a, Vector3 b)
    {
        Transform g = Grupo("Malla", p);
        bool ejeX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
        float a0 = ejeX ? Mathf.Min(a.x, b.x) : Mathf.Min(a.z, b.z);
        float a1 = ejeX ? Mathf.Max(a.x, b.x) : Mathf.Max(a.z, b.z);
        float c = ejeX ? a.z : a.x;
        Tramo("Panel", g, ejeX, a0, a1, c - 0.025f, c + 0.025f, 0, 4f, M("Malla"), true);
        Tramo("Barra_Sup", g, ejeX, a0, a1, c - 0.05f, c + 0.05f, 3.95f, 4.05f, M("Metal"), false);
        int n = Mathf.Max(1, Mathf.RoundToInt((a1 - a0) / 3.8f));
        for (int i = 0; i <= n; i++)
        {
            float t = Mathf.Lerp(a0, a1, (float)i / n);
            Tramo("Poste", g, ejeX, t - 0.06f, t + 0.06f, c - 0.06f, c + 0.06f, 0, 4.05f, M("Metal"), false);
        }
    }

    static void Senal(string n, Transform p, Vector3 centro, float yaw, float ancho, string texto, Material placa = null)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.position = centro;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        CajaLocal("Placa", g.transform, Vector3.zero, new Vector3(ancho, 0.42f, 0.05f), placa != null ? placa : M("SenalSalida"), false);
        GameObject t = new GameObject("Texto");
        t.transform.SetParent(g.transform, false);
        t.transform.localPosition = new Vector3(0, 0, -0.035f);
        TextMeshPro tmp = t.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = 2.4f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(ancho, 0.42f);
    }

    static void Texto(string n, Transform p, string texto, Vector3 pos, float yaw, float tam, Color color)
    {
        GameObject t = new GameObject(n);
        t.transform.SetParent(p, false);
        t.transform.position = pos;
        t.transform.rotation = Quaternion.Euler(0, yaw, 0);
        TextMeshPro tmp = t.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = tam;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(12, 1.2f);
    }

    static void Punto(string n, Transform p, Vector3 pos)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.position = pos;
    }

    static Mesh TechoCuatroAguas(float x0, float x1, float z0, float z1, float y, float h)
    {
        float xm = (x0 + x1) / 2f, d = (x1 - x0) / 2f;
        Vector3 A = new Vector3(x0, y, z0), B = new Vector3(x1, y, z0), C = new Vector3(x1, y, z1), D = new Vector3(x0, y, z1);
        Vector3 R0 = new Vector3(xm, y + h, z0 + d), R1 = new Vector3(xm, y + h, z1 - d);
        ConstructorMalla m = new ConstructorMalla();
        m.Quad(A, D, R1, R0, new Vector3(-1, 1, 0), Vector3.forward);
        m.Quad(B, C, R1, R0, new Vector3(1, 1, 0), Vector3.forward);
        m.Tri(A, B, R0, new Vector3(0, 1, -1), Vector3.right);
        m.Tri(D, C, R1, new Vector3(0, 1, 1), Vector3.right);
        return m.Crear("TechoCuatroAguas");
    }

    static Mesh TechoDosAguas(float x0, float x1, float z0, float z1, float y, float h)
    {
        float zm = (z0 + z1) / 2f;
        Vector3 A = new Vector3(x0, y, z0), B = new Vector3(x1, y, z0), C = new Vector3(x1, y, z1), D = new Vector3(x0, y, z1);
        Vector3 R0 = new Vector3(x0, y + h, zm), R1 = new Vector3(x1, y + h, zm);
        ConstructorMalla m = new ConstructorMalla();
        m.Quad(A, B, R1, R0, new Vector3(0, 1, -1), Vector3.right);
        m.Quad(D, C, R1, R0, new Vector3(0, 1, 1), Vector3.right);
        m.Tri(A, D, R0, Vector3.left, Vector3.forward);
        m.Tri(B, C, R1, Vector3.right, Vector3.forward);
        return m.Crear("TechoDosAguas");
    }

    class ConstructorMalla
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<int> t = new List<int>();
        readonly List<Vector2> uv = new List<Vector2>();

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 afuera, Vector3 ejeU)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), afuera) < 0) { Vector3 x = b; b = c; c = x; }
            foreach (Vector3 q in new[] { a, b, c })
            {
                t.Add(v.Count);
                v.Add(q);
                uv.Add(new Vector2(Vector3.Dot(q, ejeU), q.y + Vector3.Dot(q, Vector3.Cross(ejeU, Vector3.up))));
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 afuera, Vector3 ejeU)
        {
            Tri(a, b, c, afuera, ejeU);
            Tri(a, c, d, afuera, ejeU);
        }

        public Mesh Crear(string nombre)
        {
            Mesh m = new Mesh { name = nombre };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.SetUVs(0, uv);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }

    static void Malla(string n, Transform p, Mesh mesh, Material mat)
    {
        Carpeta(CARPETA + "/Mallas");
        string ruta = CARPETA + "/Mallas/" + n + ".asset";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(mesh, ruta);
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        Estatico(g);
    }

    static Transform Grupo(string n, Transform p)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        return g.transform;
    }

    const string PREFAB_PARED = "Assets/Prefabs/Pared_6m.prefab";
    const string PREFAB_PISO = "Assets/Prefabs/Piso_6x6.prefab";
    static GameObject prefPared, prefPiso;
    static int piezasIngeniero = 0;

    static void CargarPrefabsIngeniero()
    {
        prefPared = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PARED);
        prefPiso = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB_PISO);
        piezasIngeniero = 0;
        if (prefPared == null || prefPiso == null)
            Debug.LogWarning("No se encontraron los prefabs del ingeniero (Pared_6m / Piso_6x6). Se usarán cubos.");
    }

    static bool EsEstructura(Material m)
    {
        if (m == null) return false;
        foreach (string n in new[] { "Blanco", "MuroInterior", "GrisMuro", "GrisOscuro", "GrisVerde", "PisoInterior", "Azotea", "Concreto" })
            if (m == M(n)) return true;
        return false;
    }

    static GameObject PiezaIngeniero(string n, Transform p, Vector3 a, Vector3 b, Material m)
    {
        Vector3 t = b - a;
        bool esPiso = t.y <= 0.35f && t.x >= 1f && t.z >= 1f;
        GameObject pref = esPiso ? prefPiso : prefPared;
        if (pref == null) return null;
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(pref, p);
        g.name = n;
        g.transform.position = (a + b) / 2f;
        if (esPiso)
        {
            g.transform.rotation = Quaternion.identity;
            g.transform.localScale = new Vector3(t.x / 6f, t.y / 0.2f, t.z / 6f);
        }
        else if (t.x >= t.z)
        {
            g.transform.rotation = Quaternion.identity;
            g.transform.localScale = new Vector3(t.x / 6f, t.y / 3f, t.z / 0.2f);
        }
        else
        {
            g.transform.rotation = Quaternion.Euler(0, 90, 0);
            g.transform.localScale = new Vector3(t.z / 6f, t.y / 3f, t.x / 0.2f);
        }
        MeshRenderer r = g.GetComponent<MeshRenderer>();
        if (r != null) r.sharedMaterial = m;
        Estatico(g);
        piezasIngeniero++;
        return g;
    }

    static GameObject Caja(string n, Transform p, Vector3 min, Vector3 max, Material m = null, bool colision = true)
    {
        Vector3 a = Vector3.Min(min, max), b = Vector3.Max(min, max);
        if (colision && EsEstructura(m))
        {
            GameObject pieza = PiezaIngeniero(n, p, a, b, m);
            if (pieza != null) return pieza;
        }
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.position = (a + b) / 2f;
        g.transform.localScale = b - a;
        if (m != null) g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(g.GetComponent<Collider>());
        Estatico(g);
        return g;
    }

    static GameObject CajaLocal(string n, Transform p, Vector3 centro, Vector3 tam, Material m, bool colision = true)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = centro;
        g.transform.localScale = tam;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(g.GetComponent<Collider>());
        Estatico(g);
        return g;
    }

    static GameObject Tramo(string n, Transform p, bool ejeX, float a0, float a1, float c0, float c1, float y0, float y1, Material m, bool colision)
    {
        if (ejeX) return Caja(n, p, new Vector3(a0, y0, c0), new Vector3(a1, y1, c1), m, colision);
        return Caja(n, p, new Vector3(c0, y0, a0), new Vector3(c1, y1, a1), m, colision);
    }

    static void Estatico(GameObject g)
    {
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
    }

    static void Carpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        Carpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }

    static Material M(string n) { return mats[n]; }

    static void CrearMateriales()
    {
        mats.Clear();
        Carpeta(CARPETA + "/Materiales");
        Texture2D calamina = TexturaCalamina();

        Mat("Blanco", new Color(0.93f, 0.93f, 0.9f), 0.2f);
        Mat("MuroInterior", new Color(0.92f, 0.92f, 0.9f), 0.15f);
        Mat("GrisMuro", new Color(0.4f, 0.41f, 0.43f), 0.2f);
        Mat("GrisVerde", new Color(0.42f, 0.47f, 0.44f), 0.15f);
        Mat("MuralAzul", new Color(0.04f, 0.1f, 0.22f), 0.2f);
        Mat("VidrioEsmerilado", new Color(0.75f, 0.88f, 0.85f, 0.7f), 0.5f, 0f, true);
        Mat("Concreto", new Color(0.66f, 0.66f, 0.64f), 0.15f);
        Mat("MaderaOscura", new Color(0.3f, 0.18f, 0.1f), 0.4f);
        Mat("MetalOscuro", new Color(0.15f, 0.15f, 0.16f), 0.5f, 0.6f);
        Mat("MetalGris", new Color(0.5f, 0.51f, 0.53f), 0.5f, 0.6f);
        Mat("VidrioVerde", new Color(0.45f, 0.75f, 0.65f, 0.55f), 0.9f, 0f, true);
        Mat("Granito", new Color(0.3f, 0.3f, 0.32f), 0.7f);
        Mat("Espejo", new Color(0.8f, 0.85f, 0.88f), 0.98f, 1f);
        Mat("PlasticoBeige", new Color(0.85f, 0.8f, 0.7f), 0.3f);
        Mat("PlasticoBlanco", new Color(0.95f, 0.95f, 0.95f), 0.4f);
        Mat("Tela", new Color(0.18f, 0.22f, 0.3f), 0.1f);
        Mat("Negro", new Color(0.05f, 0.05f, 0.06f), 0.5f);
        Mat("Llanta", new Color(0.04f, 0.04f, 0.04f), 0.2f);
        Mat("VidrioAuto", new Color(0.08f, 0.1f, 0.13f), 0.92f);
        Mat("AutoBlanco", new Color(0.92f, 0.92f, 0.92f), 0.8f, 0.3f);
        Mat("AutoGris", new Color(0.35f, 0.36f, 0.38f), 0.8f, 0.4f);
        Mat("AutoPlata", new Color(0.7f, 0.71f, 0.73f), 0.85f, 0.6f);
        Mat("AutoNegro", new Color(0.07f, 0.07f, 0.08f), 0.85f, 0.4f);
        Mat("AutoRojo", new Color(0.6f, 0.05f, 0.06f), 0.8f, 0.3f);
        Mat("AutoAzul", new Color(0.1f, 0.22f, 0.55f), 0.8f, 0.3f);
        Mat("CortinaAzul", new Color(0.13f, 0.32f, 0.72f), 0.15f);
        Mat("VerdePared", new Color(0.55f, 0.75f, 0.4f), 0.1f);
        Mat("AzulPared", new Color(0.15f, 0.5f, 0.85f), 0.1f);
        Mat("GuindoPared", new Color(0.45f, 0.16f, 0.14f), 0.1f);
        Mat("TechoAzul", new Color(0.62f, 0.72f, 0.78f), 0.5f, 0.5f);
        Mat("Lona", new Color(0.07f, 0.07f, 0.08f), 0.2f);
        Mat("Corcho", new Color(0.66f, 0.48f, 0.3f), 0.1f);
        Mat("PizarraBlanca", new Color(0.97f, 0.97f, 0.97f), 0.8f);
        Mat("RojoTubo", new Color(0.55f, 0.06f, 0.08f), 0.5f);
        Mat("MuralVerde", new Color(0.05f, 0.18f, 0.12f), 0.2f);
        Mat("AzulBasurero", new Color(0.1f, 0.25f, 0.7f), 0.4f);
        Mat("VerdeBanner", new Color(0.15f, 0.55f, 0.3f), 0.3f);
        Mat("Terracota", new Color(0.7f, 0.36f, 0.27f), 0.2f);
        Mat("VidrioAgua", new Color(0.4f, 0.65f, 0.95f, 0.5f), 0.9f, 0f, true);
        Color[] libros = { new Color(0.7f, 0.1f, 0.1f), new Color(0.1f, 0.25f, 0.6f), new Color(0.9f, 0.75f, 0.15f), new Color(0.15f, 0.5f, 0.2f), new Color(0.9f, 0.45f, 0.1f), new Color(0.45f, 0.2f, 0.55f) };
        for (int i = 0; i < libros.Length; i++) Mat("Libro" + i, libros[i], 0.3f);
        Emision(Mat("LuzTecho", new Color(1f, 1f, 0.97f), 0.5f), new Color(1.2f, 1.2f, 1.15f));
        Emision(Mat("PantallaOn", new Color(0.1f, 0.25f, 0.45f), 0.9f), new Color(0.15f, 0.35f, 0.6f));
        Emision(Mat("LedVerde", new Color(0.1f, 1f, 0.2f), 0.5f), new Color(0.1f, 1.5f, 0.2f));
        Emision(Mat("LedAzul", new Color(0.1f, 0.4f, 1f), 0.5f), new Color(0.1f, 0.5f, 1.5f));
        Material bal = Mat("Baldosa", Color.white, 0.45f);
        bal.SetTexture("_BaseMap", TexBaldosa());
        Material ado = Mat("Adoquin", Color.white, 0.1f);
        ado.SetTexture("_BaseMap", TexAdoquin());
        Material tap = Mat("TapeteTex", Color.white, 0.15f);
        tap.SetTexture("_BaseMap", TexTapete());
        Mat("PlacaAzul", new Color(0.08f, 0.2f, 0.45f), 0.4f);
        Mat("GrisOscuro", new Color(0.24f, 0.25f, 0.27f), 0.3f);
        Mat("GrisMedio", new Color(0.55f, 0.56f, 0.58f), 0.3f);
        Mat("Vidrio", new Color(0.22f, 0.3f, 0.38f, 0.55f), 0.92f, 0.1f, true);
        Mat("PisoInterior", new Color(0.8f, 0.8f, 0.78f), 0.45f);
        Mat("Azotea", new Color(0.62f, 0.45f, 0.4f), 0.1f);
        Mat("Ladrillo", new Color(0.74f, 0.5f, 0.45f), 0.1f);
        Mat("Asfalto", new Color(0.2f, 0.2f, 0.22f), 0.15f);
        Mat("Cesped", new Color(0.27f, 0.47f, 0.2f), 0.05f);
        Mat("CanchaSintetica", new Color(0.13f, 0.42f, 0.2f), 0.15f);
        Mat("LineaBlanca", new Color(0.95f, 0.95f, 0.95f), 0.2f);
        Mat("Amarillo", new Color(0.95f, 0.78f, 0.12f), 0.3f);
        Mat("Madera", new Color(0.45f, 0.3f, 0.18f), 0.35f);
        Mat("Metal", new Color(0.6f, 0.61f, 0.63f), 0.6f, 0.8f);
        Material cal = Mat("Calamina", new Color(0.82f, 0.84f, 0.87f), 0.6f, 0.7f);
        cal.SetTexture("_BaseMap", calamina);
        cal.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
        Mat("Tronco", new Color(0.33f, 0.24f, 0.15f), 0.1f);
        Mat("Hojas", new Color(0.2f, 0.42f, 0.16f), 0.1f);
        Mat("Hojas2", new Color(0.28f, 0.5f, 0.2f), 0.1f);
        Mat("Malla", new Color(0.12f, 0.15f, 0.12f, 0.35f), 0.3f, 0.3f, true);
        Mat("Rojo", new Color(0.8f, 0.14f, 0.1f), 0.4f);
        Mat("VerdeTapete", new Color(0.1f, 0.5f, 0.32f), 0.2f);
        Material pe = Mat("PuntoEncuentro", new Color(0.15f, 0.75f, 0.25f), 0.2f);
        Emision(pe, new Color(0.05f, 0.3f, 0.08f));
        Material ss = Mat("SenalSalida", new Color(0.0f, 0.55f, 0.2f), 0.4f);
        Emision(ss, new Color(0.0f, 0.6f, 0.2f));
        AssetDatabase.SaveAssets();
    }

    static Material Mat(string n, Color c, float suavidad, float metal = 0f, bool transparente = false)
    {
        string ruta = CARPETA + "/Materiales/Mat_" + n + ".mat";
        Shader sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, ruta);
        }
        m.shader = sh;
        m.SetColor("_BaseColor", c);
        m.SetColor("_Color", c);
        m.SetFloat("_Smoothness", suavidad);
        m.SetFloat("_Metallic", metal);
        if (transparente)
        {
            m.SetFloat("_Surface", 1);
            m.SetFloat("_Blend", 0);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetShaderPassEnabled("ShadowCaster", false);
        }
        EditorUtility.SetDirty(m);
        mats[n] = m;
        return m;
    }

    static void Emision(Material m, Color c)
    {
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        EditorUtility.SetDirty(m);
    }

    static Texture2D TexturaCalamina()
    {
        Carpeta(CARPETA + "/Texturas");
        string ruta = CARPETA + "/Texturas/Calamina.png";
        if (!File.Exists(ruta))
        {
            Texture2D tex = new Texture2D(64, 4, TextureFormat.RGBA32, false);
            for (int x = 0; x < 64; x++)
            {
                float onda = 0.75f + 0.25f * Mathf.Cos(x / 8f * Mathf.PI * 2f);
                Color c = new Color(onda, onda, onda, 1);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta);
            TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }
}
