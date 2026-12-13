using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
public static class ConfigurarSimulacro
{
    const string CARPETA = "Assets/FICCT/Simulacro";
    const float H = 3.6f;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static System.Random rnd;
    static Transform raiz, grupoPersonas, grupoRutas, grupoFuegos;
    static Transform[] salidas;
    static int nRuta;

    [MenuItem("FICCT/Regenerar Todo (Facultad + Simulacro)")]
    public static void RegenerarTodo()
    {
        GeneradorFICCT.Generar();
        Configurar();
    }

    [MenuItem("FICCT/Configurar Simulacro (personas, fuego, misiones)")]
    public static void Configurar()
    {
        GameObject ficct = GameObject.Find("FICCT");
        if (ficct == null)
        {
            EditorUtility.DisplayDialog("FICCT", "Primero genera la facultad con FICCT -> Generar Facultad.", "OK");
            return;
        }
        rnd = new System.Random(2026);
        nRuta = 0;
        mats.Clear();
        Borrar();
        Directory.CreateDirectory(CARPETA + "/Materiales");

        GameObject emergenciaClase = GameObject.Find("Emergencia");
        if (emergenciaClase != null) emergenciaClase.SetActive(false);

        try
        {
            EditorUtility.DisplayProgressBar("FICCT", "Horneando el NavMesh de los 5 pisos (puede tardar un poco)...", 0.3f);
            HornearNavMesh(ficct);
        }
        finally { EditorUtility.ClearProgressBar(); }

        raiz = new GameObject("Simulacro").transform;
        Undo.RegisterCreatedObjectUndo(raiz.gameObject, "Simulacro");
        grupoPersonas = Grupo("Personas", raiz);
        grupoRutas = Grupo("Rutas", raiz);
        grupoFuegos = Grupo("Fuegos", raiz);

        Transform gs = Grupo("Salidas", raiz);
        salidas = new[]
        {
            Punto("Salida_Principal", gs, new Vector3(-6f, -0.25f, 8f)),
            Punto("Salida_Emergencia_Patio", gs, new Vector3(56.75f, -0.25f, 24.2f)),
            Punto("Salida_Galeria", gs, new Vector3(30f, -0.25f, -3.5f)),
        };

        SimulacroFICCT sim = CrearControlador();
        ConfigurarJugador(sim);
        CrearSenales(ficct);
        CrearLucesEmergencia(sim);
        CrearPulsadores(ficct);
        CrearBocinas();
        CrearExtintores();
        CrearFuegos(sim);
        CrearPersonas();
        CrearAgarrables(ficct);
        CrearLavamanos(ficct);
        UsarShaderGraphEnSenales();
        AgregarEscenaAlBuild();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = raiz.gameObject;
        Debug.Log("Simulacro configurado: " + grupoPersonas.childCount + " personas, fuegos, extintores y misiones. Guarda la escena (Ctrl+S) y dale Play.");
    }

    [MenuItem("FICCT/Borrar Simulacro")]
    public static void Borrar()
    {
        GameObject g = GameObject.Find("Simulacro");
        if (g != null) Undo.DestroyObjectImmediate(g);
    }

    static void HornearNavMesh(GameObject ficct)
    {
        Object[] ajustes = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
        if (ajustes != null && ajustes.Length > 0)
        {
            SerializedObject so = new SerializedObject(ajustes[0]);
            SerializedProperty lista = so.FindProperty("m_Settings");
            if (lista != null && lista.arraySize > 0)
            {
                SerializedProperty a = lista.GetArrayElementAtIndex(0);
                SetF(a, "agentRadius", 0.25f);
                SetF(a, "agentHeight", 1.8f);
                SetF(a, "agentClimb", 0.35f);
                SetF(a, "agentSlope", 45f);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        NavMeshSurface s = ficct.GetComponent<NavMeshSurface>();
        if (s == null) s = ficct.AddComponent<NavMeshSurface>();
        s.agentTypeID = 0;
        s.collectObjects = CollectObjects.Children;
        s.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        s.overrideVoxelSize = true;
        s.voxelSize = 0.08f;
        s.minRegionArea = 4f;
        s.BuildNavMesh();
        string ruta = "Assets/FICCT/NavMesh_FICCT.asset";
        if (AssetDatabase.LoadAssetAtPath<Object>(ruta) != null) AssetDatabase.DeleteAsset(ruta);
        if (s.navMeshData != null) AssetDatabase.CreateAsset(s.navMeshData, ruta);
        EditorUtility.SetDirty(s);
    }

    static void SetF(SerializedProperty p, string n, float v)
    {
        SerializedProperty q = p.FindPropertyRelative(n);
        if (q != null) q.floatValue = v;
    }

    static SimulacroFICCT CrearControlador()
    {
        GameObject g = new GameObject("Controlador_Simulacro");
        g.transform.SetParent(raiz, false);
        SimulacroFICCT sim = g.AddComponent<SimulacroFICCT>();
        HumoAmbiente humo = g.AddComponent<HumoAmbiente>();
        SerializedObject so = new SerializedObject(humo);
        so.FindProperty("densidadMaxima").floatValue = 0.012f;
        so.FindProperty("segundosHastaMaximo").floatValue = 120f;
        so.ApplyModifiedPropertiesWithoutUndo();
        sim.humoAmbiente = humo;
        GameObject pe = GameObject.Find("FICCT/Puntos/PuntoEncuentro");
        sim.segundosHastaIncendio = 30f;
        sim.sonidoAlarma = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Alarma.wav");
        sim.sonidoFuego = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Fuego.wav");
        sim.tiempoLimite = 1200f;
        sim.puntoEncuentro = pe != null ? pe.transform : Punto("PuntoEncuentro", raiz, new Vector3(34f, -0.25f, 33f));
        sim.salidas = salidas;
        GameObject sol = GameObject.Find("Directional Light");
        if (sol != null) sim.sol = sol.GetComponent<Light>();
        return sim;
    }

    static void ConfigurarJugador(SimulacroFICCT sim)
    {
        GameObject j = GameObject.Find("Jugador");
        if (j == null) return;
        Vector3 inicio = new Vector3(38.5f, 4 * H + 0.05f, 15.35f);
        NavMeshHit hi;
        if (NavMesh.SamplePosition(inicio, out hi, 1.5f, NavMesh.AllAreas)) inicio = hi.position + Vector3.up * 0.05f;
        j.transform.position = inicio;
        j.transform.rotation = Quaternion.Euler(0, 180, 0);
        sim.jugador = j.transform;
        sim.salud = j.GetComponent<SaludJugador>();
        sim.controlador = j.GetComponent<ControladorPrimeraPersona>();
        if (j.GetComponent<EmpujarJugador>() == null) j.AddComponent<EmpujarJugador>();
        NavMeshObstacle ob = j.GetComponent<NavMeshObstacle>();
        if (ob == null) ob = j.AddComponent<NavMeshObstacle>();
        ob.shape = NavMeshObstacleShape.Capsule; ob.center = new Vector3(0, 0.9f, 0); ob.radius = 0.35f; ob.height = 1.8f; ob.carving = false;
        InteraccionJugador ij = j.GetComponent<InteraccionJugador>();
        if (ij == null) ij = j.AddComponent<InteraccionJugador>();
        Camera cam = j.GetComponentInChildren<Camera>(true);
        if (cam != null) ij.camara = cam.transform;
        EditorUtility.SetDirty(j);
    }

    static void CrearSenales(GameObject ficct)
    {
        Material placa = AssetDatabase.LoadAssetAtPath<Material>("Assets/FICCT/Materiales/Mat_SenalSalida.mat");
        Transform g = Grupo("Senales_Escalera", raiz);
        for (int n = 1; n < 5; n++)
        {
            float y = n * H;
            NuevaSenal(g, "Senal_Salida_Escalera_P" + n + "_a", new Vector3(20.7f, y + 2.75f, 12.2f), -90, "SALIDA  >  ESCALERA", placa);
            NuevaSenal(g, "Senal_Salida_Escalera_P" + n + "_b", new Vector3(20.7f, y + 2.75f, 12.15f), 90, "SALIDA  >  ESCALERA", placa);
        }
        foreach (Transform t in ficct.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Senal_Salida")) AgregarSenal(t);
        foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Senal_Salida")) AgregarSenal(t);
    }

    static void AgregarSenal(Transform t)
    {
        if (t.GetComponent<SenalSalida>() != null) return;
        Transform p = t.Find("Placa");
        if (p == null) return;
        SenalSalida s = t.gameObject.AddComponent<SenalSalida>();
        s.placa = p.GetComponent<Renderer>();
    }

    static void NuevaSenal(Transform p, string n, Vector3 pos, float yaw, string texto, Material m)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        Cubo("Placa", g.transform, Vector3.zero, new Vector3(1.9f, 0.42f, 0.05f), m != null ? m : Mat("Verde", new Color(0, 0.6f, 0.2f)), false);
        GameObject t = new GameObject("Texto");
        t.transform.SetParent(g.transform, false);
        t.transform.localPosition = new Vector3(0, 0, -0.035f);
        TextMeshPro tmp = t.AddComponent<TextMeshPro>();
        tmp.text = texto; tmp.fontSize = 2.2f; tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(1.9f, 0.42f);
    }

    [MenuItem("FICCT/Usar Shader Graph en las señales de salida")]
    public static void UsarShaderGraphEnSenales()
    {
        Shader sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/FICCT/Shaders/SenalSalida.shadergraph");
        if (sh == null) { Debug.Log("Todavía no existe Assets/FICCT/Shaders/SenalSalida.shadergraph: las señales usan la emisión del material normal."); return; }
        string ruta = "Assets/FICCT/Shaders/Mat_SenalSalida_ShaderGraph.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, ruta); }
        int k = 0;
        foreach (SenalSalida s in Object.FindObjectsByType<SenalSalida>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s.placa != null) { s.placa.sharedMaterial = m; EditorUtility.SetDirty(s.placa); k++; }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Material de Shader Graph asignado a " + k + " señales de salida. Guarda la escena (Ctrl+S).");
    }

    static void CrearLucesEmergencia(SimulacroFICCT sim)
    {
        Transform g = Grupo("Luces_Emergencia", raiz);
        for (int n = 0; n < 5; n++)
        {
            float y = n * H + 2.9f;
            foreach (float x in new float[] { 8f, 22f, 36f, 50f, 58f })
                LuzE(g, new Vector3(x, y, 10f), new Color(1f, 0.15f, 0.1f), 10f, 1.4f);
        }
        LuzE(g, new Vector3(0.6f, 2.8f, 8f), new Color(0.1f, 1f, 0.3f), 7f, 0.6f);
        LuzE(g, new Vector3(56.75f, 2.8f, 20.6f), new Color(0.1f, 1f, 0.3f), 7f, 0.6f);
        LuzE(g, new Vector3(30f, 2.8f, 1f), new Color(0.1f, 1f, 0.3f), 7f, 0.6f);
        LuzE(g, new Vector3(13.0f, 3 * H + 2.8f, 17.0f), new Color(1f, 0.85f, 0.75f), 8f, 0.3f);
        LuzE(g, new Vector3(4.8f, 3 * H + 2.8f, 4.4f), new Color(1f, 0.85f, 0.75f), 8f, 0.3f);
        sim.lucesEmergencia = g.gameObject;
        g.gameObject.SetActive(false);
    }

    static void LuzE(Transform p, Vector3 pos, Color c, float rango, float vel)
    {
        GameObject g = new GameObject("Luz_Emergencia");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        Light l = g.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.range = rango; l.intensity = 2.5f;
        LuzEmergencia le = g.AddComponent<LuzEmergencia>();
        le.velocidad = vel;
        Cubo("Lampara_Emergencia", g.transform, new Vector3(0, 0.25f, 0), new Vector3(0.35f, 0.1f, 0.12f), Mat("LamparaRoja", c, true), false);
    }

    static void CrearPulsadores(GameObject ficct)
    {
        foreach (Transform t in ficct.GetComponentsInChildren<Transform>(true))
            if (t.name == "Pulsador_Alarma") HacerPulsador(t.gameObject);
        Transform g = Grupo("Pulsadores_PB", raiz);
        foreach (var d in new[] { (new Vector3(7.74f, 1.4f, 5.85f), 90f), (new Vector3(25.11f, 1.4f, 12.2f), 90f), (new Vector3(55.3f, 1.4f, 8.0f), -90f) })
        {
            GameObject p = new GameObject("Pulsador_Alarma");
            p.transform.SetParent(g, false);
            p.transform.position = d.Item1;
            p.transform.rotation = Quaternion.Euler(0, d.Item2, 0);
            Cubo("Caja", p.transform, new Vector3(0, 0, -0.025f), new Vector3(0.14f, 0.14f, 0.05f), Mat("Rojo", new Color(0.85f, 0.1f, 0.08f)), false);
            Cubo("Vidrio", p.transform, new Vector3(0, 0.01f, -0.052f), new Vector3(0.08f, 0.08f, 0.005f), Mat("Blanco", Color.white), false);
            HacerPulsador(p);
        }
    }

    static void HacerPulsador(GameObject p)
    {
        if (p.GetComponent<PulsadorAlarma>() == null) p.AddComponent<PulsadorAlarma>();
        BoxCollider b = p.GetComponent<BoxCollider>();
        if (b == null) b = p.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.center = new Vector3(0, 0, -0.06f);
        b.size = new Vector3(0.35f, 0.35f, 0.15f);
    }

    static void CrearBocinas()
    {
        Transform g = Grupo("Bocinas_Alarma", raiz);
        CrearBocina(g, new Vector3(56.9f, 2.6f, 5.4f), 0);
        CrearBocina(g, new Vector3(12f, 2.6f, 13.39f), 0);
        for (int n = 1; n < 5; n++)
        {
            float y = n * H;
            CrearBocina(g, new Vector3(56.5f, y + 2.6f, 6.61f), 180);
            CrearBocina(g, new Vector3(54.0f, y + 2.6f, 14.64f), 0);
            CrearBocina(g, new Vector3(30.5f, y + 2.6f, 6.61f), 180);
        }
        CrearBocina(g, new Vector3(10f, 2 * H + 2.6f, 12.79f), 0);
        CrearBocina(g, new Vector3(3f, 3 * H + 2.6f, 12.93f), 180);
    }

    static void CrearBocina(Transform p, Vector3 pos, float yaw)
    {
        GameObject g = new GameObject("Bocina_Alarma");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        Cubo("Caja", g.transform, new Vector3(0, 0, -0.08f), new Vector3(0.32f, 0.32f, 0.16f), Mat("Blanco", Color.white), false);
        GameObject r = Cilindro("Rejilla", g.transform, new Vector3(0, 0, -0.165f), 0.24f, 0.01f, Mat("Negro", new Color(0.03f, 0.03f, 0.03f)));
        r.transform.localRotation = Quaternion.Euler(90, 0, 0);
        g.AddComponent<AudioSource>();
        g.AddComponent<Bocina>();
    }

    static void CrearAgarrables(GameObject ficct)
    {
        int n = 0;
        foreach (Transform t in ficct.GetComponentsInChildren<Transform>(true))
        {
            string nom = null; float masa = 3f;
            switch (t.name)
            {
                case "Silla": case "Silla_Plastico": case "Silla_Paleta": nom = "la silla"; masa = 4f; break;
                case "Computadora": nom = "la computadora (monitor)"; masa = 5f; break;
                case "Impresora": nom = "la impresora"; masa = 6f; break;
                case "Proyector": nom = "el proyector"; masa = 3f; break;
                case "Basurero": nom = "el basurero"; masa = 3f; break;
            }
            if (nom == null || t.GetComponent<Agarrable>() != null) continue;
            HacerAgarrable(t.gameObject, nom, masa);
            n++;
        }
        Transform g = Grupo("Objetos_Sueltos", raiz);
        Color[] col = { new Color(0.7f, 0.1f, 0.1f), new Color(0.1f, 0.3f, 0.7f), new Color(0.1f, 0.5f, 0.2f), new Color(0.8f, 0.6f, 0.1f) };
        Vector3[] libros = { new Vector3(37.6f, 0.78f, 9.5f), new Vector3(37.6f, 0.78f, 10.3f), new Vector3(34.1f, 0.78f, 11.9f), new Vector3(40f, 0.78f, 14.2f),
                             new Vector3(34.1f, 0.78f, 16.8f), new Vector3(31.7f, 0.78f, 18.6f), new Vector3(40f, 0.78f, 18.9f), new Vector3(37.6f, 0.78f, 16.4f) };
        for (int i = 0; i < libros.Length; i++)
        {
            GameObject l = Cubo("Libro", g, Vector3.zero, new Vector3(0.17f, 0.04f, 0.24f), Mat("Libro_" + i % 4, col[i % 4]), true);
            l.transform.position = libros[i];
            HacerAgarrable(l, "el libro", 1f);
        }
        Vector3[] mochilas = { new Vector3(29.9f, H, 16.6f), new Vector3(31.1f, H, 20.0f), new Vector3(38.9f, 2 * H, 16.5f), new Vector3(38.7f, 3 * H, 1.9f),
                               new Vector3(46.4f, 4 * H, 16.0f), new Vector3(36.4f, 0, 9.0f) };
        for (int i = 0; i < mochilas.Length; i++)
        {
            GameObject m = Cubo("Mochila", g, Vector3.zero, new Vector3(0.32f, 0.42f, 0.16f), Mat("Mochila_Suelta_" + i % 4, col[i % 4] * 0.7f), true);
            m.transform.position = mochilas[i] + Vector3.up * 0.21f;
            HacerAgarrable(m, "la mochila", 2f);
        }
        Debug.Log(n + " objetos de la facultad se pueden agarrar y lanzar.");
    }

    static void HacerAgarrable(GameObject g, string nombre, float masa)
    {
        foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        if (g.GetComponentInChildren<Collider>() == null)
        {
            Bounds b = new Bounds();
            bool primero = true;
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
            {
                Bounds lb = new Bounds(g.transform.InverseTransformPoint(r.bounds.center), Vector3.zero);
                lb.Encapsulate(g.transform.InverseTransformPoint(r.bounds.min));
                lb.Encapsulate(g.transform.InverseTransformPoint(r.bounds.max));
                if (primero) { b = lb; primero = false; } else b.Encapsulate(lb);
            }
            BoxCollider bc = g.AddComponent<BoxCollider>();
            bc.center = b.center;
            bc.size = new Vector3(Mathf.Max(0.05f, Mathf.Abs(b.size.x)), Mathf.Max(0.05f, Mathf.Abs(b.size.y)), Mathf.Max(0.05f, Mathf.Abs(b.size.z)));
        }
        Agarrable a = g.AddComponent<Agarrable>();
        a.nombre = nombre;
        a.masa = masa;
    }

    static void CrearLavamanos(GameObject ficct)
    {
        Transform g = Grupo("Agua_Lavamanos", raiz);
        foreach (Transform t in ficct.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != "Lavamanos" || t.GetComponent<Lavamanos>() != null) continue;
            BoxCollider bc = t.GetComponent<BoxCollider>();
            if (bc == null) bc = t.gameObject.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            Lavamanos l = t.gameObject.AddComponent<Lavamanos>();
            l.agua = Particulas(g, "Agua", Vector3.zero, Quaternion.Euler(90, 0, 0), Mat("AguaParticula", new Color(0.6f, 0.8f, 1f), false, true), 2);
            l.agua.transform.position = t.position + Vector3.up * 0.35f;
            var main = l.agua.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            main.gravityModifier = 1f;
            main.playOnAwake = false;
        }
    }

    static void CrearExtintores()
    {
        Transform g = Grupo("Extintores", raiz);
        CrearExtintor(g, new Vector3(11.0f, 0f, 6.9f));
        for (int n = 0; n < 5; n++) CrearExtintor(g, new Vector3(16.85f, n * H, 14.3f));
    }

    static void CrearExtintor(Transform p, Vector3 pos)
    {
        GameObject g = new GameObject("Extintor");
        g.transform.SetParent(p, false);
        g.transform.position = pos;
        Extintor x = g.AddComponent<Extintor>();
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.center = new Vector3(0, 0.35f, 0); b.size = new Vector3(0.4f, 0.75f, 0.4f);
        Cilindro("Cilindro", g.transform, new Vector3(0, 0.3f, 0), 0.18f, 0.3f, Mat("RojoExtintor", new Color(0.8f, 0.05f, 0.04f)));
        Cilindro("Valvula", g.transform, new Vector3(0, 0.64f, 0), 0.07f, 0.05f, Mat("Negro", new Color(0.05f, 0.05f, 0.05f)));
        Cubo("Manguera", g.transform, new Vector3(0, 0.6f, 0.12f), new Vector3(0.04f, 0.04f, 0.22f), Mat("Negro", new Color(0.05f, 0.05f, 0.05f)), false);
        Cubo("Etiqueta", g.transform, new Vector3(0, 0.32f, 0.091f), new Vector3(0.1f, 0.14f, 0.005f), Mat("Blanco", Color.white), false);
        ParticleSystem esp = Particulas(g.transform, "Espuma", new Vector3(0, 0.6f, 0.25f), Quaternion.identity, Mat("EspumaParticula", Color.white, false, true), 2);
        x.espuma = esp;
    }

    static void CrearFuegos(SimulacroFICCT sim)
    {
        sim.fuegoOrigen = Fuego("Fuego_Origen_Lab45_Computadora", new Vector3(48.9f, 4 * H, 2.3f), false, 2.0f, 4f);
        Cubo("Computadora_Quemada", sim.fuegoOrigen.transform, new Vector3(0, 0.8f, 0), new Vector3(0.5f, 0.35f, 0.05f), Mat("Negro", new Color(0.03f, 0.03f, 0.03f)), false);
        sim.fuegosQueAparecenConElIncendio = new FuegoFICCT[0];
        sim.propagacion = new[]
        {
            Fuego("Fuego_P4_Pasillo_Lab45", new Vector3(47f, 4 * H, 8.6f), false, 1.5f, 3.5f),
            Fuego("Fuego_Pequeno_P4_PuertaLab47", new Vector3(55.5f, 4 * H, 7.4f), true, 0.9f, 0f),
            Fuego("Fuego_Pequeno_PB_Kiosco", new Vector3(49.6f, 0f, 7.8f), true, 0.9f, 0f),
            Fuego("Fuego_Pequeno_PB_SalaDescanso", new Vector3(49.6f, 0f, 9.8f), true, 0.9f, 0f),
            Fuego("Fuego_P4_Lab43", new Vector3(38f, 4 * H, 3.4f), false, 1.7f, 5f),
            Fuego("Fuego_Pequeno_P3_PuertaAula35", new Vector3(43.45f, 3 * H, 7.3f), true, 1.0f, 0f),
            Fuego("Fuego_P3_PuertaAula37", new Vector3(51.4f, 3 * H, 7.3f), true, 1.1f, 0f),
            Fuego("Fuego_PB_SalaDescanso", new Vector3(52f, 0f, 16f), false, 1.8f, 5f),
            Fuego("Fuego_Pequeno_P1_Aula12", new Vector3(26.8f, H, 20.4f), true, 0.9f, 0f),
            Fuego("Fuego_Pequeno_P2_Banos", new Vector3(57f, 2 * H, 10.5f), true, 0.9f, 0f),
            Fuego("Fuego_P3_Pasillo_Banos", new Vector3(56f, 3 * H, 10.5f), false, 1.6f, 5f),
            Fuego("Fuego_Pequeno_P1_Pasillo", new Vector3(45f, H, 10.5f), true, 0.9f, 0f),
            Fuego("Fuego_P4_Lab47", new Vector3(54f, 4 * H, 3.4f), false, 1.6f, 5f),
        };
        sim.derrumbe = CrearDerrumbe();
    }

    static FuegoFICCT Fuego(string n, Vector3 pos, bool pequeno, float escala, float radioHumo)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(grupoFuegos, false);
        g.transform.position = pos;
        FuegoFICCT f = g.AddComponent<FuegoFICCT>();
        f.pequeno = pequeno;
        f.aguante = 3f;
        f.escalaInicial = pequeno ? 0.6f : 0.6f;
        f.escalaFinal = escala;
        f.segundosCrecer = pequeno ? 15f : 30f;
        f.radioHumo = radioHumo;
        BoxCollider b = g.AddComponent<BoxCollider>();
        b.isTrigger = true;
        b.center = new Vector3(0, 0.6f, 0);
        b.size = new Vector3(1.1f, 1.2f, 1.1f);
        f.llamas = Particulas(g.transform, "Llamas", Vector3.zero, Quaternion.Euler(-90, 0, 0), Mat("FuegoParticula", new Color(1f, 0.55f, 0.15f), true, true), 0);
        f.humo = Particulas(g.transform, "Humo", new Vector3(0, 0.8f, 0), Quaternion.Euler(-90, 0, 0), Mat("HumoParticula", new Color(0.2f, 0.2f, 0.2f), false, true), 1);
        GameObject l = new GameObject("Luz_Fuego");
        l.transform.SetParent(g.transform, false);
        l.transform.localPosition = new Vector3(0, 0.8f, 0);
        Light luz = l.AddComponent<Light>();
        luz.type = LightType.Point; luz.color = new Color(1f, 0.5f, 0.15f); luz.range = pequeno ? 4f : 8f; luz.intensity = pequeno ? 2f : 4f;
        f.luz = luz;
        Cubo("Brasas", g.transform, new Vector3(0, 0.02f, 0), new Vector3(0.8f, 0.04f, 0.8f), Mat("Brasas", new Color(0.25f, 0.06f, 0.02f), true), false);
        return f;
    }

    static RutaBloqueada CrearDerrumbe()
    {
        GameObject g = new GameObject("Derrumbe_Pasillo_Salida_Emergencia");
        g.transform.SetParent(raiz, false);
        g.transform.position = new Vector3(56.9f, 0f, 17.5f);
        RutaBloqueada r = g.AddComponent<RutaBloqueada>();
        GameObject esc = new GameObject("Escombros");
        esc.transform.SetParent(g.transform, false);
        System.Random rr = new System.Random(5);
        for (int k = 0; k < 14; k++)
        {
            float sx = 0.4f + (float)rr.NextDouble() * 0.9f, sy = 0.2f + (float)rr.NextDouble() * 0.9f, sz = 0.3f + (float)rr.NextDouble() * 0.8f;
            GameObject c = Cubo("Escombro", esc.transform, new Vector3(-1.4f + (float)rr.NextDouble() * 2.8f, sy / 2f, -0.6f + (float)rr.NextDouble() * 1.2f),
                                new Vector3(sx, sy, sz), Mat(k % 2 == 0 ? "Concreto" : "Escombro", k % 2 == 0 ? new Color(0.55f, 0.55f, 0.52f) : new Color(0.4f, 0.37f, 0.33f)), true);
            c.transform.rotation = Quaternion.Euler((float)rr.NextDouble() * 30f, (float)rr.NextDouble() * 90f, (float)rr.NextDouble() * 30f);
        }
        GameObject viga = Cubo("Viga_Caida", esc.transform, new Vector3(0, 1.1f, 0), new Vector3(3.4f, 0.3f, 0.3f), Mat("Concreto", new Color(0.55f, 0.55f, 0.52f)), true);
        viga.transform.localRotation = Quaternion.Euler(0, 10, 25);
        r.escombros = esc;
        NavMeshObstacle o = g.AddComponent<NavMeshObstacle>();
        o.shape = NavMeshObstacleShape.Box;
        o.center = new Vector3(0, 1.2f, 0);
        o.size = new Vector3(3.6f, 2.4f, 1.6f);
        o.carving = true;
        o.carveOnlyStationary = false;
        r.obstaculo = o;
        EscombrosBloqueo eb = esc.AddComponent<EscombrosBloqueo>();
        eb.ruta = r;
        FuegoFICCT f = Fuego("Fuego_Derrumbe", new Vector3(56.9f, 0f, 16.4f), true, 1.0f, 0f);
        f.transform.SetParent(g.transform, true);
        r.fuego = f;
        List<SenalSalida> afectadas = new List<SenalSalida>();
        foreach (string n in new[] { "Senal_Salida_Patio_Dentro", "Senal_Salida_Patio_Fuera" })
        {
            GameObject s = GameObject.Find(n);
            if (s != null) { AgregarSenal(s.transform); SenalSalida ss = s.GetComponent<SenalSalida>(); if (ss != null) afectadas.Add(ss); }
        }
        r.senalesAfectadas = afectadas.ToArray();
        return r;
    }

    static ParticleSystem Particulas(Transform p, string n, Vector3 pos, Quaternion rot, Material m, int tipo)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        var em = ps.emission;
        var sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Cone;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        Gradient gr = new Gradient();
        if (tipo == 0)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.3f), new Color(1f, 0.4f, 0.05f));
            main.maxParticles = 250;
            em.rateOverTime = 45f;
            sh.angle = 12f; sh.radius = 0.35f;
            gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.25f, 0.05f), 0.7f) },
                       new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
        }
        else if (tipo == 1)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            main.startColor = new Color(0.22f, 0.22f, 0.22f, 0.6f);
            main.maxParticles = 160;
            em.rateOverTime = 12f;
            sh.angle = 30f; sh.radius = 0.5f;
            gr.SetKeys(new[] { new GradientColorKey(new Color(0.3f, 0.3f, 0.3f), 0f), new GradientColorKey(new Color(0.15f, 0.15f, 0.15f), 1f) },
                       new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.6f, 0.15f), new GradientAlphaKey(0f, 1f) });
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.5f));
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.25f);
            main.startColor = new Color(0.95f, 0.97f, 1f, 0.8f);
            main.maxParticles = 300;
            main.gravityModifier = 0.3f;
            em.rateOverTime = 90f;
            sh.angle = 8f; sh.radius = 0.03f;
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                       new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2.5f));
        }
        col.color = gr;
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        return ps;
    }

    static void CrearPersonas()
    {
        Transform pb = Grupo("PB", grupoPersonas), p1 = Grupo("Piso1", grupoPersonas), p2 = Grupo("Piso2", grupoPersonas),
                  p3 = Grupo("Piso3", grupoPersonas), p4 = Grupo("Piso4", grupoPersonas);
        Color rojo = new Color(0.8f, 0.08f, 0.08f), negro = new Color(0.07f, 0.07f, 0.08f);

        PersonaFICCT g = Sentada(pb, "Guardia", new Vector3(23.11f, 0, 15.38f), 180, TipoPersona.Personal);
        g.esGuardia = true;
        Transform rg = Grupo("Ruta_Guardia_Centros_Internos", grupoRutas);
        g.rutaGuardia = new[] { Punto("CI_Sistemas", rg, new Vector3(24.4f, 0, 13.67f)), Punto("CI_Redes", rg, new Vector3(45.05f, 0, 4.3f)), Punto("CI_Informatica", rg, new Vector3(49.6f, 0, 19.8f)) };
        Vestir(g, rojo, negro); Gorra(g, negro);
        Taza(Sentada(pb, "Docente_Cafe_1", new Vector3(13.21f, 0, 18.525f), 0, TipoPersona.Docente));
        Taza(Sentada(pb, "Docente_Cafe_2", new Vector3(14.31f, 0, 16.625f), 180, TipoPersona.Docente));
        Taza(DePie(pb, "Docente_Cafe_3", new Vector3(15.0f, 0, 19.6f), 90, TipoPersona.Docente, Actividad.TomandoCafe));
        DePie(pb, "Estudiante_Bano_Damas", new Vector3(62.6f, 0, 13.6f), 90, TipoPersona.Estudiante, Actividad.Parado, true);
        Sentada(pb, "Estudiante_Biblioteca_1", new Vector3(36.87f, 0, 9.40f), -90, TipoPersona.Estudiante);
        Sentada(pb, "Estudiante_Biblioteca_2", new Vector3(38.33f, 0, 10.30f), 90, TipoPersona.Estudiante);
        Sentada(pb, "Estudiante_Biblioteca_3", new Vector3(34.83f, 0, 11.65f), 90, TipoPersona.Estudiante);
        Sentada(pb, "Estudiante_Biblioteca_4", new Vector3(39.27f, 0, 14.80f), -90, TipoPersona.Estudiante);
        Sentada(pb, "Estudiante_Biblioteca_5", new Vector3(33.37f, 0, 17.05f), -90, TipoPersona.Estudiante);
        Sentada(pb, "Bibliotecaria", new Vector3(31.42f, 0, 7.9f), -90, TipoPersona.Personal, true);
        PersonaFICCT ciR = Sentada(pb, "Encargado_CI_Redes", new Vector3(47.71f, 0, 6.6f), 90, TipoPersona.Estudiante);
        PersonaFICCT ciI = Sentada(pb, "Encargado_CI_Informatica", new Vector3(42.3f, 0, 19.8f), -90, TipoPersona.Estudiante);
        PersonaFICCT ciS = Sentada(pb, "Encargado_CI_Sistemas", new Vector3(28.85f, 0, 18.93f), -90, TipoPersona.Estudiante);
        ciS.centroInterno = 1; ciR.centroInterno = 2; ciI.centroInterno = 3;
        ciS.esEncargadoCI = ciR.esEncargadoCI = ciI.esEncargadoCI = true;
        PersonaFICCT cel = Crear(pb, "Estudiante_Celular_CI_Redes", new Vector3(44.55f, 0, 7.45f), 270, TipoPersona.Estudiante, Actividad.Sentado);
        cel.centroInterno = 2; Celular(cel);
        DePie(pb, "Vendedora_Kiosco", new Vector3(51.85f, 0, 6.8f), 90, TipoPersona.Personal, Actividad.Parado, true);
        DePie(pb, "Estudiante_Comprando_Kiosco", new Vector3(53.9f, 0, 6.8f), -90, TipoPersona.Estudiante, Actividad.Comprando);
        Sentada(pb, "Cajero_Cajas", new Vector3(26.74f, 0, 9.825f), 90, TipoPersona.Personal);
        Caminante(pb, "Estudiante_Caminando_PB_1", TipoPersona.Estudiante, new Vector3(12, 0, 9.5f), new Vector3(22, 0, 9f), new Vector3(28, 0, 4.2f), new Vector3(45, 0, 4.2f), new Vector3(56.9f, 0, 8f), new Vector3(45, 0, 4.2f), new Vector3(28, 0, 4.2f));
        Caminante(pb, "Estudiante_Caminando_PB_2", TipoPersona.Estudiante, new Vector3(20, 0, 8f), new Vector3(35.85f, 0, 4.0f), new Vector3(35.85f, 0, 6.8f), new Vector3(35.85f, 0, 4.0f));
        Caminante(pb, "Estudiante_Caminando_PB_3", TipoPersona.Estudiante, new Vector3(4.5f, 0, 11f), new Vector3(4.5f, 0, 6.5f), new Vector3(10.5f, 0, 5.5f), new Vector3(16f, 0, 10f));
        Caminante(pb, "Docente_Caminando_PB", TipoPersona.Docente, new Vector3(17f, 0, 13.9f), new Vector3(23.8f, 0, 11.8f), new Vector3(12f, 0, 11f));

        float y = H;
        PersonaFICCT dormido = Crear(p1, "Estudiante_Durmiendo_Terraza", new Vector3(-1.5f, y, 8.0f), 0, TipoPersona.Estudiante, Actividad.Acostado);
        Celular(DePie(p1, "Estudiante_Celular_Balcon_1", new Vector3(-2.5f, y, 12.0f), -90, TipoPersona.Estudiante, Actividad.Parado));
        Celular(DePie(p1, "Estudiante_Celular_Balcon_2", new Vector3(-2.5f, y, 4.5f), -90, TipoPersona.Estudiante, Actividad.Parado, true));
        PersonaFICCT shock = DePie(p1, "Estudiante_En_Shock_Puerta_Aula12", new Vector3(33.39f, y, 15.15f), 180, TipoPersona.Estudiante, Actividad.Parado);
        shock.bloqueaPuerta = true;
        NavMeshObstacle obs = shock.gameObject.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Capsule; obs.radius = 0.5f; obs.height = 1.8f; obs.center = new Vector3(0, 0.9f, 0); obs.carving = true; obs.enabled = false;
        DePie(p1, "Docente_Aula12", new Vector3(26.2f, y, 17.9f), 90, TipoPersona.Docente, Actividad.Ensenando);
        foreach (Vector3 v in new[] { new Vector3(28.3f, y, 16.07f), new Vector3(28.3f, y, 18.525f), new Vector3(29.4f, y, 20.38f), new Vector3(30.5f, y, 16.67f), new Vector3(30.5f, y, 17.925f), new Vector3(31.6f, y, 19.78f) })
            Sentada(p1, "Estudiante_Aula12", v, 90, TipoPersona.Estudiante);
        CrearDocenteFoto(p1, "Docente_1_Piso1", new Vector3(26.5f, y, 10.5f), -90f, 1, "Tex_Pant_Khaki.png", 1.02f);
        CrearDocenteFoto(p1, "Docente_3_Descanso_P1", new Vector3(21.3f, y + H / 2f, 18.8f), 180f, 3, "Tex_Pant_Negro.png", 0.99f);
        Caminante(p1, "Estudiante_Caminando_P1", TipoPersona.Estudiante, new Vector3(28, y, 10f), new Vector3(33.39f, y, 13.9f), new Vector3(33.39f, y, 15.7f), new Vector3(33.39f, y, 13.9f), new Vector3(52f, y, 10f));

        y = 2 * H;
        DePie(p2, "Docente_Aula24", new Vector3(41.4f, y, 17.9f), -90, TipoPersona.Docente, Actividad.Ensenando);
        int k24 = 0;
        foreach (Vector3 v in new[] { new Vector3(39.38f, y, 16.07f), new Vector3(39.38f, y, 18.525f), new Vector3(38.28f, y, 20.38f), new Vector3(37.18f, y, 16.67f), new Vector3(37.18f, y, 17.925f) })
        {
            PersonaFICCT e24 = Sentada(p2, "Estudiante_Aula24", v, -90, TipoPersona.Estudiante);
            if (k24++ < 2)
            {
                e24.vuelveMochila = true;
                e24.name = "Estudiante_Vuelve_Por_Mochila_Aula24";
                GameObject mo = Cubo("Mochila_Olvidada", grupoPersonas, Vector3.zero, new Vector3(0.32f, 0.42f, 0.16f), Mat("Mochila_Olvidada_" + k24, k24 == 1 ? new Color(0.55f, 0.1f, 0.35f) : new Color(0.1f, 0.35f, 0.5f)), true);
                mo.transform.position = new Vector3(v.x + 0.5f, y + 0.96f, v.z);
                HacerAgarrable(mo, "la mochila olvidada", 2f);
                e24.mochila = mo.GetComponent<Agarrable>();
            }
        }
        DePie(p2, "Estudiante_Aturdido_P2", new Vector3(24f, y, 11f), 200, TipoPersona.Estudiante, Actividad.Parado).segundosShock = 18f;
        PersonaFICCT herido1 = Crear(p2, "Herido_Bano_Hombres_P2", new Vector3(61.2f, y, 16.5f), -90, TipoPersona.Estudiante, Actividad.SentadoEnPiso);
        Rescate(herido1, "¡AYUDA!");
        PersonaFICCT deso = DePie(p2, "Estudiante_Desorientado_P2", new Vector3(21.2f, y, 9.6f), 30, TipoPersona.Estudiante, Actividad.Parado);
        deso.desorientada = true;
        deso.globoAyuda = Globo(deso.transform, "¿ ? ?");
        Sentada(p2, "Director_Carrera_Sistemas", new Vector3(11.7f, y, 17.725f), 0, TipoPersona.Docente);
        CrearDocenteFoto(p2, "Docente_2_Piso2", new Vector3(26.5f, y, 10.5f), -90f, 2, "Tex_Pant_Negro.png", 1.02f);
        CrearDocenteFoto(p2, "Docente_4_Descanso_P2", new Vector3(21.3f, y + H / 2f, 18.6f), 180f, 4, "Tex_Pant_AzulOscuro.png", 1.01f);
        Caminante(p2, "Estudiante_Caminando_P2", TipoPersona.Estudiante, new Vector3(30, y, 10f), new Vector3(56, y, 10.5f));

        y = 3 * H;
        DePie(p3, "Estudiante_Exponiendo_Aula33", new Vector3(41.4f, y, 2.4f), -90, TipoPersona.Estudiante, Actividad.Exponiendo);
        Diapositiva(new Vector3(42.24f, y + 1.45f, 3.425f));
        foreach (Vector3 v in new[] { new Vector3(39.3f, y, 1.02f), new Vector3(39.3f, y, 3.4f), new Vector3(38.2f, y, 1.62f), new Vector3(38.2f, y, 5.18f), new Vector3(37.1f, y, 2.8f) })
            Sentada(p3, "Estudiante_Aula33", v, -90, TipoPersona.Estudiante);
        PersonaFICCT atrapado = DePie(p3, "Atrapado_Ventana_Aula35", new Vector3(47.5f, y, 0.8f), 180, TipoPersona.Estudiante, Actividad.Parado);
        Rescate(atrapado, "¡AYUDA!"); atrapado.pideAyudaEnVentana = true;
        foreach (float xv in new float[] { 54.4f, 55.3f })
        {
            PersonaFICCT at = DePie(p3, "Atrapado_Ventana_Aula37", new Vector3(xv, y, 0.8f), 180, TipoPersona.Estudiante, Actividad.Parado);
            Rescate(at, "¡AYUDA!"); at.pideAyudaEnVentana = true;
        }
        DePie(p3, "Estudiante_Aturdido_P3", new Vector3(30f, y, 11f), 120, TipoPersona.Estudiante, Actividad.Parado).segundosShock = 25f;
        Sentada(p3, "Secretaria_Decanato", new Vector3(7.97f, y, 15.22f), 0, TipoPersona.Personal, true);
        CrearDecano(p3, new Vector3(11.8f, y, 17.0f), -90f);
        CrearVicedecano(p3, new Vector3(4.5f, y, 4.4f), 90f);
        Caminante(p3, "Estudiante_Caminando_P3", TipoPersona.Estudiante, new Vector3(25, y, 10f), new Vector3(55, y, 10f));

        y = 4 * H;
        PersonaFICCT aux1 = CrearAuxiliar(p4, "Auxiliar_Laboratorio_1_Sala_Auxiliares", new Vector3(17.5f, y, 4.0f), 0, Actividad.SentadoEnPiso, false);
        RescateConRol(aux1, "AUXILIAR", "", true, 10);
        PersonaFICCT aux2 = CrearAuxiliar(p4, "Auxiliar_Laboratorio_2_Lab48", new Vector3(51.4f, y, 16.5f), 180, Actividad.Parado, true);
        RescateConRol(aux2, "AUXILIAR", "", false, 10);
        DePie(p4, "Docente_Lab45", new Vector3(43.4f, y, 3.425f), 90, TipoPersona.Docente, Actividad.Ensenando);
        foreach (Vector3 v in new[] { new Vector3(45.72f, y, 1.03f), new Vector3(45.72f, y, 1.75f), new Vector3(46.97f, y, 4.38f), new Vector3(46.97f, y, 5.1f), new Vector3(48.22f, y, 1.75f) })
            Sentada(p4, "Estudiante_Lab45", v, 90, TipoPersona.Estudiante);
        foreach (Vector3 v in new[] { new Vector3(28.32f, y, 15.505f), new Vector3(29.57f, y, 19.575f), new Vector3(30.82f, y, 16.945f) })
            Audifonos(Sentada(p4, "Estudiante_Audifonos_Lab42", v, 90, TipoPersona.Estudiante));
        DePie(p4, "Docente_Lab41", new Vector3(27.3f, y, 3.425f), 90, TipoPersona.Docente, Actividad.Ensenando);
        foreach (Vector3 v in new[] { new Vector3(29.82f, y, 1.03f), new Vector3(31.07f, y, 5.1f), new Vector3(32.32f, y, 2.47f) })
            Sentada(p4, "Estudiante_Lab41", v, 90, TipoPersona.Estudiante);
        float cx = 8.225f;
        Vector3[] aud =
        {
            new Vector3(7.375f, y, 3.37f), new Vector3(6.695f, y, 3.37f), new Vector3(9.075f, y, 4.52f), new Vector3(9.755f, y, 4.52f), new Vector3(6.015f, y, 5.67f),
            new Vector3(7.375f, y, 6.82f), new Vector3(10.435f, y, 6.82f), new Vector3(9.075f, y, 7.97f), new Vector3(6.695f, y, 9.12f), new Vector3(9.755f, y, 10.27f)
        };
        foreach (Vector3 v in aud) Sentada(p4, "Estudiante_Auditorio", v, 0, TipoPersona.Estudiante, false, true);
        DePie(p4, "Docente_Auditorio", new Vector3(cx + 1.3f, y + 0.3f, 1.5f), 0, TipoPersona.Docente, Actividad.Ensenando);
        PersonaFICCT herido3 = Crear(p4, "Herido_Auditorio", new Vector3(cx, y, 5.7f), 0, TipoPersona.Estudiante, Actividad.SentadoEnPiso);
        Rescate(herido3, "¡AYUDA!");
        Sentada(p4, "Encargado_Sala_Computo", new Vector3(25.13f, y, 3.025f), 0, TipoPersona.Personal);
        Caminante(p4, "Estudiante_Caminando_P4", TipoPersona.Estudiante, new Vector3(30, y, 10f), new Vector3(36, y, 10.5f), new Vector3(30, y, 11f));
    }

    static PersonaFICCT Sentada(Transform p, string n, Vector3 pos, float yawSilla, TipoPersona t, bool mujer = false, bool sillaPaleta = false)
    {
        PersonaFICCT q = Crear(p, n, pos, yawSilla + 180f, t, Actividad.Sentado, mujer);
        return q;
    }

    static PersonaFICCT DePie(Transform p, string n, Vector3 pos, float yaw, TipoPersona t, Actividad a, bool mujer = false)
    {
        return Crear(p, n, pos, yaw, t, a, mujer);
    }

    static PersonaFICCT Caminante(Transform p, string n, TipoPersona t, params Vector3[] ruta)
    {
        Vector3 ini = Sobre(ruta[0]);
        PersonaFICCT q = Crear(p, n, ini, 0, t, Actividad.Caminar);
        Transform gr = Grupo("Ruta_" + (++nRuta) + "_" + n, grupoRutas);
        List<Transform> pts = new List<Transform>();
        for (int i = 0; i < ruta.Length; i++) pts.Add(Punto("P" + i, gr, Sobre(ruta[i])));
        q.rutaRutina = pts.ToArray();
        q.GetComponent<NavMeshAgent>().enabled = true;
        return q;
    }

    static Vector3 Sobre(Vector3 v)
    {
        NavMeshHit h;
        return NavMesh.SamplePosition(v, out h, 2f, NavMesh.AllAreas) ? h.position : v;
    }

    static void Rescate(PersonaFICCT q, string texto)
    {
        q.necesitaRescate = true;
        q.globoAyuda = Globo(q.transform, texto);
        q.salidaPreferida = null;
    }

    static void RescateConRol(PersonaFICCT q, string rol, string estadoBlanco, bool herido, int puntos)
    {
        q.necesitaRescate = true;
        q.rolEtiqueta = rol;
        q.estaHerido = herido;
        q.puntosRescate = puntos;
        q.globoBillboard = true;
        q.globoAyuda = GloboConEstado(q.transform, rol, estadoBlanco, q.actividad == Actividad.SentadoEnPiso ? 1.55f : 2.3f);
        q.salidaPreferida = null;
    }

    static GameObject Globo(Transform p, string texto)
    {
        GameObject g = new GameObject("Globo_Ayuda");
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(0, 2.2f, 0);
        foreach (float yaw in new float[] { 0f, 180f })
        {
            GameObject t = new GameObject("Texto");
            t.transform.SetParent(g.transform, false);
            t.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            TextMeshPro tmp = t.AddComponent<TextMeshPro>();
            tmp.text = texto; tmp.fontSize = 4f; tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center; tmp.color = new Color(1f, 0.85f, 0.1f);
            tmp.rectTransform.sizeDelta = new Vector2(2f, 0.6f);
        }
        g.SetActive(false);
        return g;
    }

    static GameObject GloboConEstado(Transform p, string rol, string estadoBlanco, float altura)
    {
        GameObject g = new GameObject("Globo_Ayuda");
        g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(0, altura, 0);

        GameObject tRol = new GameObject("Texto");
        tRol.transform.SetParent(g.transform, false);
        tRol.transform.localPosition = new Vector3(0, 0.18f, 0);
        TextMeshPro tmpRol = tRol.AddComponent<TextMeshPro>();
        tmpRol.text = rol;
        tmpRol.fontSize = 3.5f;
        tmpRol.fontStyle = FontStyles.Bold;
        tmpRol.alignment = TextAlignmentOptions.Center;
        tmpRol.color = new Color(1f, 0.85f, 0.1f);
        tmpRol.rectTransform.sizeDelta = new Vector2(4.6f, 0.6f);

        if (!string.IsNullOrEmpty(estadoBlanco))
        {
            GameObject tEst = new GameObject("Texto_Estado");
            tEst.transform.SetParent(g.transform, false);
            tEst.transform.localPosition = new Vector3(0, -0.14f, 0);
            TextMeshPro tmpEst = tEst.AddComponent<TextMeshPro>();
            tmpEst.text = estadoBlanco;
            tmpEst.fontSize = 2.3f;
            tmpEst.fontStyle = FontStyles.Bold;
            tmpEst.alignment = TextAlignmentOptions.Center;
            tmpEst.color = Color.white;
            tmpEst.rectTransform.sizeDelta = new Vector2(4.8f, 0.5f);
        }
        else
        {
            tRol.transform.localPosition = Vector3.zero;
        }

        g.SetActive(false);
        return g;
    }

    static readonly Color[] PIEL = { new Color(0.87f, 0.68f, 0.52f), new Color(0.76f, 0.56f, 0.4f), new Color(0.62f, 0.43f, 0.3f), new Color(0.93f, 0.76f, 0.62f) };
    static readonly Color[] CAMISA_EST = { new Color(0.15f, 0.35f, 0.75f), new Color(0.85f, 0.2f, 0.25f), new Color(0.2f, 0.6f, 0.3f), new Color(0.95f, 0.75f, 0.15f),
                                           new Color(0.55f, 0.2f, 0.65f), new Color(0.95f, 0.95f, 0.95f), new Color(0.1f, 0.6f, 0.7f), new Color(0.95f, 0.45f, 0.1f), new Color(0.2f, 0.2f, 0.22f) };
    static readonly Color[] PANT_EST = { new Color(0.15f, 0.22f, 0.42f), new Color(0.1f, 0.1f, 0.12f), new Color(0.35f, 0.35f, 0.38f), new Color(0.25f, 0.3f, 0.5f) };
    static readonly Color[] SACO_DOC = { new Color(0.18f, 0.2f, 0.28f), new Color(0.3f, 0.3f, 0.32f), new Color(0.35f, 0.25f, 0.18f), new Color(0.12f, 0.12f, 0.14f) };
    static readonly Color[] PELO_JOVEN = { new Color(0.08f, 0.06f, 0.05f), new Color(0.25f, 0.15f, 0.08f), new Color(0.12f, 0.09f, 0.07f) };

    static PersonaFICCT Crear(Transform padre, string n, Vector3 pos, float yaw, TipoPersona tipo, Actividad act, bool mujer = false)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(padre, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        NavMeshAgent ag = g.AddComponent<NavMeshAgent>();
        ag.radius = 0.25f; ag.height = 1.75f; ag.baseOffset = 0f;
        ag.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
        ag.avoidancePriority = rnd.Next(30, 70);
        ag.enabled = act == Actividad.Caminar;
        CapsuleCollider cc = g.AddComponent<CapsuleCollider>();
        cc.isTrigger = false; cc.center = new Vector3(0, 0.9f, 0); cc.height = 1.8f; cc.radius = 0.28f;
        PersonaFICCT q = g.AddComponent<PersonaFICCT>();
        q.tipo = tipo;
        q.actividad = act;
        q.velocidad = tipo == TipoPersona.Docente ? 1.1f + (float)rnd.NextDouble() * 0.4f : 1.3f + (float)rnd.NextDouble() * 0.9f;
        q.salidaPreferida = salidas[rnd.Next(salidas.Length)];
        if (tipo == TipoPersona.Docente) { q.puntosRescate = 50; q.rolEtiqueta = "DOCENTE"; }

        bool docente = tipo == TipoPersona.Docente;
        Color piel = PIEL[rnd.Next(PIEL.Length)];
        Color camisa = docente ? SACO_DOC[rnd.Next(SACO_DOC.Length)] : CAMISA_EST[rnd.Next(CAMISA_EST.Length)];
        Color pant = docente ? (rnd.Next(2) == 0 ? new Color(0.25f, 0.25f, 0.27f) : new Color(0.1f, 0.1f, 0.12f)) : PANT_EST[rnd.Next(PANT_EST.Length)];
        if (tipo == TipoPersona.Personal) { camisa = new Color(0.9f, 0.9f, 0.88f); pant = new Color(0.12f, 0.12f, 0.15f); }
        Color pelo = docente ? (rnd.Next(2) == 0 ? new Color(0.72f, 0.72f, 0.72f) : new Color(0.55f, 0.55f, 0.55f)) : PELO_JOVEN[rnd.Next(PELO_JOVEN.Length)];
        if (!docente && tipo == TipoPersona.Estudiante && !mujer) mujer = rnd.Next(3) == 0;
        float escala = docente ? 1.02f : 0.94f + (float)rnd.NextDouble() * 0.1f;

        Transform cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(g.transform, false);
        cuerpo.localScale = Vector3.one * escala;
        Material mPiel = Mat("Piel_" + ColorHex(piel), piel), mCam = Mat("Ropa_" + ColorHex(camisa), camisa), mPan = Mat("Ropa_" + ColorHex(pant), pant);
        Material mPelo = Mat("Pelo_" + ColorHex(pelo), pelo), mZap = Mat("Zapato", new Color(0.08f, 0.06f, 0.05f));
        float anchoTorso = docente ? 0.46f : 0.4f;

        foreach (int lado in new[] { -1, 1 })
        {
            Transform cad = Piv(lado < 0 ? "CaderaI" : "CaderaD", cuerpo, new Vector3(lado * 0.1f, 0.9f, 0));
            Cubo("Muslo", cad, new Vector3(0, -0.22f, 0), new Vector3(0.15f, 0.46f, 0.17f), mPan, false).name = "Muslo";
            Transform rod = Piv(lado < 0 ? "RodillaI" : "RodillaD", cad, new Vector3(0, -0.45f, 0));
            Cubo("Canilla", rod, new Vector3(0, -0.21f, 0), new Vector3(0.13f, 0.42f, 0.15f), mPan, false);
            Cubo("Zapato", rod, new Vector3(0, -0.41f, 0.05f), new Vector3(0.13f, 0.08f, 0.27f), mZap, false);
            Transform hom = Piv(lado < 0 ? "HombroI" : "HombroD", cuerpo, new Vector3(lado * (anchoTorso / 2f + 0.06f), 1.45f, 0));
            Cubo("Brazo", hom, new Vector3(0, -0.28f, 0), new Vector3(0.11f, 0.56f, 0.12f), mCam, false);
            Esfera("Mano", hom, new Vector3(0, -0.6f, 0), Vector3.one * 0.1f, mPiel);
        }
        Cubo("Cintura", cuerpo, new Vector3(0, 0.93f, 0), new Vector3(anchoTorso - 0.02f, 0.12f, 0.22f), mPan, false);
        Cubo("Torso", cuerpo, new Vector3(0, 1.2f, 0), new Vector3(anchoTorso, 0.6f, docente ? 0.27f : 0.24f), mCam, false);
        Cubo("Cuello", cuerpo, new Vector3(0, 1.53f, 0), new Vector3(0.1f, 0.08f, 0.1f), mPiel, false);
        if (docente)
        {
            Cubo("Camisa", cuerpo, new Vector3(0, 1.36f, 0.136f), new Vector3(0.13f, 0.26f, 0.01f), Mat("Blanco", Color.white), false);
            Cubo("Corbata", cuerpo, new Vector3(0, 1.28f, 0.142f), new Vector3(0.05f, 0.3f, 0.01f), Mat("Corbata" + rnd.Next(3), rnd.Next(2) == 0 ? new Color(0.55f, 0.08f, 0.1f) : new Color(0.1f, 0.2f, 0.5f)), false);
        }
        else if (tipo == TipoPersona.Estudiante)
        {
            Color mc = CAMISA_EST[rnd.Next(CAMISA_EST.Length)] * 0.7f;
            Cubo("Mochila", cuerpo, new Vector3(0, 1.2f, -0.19f), new Vector3(0.3f, 0.4f, 0.14f), Mat("Mochila_" + ColorHex(mc), mc), false);
        }
        Transform cab = Piv("Cabeza", cuerpo, new Vector3(0, 1.57f, 0));
        Esfera("Cara", cab, new Vector3(0, 0.13f, 0), new Vector3(0.22f, 0.26f, 0.23f), mPiel);
        Esfera("Pelo", cab, new Vector3(0, 0.19f, -0.02f), new Vector3(0.24f, 0.2f, 0.24f), mPelo);
        if (mujer) Cubo("Pelo_Largo", cab, new Vector3(0, 0.05f, -0.08f), new Vector3(0.24f, 0.32f, 0.1f), mPelo, false);
        Material mNeg = Mat("Negro", new Color(0.03f, 0.03f, 0.03f));
        Cubo("Ojo", cab, new Vector3(-0.05f, 0.15f, 0.112f), new Vector3(0.03f, 0.03f, 0.01f), mNeg, false);
        Cubo("Ojo", cab, new Vector3(0.05f, 0.15f, 0.112f), new Vector3(0.03f, 0.03f, 0.01f), mNeg, false);
        if (docente)
        {
            Cubo("Lente", cab, new Vector3(-0.05f, 0.15f, 0.118f), new Vector3(0.07f, 0.05f, 0.005f), mNeg, false);
            Cubo("Lente", cab, new Vector3(0.05f, 0.15f, 0.118f), new Vector3(0.07f, 0.05f, 0.005f), mNeg, false);
            Cubo("Puente", cab, new Vector3(0, 0.155f, 0.118f), new Vector3(0.04f, 0.01f, 0.005f), mNeg, false);
            if (!mujer && rnd.Next(2) == 0) Cubo("Barba", cab, new Vector3(0, 0.03f, 0.1f), new Vector3(0.17f, 0.09f, 0.05f), mPelo, false);
            Cubo("Arrugas", cab, new Vector3(0, 0.22f, 0.105f), new Vector3(0.1f, 0.006f, 0.005f), Mat("Arruga", piel * 0.8f), false);
        }
        return q;
    }

    static PersonaFICCT CrearDecano(Transform padre, Vector3 pos, float yaw)
    {
        PersonaFICCT q = CrearPersonaEstiloJuego(padre, "Decano", pos, yaw, 1.07f, 0.45f, 0.25f,
            new Color(0.78f, 0.58f, 0.44f), new Color(0.10f, 0.10f, 0.12f), new Color(0.10f, 0.10f, 0.12f),
            new Color(0.06f, 0.05f, 0.05f), Color.white, null, true, false, false, null, false, true);
        q.requiereTeclaB = true;
        RescateConRol(q, "DECANO", "Está herido · Necesita ayuda", true, 100);
        return q;
    }

    static PersonaFICCT CrearVicedecano(Transform padre, Vector3 pos, float yaw)
    {
        PersonaFICCT q = CrearPersonaEstiloJuego(padre, "Vicedecano", pos, yaw, 0.94f, 0.54f, 0.32f,
            new Color(0.87f, 0.68f, 0.54f), new Color(0.10f, 0.10f, 0.12f), new Color(0.10f, 0.10f, 0.12f),
            new Color(0.56f, 0.56f, 0.58f), Color.white, new Color(0.42f, 0.63f, 0.85f), false, false, false, null, false, false);
        q.requiereTeclaB = true;
        RescateConRol(q, "VICEDECANO", "Está herido · Necesita ayuda", true, 90);
        return q;
    }

    static PersonaFICCT CrearDocenteFoto(Transform padre, string nombre, Vector3 pos, float yaw, int numDoc, string texPant, float escala)
    {
        PersonaFICCT q;
        if (numDoc == 1)
        {
            q = CrearPersonaEstiloJuego(padre, nombre, pos, yaw, escala, 0.48f, 0.27f,
                new Color(0.82f, 0.62f, 0.47f), new Color(0.12f, 0.16f, 0.26f), new Color(0.72f, 0.70f, 0.64f),
                new Color(0.08f, 0.07f, 0.06f), new Color(0.48f, 0.66f, 0.88f), null, false, false, false, new Color(0.08f, 0.07f, 0.06f), true, false,
                new Color(0.42f, 0.25f, 0.14f), true, false);
        }
        else if (numDoc == 2)
        {
            q = CrearPersonaEstiloJuego(padre, nombre, pos, yaw, escala, 0.47f, 0.26f,
                new Color(0.86f, 0.67f, 0.52f), new Color(0.65f, 0.78f, 0.90f), new Color(0.10f, 0.10f, 0.12f),
                new Color(0.10f, 0.09f, 0.09f), new Color(0.65f, 0.78f, 0.90f), null, false, true, false, new Color(0.14f, 0.12f, 0.11f), false, false,
                new Color(0.08f, 0.08f, 0.09f), false, true);
        }
        else if (numDoc == 3)
        {
            q = CrearPersonaEstiloJuego(padre, nombre, pos, yaw, escala, 0.43f, 0.24f,
                new Color(0.82f, 0.65f, 0.52f), new Color(0.10f, 0.10f, 0.12f), new Color(0.10f, 0.10f, 0.12f),
                new Color(0.72f, 0.72f, 0.72f), new Color(0.50f, 0.66f, 0.84f), new Color(0.92f, 0.90f, 0.84f), false, false, false, new Color(0.72f, 0.72f, 0.72f), false, false);
        }
        else
        {
            q = CrearPersonaEstiloJuego(padre, nombre, pos, yaw, escala, 0.45f, 0.25f,
                new Color(0.88f, 0.70f, 0.56f), new Color(0.12f, 0.16f, 0.28f), new Color(0.12f, 0.16f, 0.28f),
                new Color(0.07f, 0.06f, 0.06f), Color.white, new Color(0.10f, 0.18f, 0.36f), false, true, true, null, false, false);
        }
        q.requiereTeclaB = true;
        RescateConRol(q, "DOCENTE", "Necesito ayuda", false, 50);
        return q;
    }

    static PersonaFICCT CrearPersonaEstiloJuego(Transform padre, string nombre, Vector3 pos, float yaw, float escala,
        float anchoTorso, float profTorso, Color piel, Color saco, Color pant, Color pelo,
        Color camisa, Color? corbata, bool camisaRayas, bool conLentes, bool lentesDelgados, Color? barba,
        bool lentesColgados, bool pinDorado, Color? cinturon = null, bool bigoteSolo = false, bool reloj = false)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        NavMeshAgent ag = g.AddComponent<NavMeshAgent>();
        ag.radius = 0.25f; ag.height = 1.75f; ag.baseOffset = 0f;
        ag.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
        ag.avoidancePriority = 45;
        ag.enabled = false;
        CapsuleCollider cc = g.AddComponent<CapsuleCollider>();
        cc.isTrigger = false; cc.center = new Vector3(0, 0.9f, 0); cc.height = 1.8f; cc.radius = 0.28f;
        PersonaFICCT q = g.AddComponent<PersonaFICCT>();
        q.tipo = TipoPersona.Docente;
        q.actividad = Actividad.Parado;
        q.velocidad = 1.25f;
        q.salidaPreferida = salidas[rnd.Next(salidas.Length)];

        Transform cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(g.transform, false);
        cuerpo.localScale = Vector3.one * escala;

        Material mPiel = Mat("Piel_" + nombre, piel);
        Material mSaco = Mat("Saco_" + nombre, saco);
        Material mPan = Mat("Pant_" + nombre, pant);
        Material mPelo = Mat("Pelo_" + nombre, pelo);
        Material mZap = Mat("Zapato", new Color(0.08f, 0.06f, 0.05f));
        Material mNeg = Mat("Negro", new Color(0.03f, 0.03f, 0.03f));
        Material mCam = camisaRayas ? MatCamisaRayas() : Mat("Camisa_" + nombre, camisa);
        float zFrente = profTorso / 2f;

        foreach (int lado in new[] { -1, 1 })
        {
            Transform cad = Piv(lado < 0 ? "CaderaI" : "CaderaD", cuerpo, new Vector3(lado * (anchoTorso * 0.23f), 0.9f, 0));
            Cubo("Muslo", cad, new Vector3(0, -0.22f, 0), new Vector3(0.15f, 0.46f, 0.17f), mPan, false);
            Transform rod = Piv(lado < 0 ? "RodillaI" : "RodillaD", cad, new Vector3(0, -0.45f, 0));
            Cubo("Canilla", rod, new Vector3(0, -0.21f, 0), new Vector3(0.13f, 0.42f, 0.15f), mPan, false);
            Cubo("Zapato", rod, new Vector3(0, -0.41f, 0.05f), new Vector3(0.13f, 0.08f, 0.27f), mZap, false);
            Transform hom = Piv(lado < 0 ? "HombroI" : "HombroD", cuerpo, new Vector3(lado * (anchoTorso / 2f + 0.06f), 1.45f, 0));
            Cubo("Brazo", hom, new Vector3(0, -0.28f, 0), new Vector3(0.11f, 0.56f, 0.12f), mSaco, false);
            if (reloj && lado > 0)
                Cubo("Reloj", hom, new Vector3(0, -0.52f, 0), new Vector3(0.12f, 0.03f, 0.13f), Mat("Metal", new Color(0.75f, 0.77f, 0.8f)), false);
            Esfera("Mano", hom, new Vector3(0, -0.6f, 0), Vector3.one * 0.1f, mPiel);
        }

        Cubo("Cintura", cuerpo, new Vector3(0, 0.93f, 0), new Vector3(anchoTorso - 0.02f, 0.12f, profTorso - 0.02f), mPan, false);
        Cubo("Torso", cuerpo, new Vector3(0, 1.2f, 0), new Vector3(anchoTorso, 0.6f, profTorso), mSaco, false);
        Cubo("Cuello", cuerpo, new Vector3(0, 1.53f, 0), new Vector3(0.105f, 0.08f, 0.105f), mPiel, false);

        if (cinturon.HasValue)
        {
            Cubo("Cinturon", cuerpo, new Vector3(0, 0.93f, 0), new Vector3(anchoTorso + 0.01f, 0.045f, profTorso + 0.01f), Mat("Cinturon_" + nombre, cinturon.Value), false);
            Cubo("Hebilla", cuerpo, new Vector3(0, 0.93f, zFrente + 0.01f), new Vector3(0.05f, 0.045f, 0.01f), Mat("Metal", new Color(0.75f, 0.77f, 0.8f)), false);
        }

        if (saco != camisa || camisaRayas)
            Cubo("Camisa", cuerpo, new Vector3(0, 1.32f, zFrente + 0.004f), new Vector3(0.14f, 0.34f, 0.01f), mCam, false);
        if (corbata.HasValue)
            Cubo("Corbata", cuerpo, new Vector3(0, 1.28f, zFrente + 0.011f), new Vector3(0.055f, 0.30f, 0.01f), Mat("Corbata_" + nombre, corbata.Value), false);
        if (pinDorado)
            Cubo("Pin_Dorado", cuerpo, new Vector3(-0.12f, 1.36f, zFrente + 0.01f), new Vector3(0.025f, 0.025f, 0.01f), Mat("Pin_Dorado", new Color(0.92f, 0.74f, 0.18f)), false);
        if (lentesColgados)
        {
            Cubo("Lente_Pecho_I", cuerpo, new Vector3(-0.025f, 1.32f, zFrente + 0.012f), new Vector3(0.035f, 0.025f, 0.008f), mNeg, false);
            Cubo("Lente_Pecho_D", cuerpo, new Vector3(0.025f, 1.32f, zFrente + 0.012f), new Vector3(0.035f, 0.025f, 0.008f), mNeg, false);
        }

        Transform cab = Piv("Cabeza", cuerpo, new Vector3(0, 1.57f, 0));
        Esfera("Cara", cab, new Vector3(0, 0.13f, 0), new Vector3(0.22f, 0.26f, 0.23f), mPiel);
        Esfera("Pelo", cab, new Vector3(0, 0.19f, -0.02f), new Vector3(0.24f, 0.20f, 0.24f), mPelo);
        Cubo("Ojo", cab, new Vector3(-0.05f, 0.15f, 0.112f), new Vector3(0.03f, 0.03f, 0.01f), mNeg, false);
        Cubo("Ojo", cab, new Vector3(0.05f, 0.15f, 0.112f), new Vector3(0.03f, 0.03f, 0.01f), mNeg, false);
        if (conLentes)
        {
            Material mMar = lentesDelgados ? Mat("Marco_Fino", new Color(0.55f, 0.56f, 0.58f)) : mNeg;
            float grosor = lentesDelgados ? 0.005f : 0.007f;
            Cubo("Lente", cab, new Vector3(-0.05f, 0.15f, 0.118f), new Vector3(0.07f, 0.05f, grosor), mMar, false);
            Cubo("Lente", cab, new Vector3(0.05f, 0.15f, 0.118f), new Vector3(0.07f, 0.05f, grosor), mMar, false);
            Cubo("Puente", cab, new Vector3(0, 0.155f, 0.118f), new Vector3(0.04f, 0.01f, grosor), mMar, false);
        }
        if (barba.HasValue)
        {
            Material mBar = Mat("Barba_" + nombre, barba.Value);
            if (bigoteSolo) Cubo("Bigote", cab, new Vector3(0, 0.075f, 0.108f), new Vector3(0.09f, 0.025f, 0.025f), mBar, false);
            else Cubo("Barba", cab, new Vector3(0, 0.035f, 0.095f), new Vector3(0.17f, 0.09f, 0.05f), mBar, false);
        }
        return q;
    }

    static PersonaFICCT CrearAuxiliar(Transform padre, string nombre, Vector3 pos, float yaw, Actividad act, bool mujer)
    {
        PersonaFICCT q = Crear(padre, nombre, pos, yaw, TipoPersona.Personal, act, mujer);
        Vestir(q, new Color(0.93f, 0.95f, 0.98f), new Color(0.14f, 0.18f, 0.28f));
        return q;
    }

    static Material MatCamisaRayas()
    {
        string n = "Camisa_Rayas_Decano";
        if (mats.TryGetValue(n, out Material ex) && ex != null) return ex;
        string ruta = CARPETA + "/Materiales/" + n + ".mat";
        Material m = Mat(n, Color.white);
        string texRuta = CARPETA + "/Materiales/Tex_CamisaRayas.png";
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texRuta);
        if (tex == null)
        {
            tex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    tex.SetPixel(x, y, (x % 4 == 0) ? new Color(0.18f, 0.19f, 0.22f) : new Color(0.93f, 0.94f, 0.95f));
            tex.Apply();
            File.WriteAllBytes(texRuta, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(texRuta);
            tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texRuta);
        }
        m.SetTexture("_BaseMap", tex);
        m.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Vestir(PersonaFICCT q, Color camisa, Color pantalon)
    {
        Material mc = Mat("Ropa_" + ColorHex(camisa), camisa), mp = Mat("Ropa_" + ColorHex(pantalon), pantalon);
        foreach (Renderer r in q.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name;
            if (n == "Torso" || n == "Brazo") r.sharedMaterial = mc;
            if (n == "Muslo" || n == "Canilla" || n == "Cintura") r.sharedMaterial = mp;
        }
    }

    static void Gorra(PersonaFICCT q, Color c)
    {
        Transform cab = Buscar(q.transform, "Cabeza");
        if (cab == null) return;
        Cilindro("Gorra", cab, new Vector3(0, 0.27f, 0), 0.25f, 0.05f, Mat("Gorra", c));
        Cubo("Visera", cab, new Vector3(0, 0.24f, 0.14f), new Vector3(0.2f, 0.02f, 0.12f), Mat("Gorra", c), false);
    }

    static PersonaFICCT Celular(PersonaFICCT q)
    {
        q.conCelular = true;
        Transform h = Buscar(q.transform, "HombroD");
        if (h != null) Cubo("Celular", h, new Vector3(0, -0.63f, 0.06f), new Vector3(0.07f, 0.14f, 0.012f), Mat("Negro", new Color(0.03f, 0.03f, 0.03f)), false);
        return q;
    }

    static PersonaFICCT Audifonos(PersonaFICCT q)
    {
        q.conAudifonos = true;
        Transform cab = Buscar(q.transform, "Cabeza");
        if (cab == null) return q;
        Transform a = Piv("Audifonos", cab, Vector3.zero);
        Material m = Mat("Negro", new Color(0.03f, 0.03f, 0.03f));
        Cubo("Banda", a, new Vector3(0, 0.29f, 0), new Vector3(0.27f, 0.03f, 0.05f), m, false);
        Cubo("Auricular", a, new Vector3(-0.125f, 0.14f, 0), new Vector3(0.05f, 0.1f, 0.1f), m, false);
        Cubo("Auricular", a, new Vector3(0.125f, 0.14f, 0), new Vector3(0.05f, 0.1f, 0.1f), m, false);
        return q;
    }

    static PersonaFICCT Taza(PersonaFICCT q)
    {
        Transform h = Buscar(q.transform, "HombroD");
        if (h != null) Cilindro("Taza_Cafe", h, new Vector3(0, -0.62f, 0.07f), 0.08f, 0.05f, Mat("Blanco", Color.white));
        return q;
    }

    static void Diapositiva(Vector3 centro)
    {
        GameObject g = new GameObject("Diapositiva_Exposicion");
        g.transform.SetParent(raiz, false);
        g.transform.position = centro;
        g.transform.rotation = Quaternion.Euler(0, 90, 0);
        Cubo("Fondo", g.transform, new Vector3(0, 0, -0.01f), new Vector3(2.8f, 1.1f, 0.01f), Mat("Diapositiva", new Color(0.12f, 0.3f, 0.65f), true), false);
        GameObject t = new GameObject("Texto");
        t.transform.SetParent(g.transform, false);
        t.transform.localPosition = new Vector3(0, 0, -0.02f);
        TextMeshPro tmp = t.AddComponent<TextMeshPro>();
        tmp.text = "<b>PLAN DE EVACUACIÓN FICCT</b>\n• Rutas de salida\n• Punto de encuentro: patio\n• ¿Qué hacer en un incendio?";
        tmp.fontSize = 1.6f; tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(2.7f, 1.05f);
    }

    static void AgregarEscenaAlBuild()
    {
        string ruta = SceneManager.GetActiveScene().path;
        if (string.IsNullOrEmpty(ruta)) return;
        List<EditorBuildSettingsScene> lista = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene s in lista) if (s.path == ruta) return;
        lista.Insert(0, new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = lista.ToArray();
    }

    static Transform Grupo(string n, Transform p)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(p, false);
        return t;
    }

    static Transform Piv(string n, Transform p, Vector3 pos)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(p, false);
        t.localPosition = pos;
        return t;
    }

    static Transform Punto(string n, Transform p, Vector3 pos)
    {
        Transform t = new GameObject(n).transform;
        t.SetParent(p, false);
        t.position = pos;
        return t;
    }

    static Transform Buscar(Transform r, string n)
    {
        foreach (Transform t in r.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }

    static GameObject Cubo(string n, Transform p, Vector3 pos, Vector3 tam, Material m, bool colision)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = tam;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!colision) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static GameObject Esfera(string n, Transform p, Vector3 pos, Vector3 tam, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = tam;
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static GameObject Cilindro(string n, Transform p, Vector3 pos, float diametro, float medioAlto, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = new Vector3(diametro, medioAlto, diametro);
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static string ColorHex(Color c) { return ColorUtility.ToHtmlStringRGB(c); }

    static Material Mat(string n, Color c, bool emisivo = false, bool particula = false)
    {
        if (mats.TryGetValue(n, out Material m) && m != null) return m;
        string ruta = CARPETA + "/Materiales/" + n + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = m == null;
        if (particula)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (nuevo) m = new Material(sh);
            m.shader = sh;
            m.SetTexture("_BaseMap", TexturaParticula());
            m.SetColor("_BaseColor", c);
            bool aditivo = emisivo;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", aditivo ? 2f : 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", aditivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }
        else
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (nuevo) m = new Material(sh);
            m.shader = sh;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.25f);
            if (emisivo)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.5f);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }
        if (nuevo) AssetDatabase.CreateAsset(m, ruta);
        else EditorUtility.SetDirty(m);
        mats[n] = m;
        return m;
    }

    static Texture2D texParticula;
    static Texture2D TexturaParticula()
    {
        if (texParticula != null) return texParticula;
        string ruta = CARPETA + "/Materiales/Particula_Suave.png";
        texParticula = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        if (texParticula != null) return texParticula;
        Texture2D t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                t.SetPixel(x, y, new Color(1, 1, 1, a * a));
            }
        t.Apply();
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        AssetDatabase.ImportAsset(ruta);
        TextureImporter imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
        if (imp != null) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
        texParticula = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
        return texParticula;
    }
}
