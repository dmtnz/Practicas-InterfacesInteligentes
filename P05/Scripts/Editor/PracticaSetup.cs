using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Herramientas de editor para montar la práctica (menú "Práctica" en la barra de Unity).
public static class PracticaSetup
{
    const int CAPA_INTERACTIVE = 7;   // la demo HelloCardboard ya usa la capa 7 para los objetos interactivos
    const string CARPETA = "Assets/Practica";
    const string ESCENA = "Assets/Scenes/Recoleccion.unity";
    const string RETICULO = "Packages/com.google.xr.cardboard/Runtime/Prefabs/CardboardReticlePointer.prefab";
    const string SAMPLE = "Assets/Samples/Google Cardboard XR Plugin for Unity/1.36.0/Hello Cardboard";

    // ------------------------------------------------------------------
    [MenuItem("Práctica/0. Recargar escena y dominio al dar a Play")]
    public static void AjustesPlay()
    {
        // La plantilla URP de Unity 6 viene con "Enter Play Mode Options" activado (no recarga escena ni dominio).
        // El retículo de Cardboard guarda el objeto mirado en un campo privado y, sin recarga, ese valor
        // sobrevive entre sesiones de Play y provoca UnassignedReferenceException. Se desactiva la opción.
        EditorSettings.enterPlayModeOptionsEnabled = false;
        Debug.Log("[Práctica] Enter Play Mode Options desactivado (se recarga dominio y escena)");
    }

    // ------------------------------------------------------------------
    [MenuItem("Práctica/1. Crear capa Interactive")]
    public static void CrearCapa()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var capas = tagManager.FindProperty("layers");
        var capa = capas.GetArrayElementAtIndex(CAPA_INTERACTIVE);
        if (capa.stringValue != "Interactive")
        {
            capa.stringValue = "Interactive";
            tagManager.ApplyModifiedProperties();
        }
        Debug.Log("[Práctica] Capa " + CAPA_INTERACTIVE + " = Interactive");
    }

    // ------------------------------------------------------------------
    [MenuItem("Práctica/2. Pasar materiales de HelloCardboard a URP")]
    public static void ConvertirMaterialesSample()
    {
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { SAMPLE }))
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (mat == null || mat.shader == null || mat.shader.name.StartsWith("Universal Render Pipeline")) continue;

            Texture tex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
            Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
            bool esUnlit = mat.shader.name.StartsWith("Unlit");

            mat.shader = esUnlit ? unlit : lit;
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", col);
            EditorUtility.SetDirty(mat);
            n++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Práctica] Materiales convertidos a URP: " + n);
    }

    // ------------------------------------------------------------------
    [MenuItem("Práctica/2b. Importar materiales URP del paquete de naturaleza")]
    public static void ImportarURPPolytope()
    {
        const string PAQ = "Assets/Polytope Studio/Lowpoly_Environments/URP/PT_Nature_Free_URP_17.unitypackage";
        if (!File.Exists(PAQ)) { Debug.LogWarning("[Práctica] No se encuentra " + PAQ); return; }
#pragma warning disable 0618
        AssetDatabase.ImportPackage(PAQ, false);
#pragma warning restore 0618
        Debug.Log("[Práctica] Importado " + PAQ);
    }

    // ------------------------------------------------------------------
    [MenuItem("Práctica/3. Crear escena de recolección")]
    public static void CrearEscena()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AjustesPlay();
        CrearCapa();
        CrearCarpetas();

        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // --- Iluminación y cielo ---
        var luz = new GameObject("Directional Light").AddComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1.3f;
        luz.color = new Color(1f, 0.96f, 0.88f);
        luz.shadows = LightShadows.Soft;
        luz.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        RenderSettings.sun = luz;
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.88f);
        RenderSettings.fogStartDistance = 40f;
        RenderSettings.fogEndDistance = 160f;

        // --- Terreno ---
        Terrain terreno = CrearTerreno();

        // --- Jugador (XR Rig de Cardboard) ---
        Transform camara = CrearJugador(new Vector3(0f, AlturaEn(terreno, Vector3.zero) + 0.05f, 0f));

        // --- Setup (CardboardStartup de la demo, con el arreglo del #if !UNITY_EDITOR) ---
        var setup = new GameObject("Setup");
        Type startup = BuscarTipo("CardboardStartup");
        if (startup != null) setup.AddComponent(startup);
        else Debug.LogWarning("[Práctica] No se encontró CardboardStartup: importa el sample Hello Cardboard.");
        setup.AddComponent<IniciarXR>();

        // --- Recolectables ---
        var ocupados = CrearRecolectables(terreno, 12);

        // --- Recuperador ---
        Vector3 posRecuperador = new Vector3(-8f, 0f, -7f);   // detrás a la izquierda: hay que girarse para verlo
        CrearRecuperador(terreno, posRecuperador);
        ocupados.Add(posRecuperador);

        // --- Decoración con el paquete de la Asset Store (Polytope Studio) ---
        Decorar(terreno, ocupados);

        // --- HUD con el contador ---
        CrearHUD(camara);

        EditorSceneManager.SaveScene(escena, ESCENA);
        AñadirABuild(ESCENA);
        Debug.Log("[Práctica] Escena creada en " + ESCENA);
    }

    // ------------------------------------------------------------------
    [MenuItem("Práctica/4. Convertir selección en recolectables")]
    public static void ConvertirSeleccion()
    {
        Material mirado = MaterialURP("Mirado", new Color(1f, 1f, 1f), new Color(1.5f, 1.5f, 1.5f));
        foreach (GameObject go in Selection.gameObjects)
        {
            Undo.RegisterFullObjectHierarchyUndo(go, "Convertir en recolectable");
            // El collider tiene que estar en el mismo objeto que el script
            if (go.GetComponent<Collider>() == null)
            {
                var col = Undo.AddComponent<BoxCollider>(go);
                var r = go.GetComponentsInChildren<Renderer>();
                if (r.Length > 0)
                {
                    Bounds b = r[0].bounds;
                    foreach (var x in r) b.Encapsulate(x.bounds);
                    col.center = go.transform.InverseTransformPoint(b.center);
                    Vector3 s = go.transform.lossyScale;
                    col.size = new Vector3(b.size.x / s.x, b.size.y / s.y, b.size.z / s.z);
                }
            }
            var rec = go.GetComponent<Recolectable>();
            if (rec == null) rec = Undo.AddComponent<Recolectable>(go);
            rec.materialMirado = mirado;
            go.layer = CAPA_INTERACTIVE;
        }
        Debug.Log("[Práctica] Recolectables convertidos: " + Selection.gameObjects.Length);
    }

    // ==================================================================
    static void CrearCarpetas()
    {
        foreach (var c in new[] { CARPETA, CARPETA + "/Materiales", CARPETA + "/Terreno", "Assets/Scenes" })
            if (!AssetDatabase.IsValidFolder(c))
            {
                string padre = Path.GetDirectoryName(c).Replace('\\', '/');
                AssetDatabase.CreateFolder(padre, Path.GetFileName(c));
            }
    }

    static Terrain CrearTerreno()
    {
        const int RES = 257;
        var datos = new TerrainData { heightmapResolution = RES };
        datos.size = new Vector3(200f, 25f, 200f);

        // Relieve: colinas suaves con Perlin, centro llano (zona de inicio) y bordes elevados que cierran el mapa
        var alturas = new float[RES, RES];
        for (int y = 0; y < RES; y++)
            for (int x = 0; x < RES; x++)
            {
                float nx = x / (RES - 1f), ny = y / (RES - 1f);
                float ruido = Mathf.PerlinNoise(nx * 4f + 13.1f, ny * 4f + 7.3f) * 0.75f
                            + Mathf.PerlinNoise(nx * 11f + 3.7f, ny * 11f + 21.9f) * 0.25f;
                float dx = nx - 0.5f, dy = ny - 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                float centro = Mathf.SmoothStep(0f, 1f, (d - 0.12f) / 0.45f);
                float borde = Mathf.SmoothStep(0f, 1f, (d - 0.78f) / 0.2f);
                alturas[y, x] = ruido * 0.3f * centro + borde * 0.65f;
            }
        datos.SetHeights(0, 0, alturas);

        // Texturas: césped en llano y tierra en las pendientes
        var cesped = CrearCapaTerreno("Cesped", new Color(0.30f, 0.55f, 0.20f), new Color(0.20f, 0.42f, 0.14f));
        var tierra = CrearCapaTerreno("Tierra", new Color(0.50f, 0.40f, 0.28f), new Color(0.38f, 0.30f, 0.22f));
        datos.terrainLayers = new[] { cesped, tierra };
        datos.alphamapResolution = 256;
        int ar = datos.alphamapResolution;
        var mapa = new float[ar, ar, 2];
        for (int y = 0; y < ar; y++)
            for (int x = 0; x < ar; x++)
            {
                float pendiente = datos.GetSteepness(x / (ar - 1f), y / (ar - 1f));
                float t = Mathf.InverseLerp(18f, 32f, pendiente);
                mapa[y, x, 0] = 1f - t;
                mapa[y, x, 1] = t;
            }
        datos.SetAlphamaps(0, 0, mapa);

        AssetDatabase.CreateAsset(datos, CARPETA + "/Terreno/TerrenoData.asset");

        GameObject go = Terrain.CreateTerrainGameObject(datos);
        go.name = "Terreno";
        go.transform.position = new Vector3(-100f, 0f, -100f);
        Terrain terreno = go.GetComponent<Terrain>();

        Shader sh = Shader.Find("Universal Render Pipeline/Terrain/Lit");
        if (sh != null)
        {
            var mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, CARPETA + "/Materiales/TerrenoURP.mat");
            terreno.materialTemplate = mat;
        }
        return terreno;
    }

    static TerrainLayer CrearCapaTerreno(string nombre, Color a, Color b)
    {
        string ruta = CARPETA + "/Terreno/" + nombre + ".png";
        const int N = 256;
        var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                // ruido "tileable" sumando senos + Perlin
                float u = x / (float)N, v = y / (float)N;
                float r = Mathf.PerlinNoise(u * 16f, v * 16f) * 0.6f
                        + (Mathf.Sin(u * Mathf.PI * 2f * 8f) * Mathf.Sin(v * Mathf.PI * 2f * 8f) * 0.5f + 0.5f) * 0.4f;
                tex.SetPixel(x, y, Color.Lerp(a, b, r));
            }
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);

        var capa = new TerrainLayer
        {
            diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(ruta),
            tileSize = new Vector2(6f, 6f)
        };
        AssetDatabase.CreateAsset(capa, CARPETA + "/Terreno/" + nombre + ".terrainlayer");
        return capa;
    }

    static Transform CrearJugador(Vector3 pos)
    {
        var player = new GameObject("Player");
        player.transform.position = pos;
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        player.AddComponent<MovimientoJugador>();

        // "Cabeza": altura de los ojos. Aquí va el giro con ratón del editor, no en la cámara
        var cabeza = new GameObject("Cabeza");
        cabeza.transform.SetParent(player.transform, false);
        cabeza.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        cabeza.AddComponent<EditorMouseLook>();

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(cabeza.transform, false);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.farClipPlane = 300f;
        camGo.AddComponent<AudioListener>();

        // TrackedPoseDriver: la orientación del móvil mueve la cámara (igual que en HelloCardboard)
        var tpd = camGo.AddComponent<TrackedPoseDriver>();
        tpd.positionInput = new InputActionProperty(new InputAction("Position Input", binding: "<XRHMD>/centerEyePosition"));
        tpd.rotationInput = new InputActionProperty(new InputAction("Rotation Input", binding: "<XRHMD>/centerEyeRotation"));

        // Retículo de Cardboard (lanza el Raycast de la mirada)
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RETICULO);
        if (prefab != null)
        {
            var ret = (GameObject)PrefabUtility.InstantiatePrefab(prefab, camGo.transform);
            ret.name = "CardboardReticlePointer";
            Type t = BuscarTipo("CardboardReticlePointer");
            if (t != null)
            {
                var so = new SerializedObject(ret.GetComponent(t));
                var mask = so.FindProperty("ReticleInteractionLayerMask");
                if (mask != null) { mask.intValue = 1 << CAPA_INTERACTIVE; so.ApplyModifiedProperties(); }
            }
        }
        else Debug.LogWarning("[Práctica] No se encontró el prefab del retículo: " + RETICULO);

        return camGo.transform;
    }

    static List<Vector3> CrearRecolectables(Terrain terreno, int cantidad)
    {
        var posiciones = new List<Vector3>();
        // Modelo de la moneda del paquete "Old Coin" (Asset Store), si está importado
        GameObject moneda = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Japanese Coin/coin.obj") ?? BuscarPrefab("coin");
        Material matMoneda = moneda != null ? MaterialMoneda() : null;
        Mesh gema = BuscarMalla(SAMPLE + "/Models/Icosahedron.obj");
        Material oro = MaterialURP("Gema", new Color(1f, 0.78f, 0.15f), new Color(0.8f, 0.5f, 0f));
        Material mirado = MaterialURP("Mirado", Color.white, new Color(1.5f, 1.5f, 1.5f));

        var padre = new GameObject("Recolectables").transform;
        var rnd = new System.Random(42);
        for (int i = 0; i < cantidad; i++)
        {
            float ang = (float)(i * (360.0 / cantidad) + rnd.NextDouble() * 20.0);
            float dist = 12f + (float)rnd.NextDouble() * 45f;
            Vector3 p = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * dist;
            p.y = AlturaEn(terreno, p) + 1.5f;   // más o menos a la altura de los ojos

            posiciones.Add(p);
            var go = new GameObject((moneda != null ? "Moneda_" : "Gema_") + (i + 1));
            go.transform.SetParent(padre);
            go.transform.position = p;
            go.layer = CAPA_INTERACTIVE;
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.5f;

            GameObject visual;
            if (moneda != null)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(moneda);
                visual.name = "Modelo";
                foreach (var c in visual.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
                foreach (var rb in visual.GetComponentsInChildren<Rigidbody>()) UnityEngine.Object.DestroyImmediate(rb);
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                    r.sharedMaterials = Enumerable.Repeat(matMoneda, r.sharedMaterials.Length).ToArray();
                AjustarTamaño(visual, 0.7f, true);
            }
            else if (gema != null)
            {
                visual = new GameObject("Modelo");
                visual.AddComponent<MeshFilter>().sharedMesh = gema;
                visual.AddComponent<MeshRenderer>();
                float ext = Mathf.Max(gema.bounds.extents.x, gema.bounds.extents.y, gema.bounds.extents.z);
                visual.transform.localScale = Vector3.one * (0.35f / ext);
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.localScale = Vector3.one * 0.6f;
                visual.name = "Modelo";
            }
            if (moneda != null)
            {
                // AjustarTamaño ya colocó el modelo centrado; lo metemos en un pivote que gira
                var pivote = new GameObject("Modelo");
                pivote.transform.SetParent(go.transform, false);
                visual.transform.SetParent(pivote.transform, false);
                // centrar el modelo en el pivote para que gire sobre sí mismo
                visual.transform.localPosition -= pivote.transform.InverseTransformPoint(Limites(visual).center);
                pivote.AddComponent<Flotar>();
            }
            else
            {
                visual.transform.SetParent(go.transform, false);
                visual.GetComponent<Renderer>().sharedMaterial = oro;
                visual.AddComponent<Flotar>();
            }

            var rec = go.AddComponent<Recolectable>();
            rec.materialMirado = mirado;
        }
        return posiciones;
    }

    // Escala un modelo para que su tamaño máximo sea 'tam' metros. Si es plano (moneda tumbada), lo pone de canto.
    static void AjustarTamaño(GameObject go, float tam, bool ponerDeCanto)
    {
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        Bounds b = Limites(go);
        if (ponerDeCanto && b.size.y < Mathf.Min(b.size.x, b.size.z) * 0.5f)
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        float max = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (max > 0.0001f) go.transform.localScale *= tam / max;
    }

    // Material URP para la moneda, con las texturas del paquete Old Coin (su material original es del Built-in)
    static Material MaterialMoneda()
    {
        const string RUTA = CARPETA + "/Materiales/MonedaURP.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RUTA);
        if (mat != null) return mat;
        CrearCarpetas();
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        const string T = "Assets/Japanese Coin/Materials/deerka_DefaultMaterial_";
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "AlbedoTransparency.jpg");
        var metal = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "MetallicSmoothness.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(T + "Normal.jpg");
        if (albedo != null) mat.SetTexture("_BaseMap", albedo);
        mat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.45f));
        if (metal != null) { mat.SetTexture("_MetallicGlossMap", metal); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); }
        if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
        mat.SetFloat("_Metallic", 0.8f);
        mat.SetFloat("_Smoothness", 0.6f);
        // un poco de brillo propio para que se vean de lejos
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(0.35f, 0.22f, 0.02f));
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.CreateAsset(mat, RUTA);
        return mat;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject BuscarPrefab(string nombreContiene, string carpeta = "Assets")
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab " + nombreContiene, new[] { carpeta }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            if (ruta.StartsWith("Assets/Polytope Studio") || ruta.StartsWith("Assets/Samples")) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (go != null && go.GetComponentInChildren<Renderer>() != null) return go;
        }
        return null;
    }

    // ------------------------------------------------------------------
    const string POLYTOPE = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/";

    static void Decorar(Terrain terreno, List<Vector3> ocupados)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Polytope Studio"))
        {
            Debug.LogWarning("[Práctica] No está importado el paquete Low Poly Environment - Nature Free");
            return;
        }
        var padre = new GameObject("Decoracion").transform;
        var rnd = new System.Random(7);

        GameObject[] arboles = Cargar("Trees/PT_Pine_Tree_03_green", "Trees/PT_Pine_Tree_03_green", "Trees/PT_Fruit_Tree_01_green",
                                      "Trees/PT_Fruit_Tree_01_apples", "Trees/PT_Fruit_Tree_01_pears", "Trees/PT_Fruit_Tree_01_plums",
                                      "Trees/PT_Pine_Tree_03_dead", "Trees/PT_Pine_Tree_03_stump", "Trees/PT_Fruit_Tree_01_logs");
        GameObject[] rocas = Cargar("Rocks/PT_Generic_Rock_01", "Rocks/PT_Menhir_Rock_02", "Rocks/PT_River_Rock_Pile_02", "Rocks/PT_Ore_Rock_01");
        GameObject[] arbustos = Cargar("Shrubs/PT_Generic_Shrub_01_green", "Shrubs/PT_Generic_Shrub_01_green", "Shrubs/PT_Generic_Shrub_01_dead",
                                       "Mushrooms/PT_Caesars_Mushroom_01");
        GameObject[] suelo = Cargar("Plants/PT_Grass_02", "Plants/PT_Grass_02", "Flowers/PT_Poppy_02");

        Repartir(terreno, padre, "Arbol", arboles, 70, 10f, 92f, 5f, 0.8f, 1.3f, ocupados, rnd, true);
        Repartir(terreno, padre, "Roca", rocas, 30, 8f, 92f, 3f, 0.7f, 1.6f, ocupados, rnd, true);
        Repartir(terreno, padre, "Arbusto", arbustos, 45, 5f, 80f, 2f, 0.8f, 1.3f, ocupados, rnd, false);
        Repartir(terreno, padre, "Hierba", suelo, 120, 2f, 45f, 1f, 0.8f, 1.4f, ocupados, rnd, false);

        foreach (Transform t in padre.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = t != padre;
    }

    static GameObject[] Cargar(params string[] nombres) =>
        nombres.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(POLYTOPE + n + ".prefab")).Where(g => g != null).ToArray();

    static void Repartir(Terrain terreno, Transform padre, string nombre, GameObject[] prefabs, int cantidad,
                         float radioMin, float radioMax, float separacion, float escMin, float escMax,
                         List<Vector3> ocupados, System.Random rnd, bool conCollider)
    {
        if (prefabs.Length == 0) return;
        var grupo = new GameObject(nombre + "s").transform;
        grupo.SetParent(padre);
        int puestos = 0, intentos = 0;
        while (puestos < cantidad && intentos++ < cantidad * 30)
        {
            float ang = (float)rnd.NextDouble() * 360f;
            float r = Mathf.Lerp(radioMin, radioMax, Mathf.Sqrt((float)rnd.NextDouble()));
            Vector3 p = Quaternion.Euler(0f, ang, 0f) * Vector3.forward * r;
            if (Mathf.Abs(p.x) > 95f || Mathf.Abs(p.z) > 95f) continue;
            if (ocupados.Any(o => (new Vector2(o.x - p.x, o.z - p.z)).sqrMagnitude < separacion * separacion)) continue;
            p.y = AlturaEn(terreno, p) - 0.05f;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[rnd.Next(prefabs.Length)], grupo);
            go.transform.position = p;
            go.transform.rotation = Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f);
            go.transform.localScale *= Mathf.Lerp(escMin, escMax, (float)rnd.NextDouble());

            if (conCollider && go.GetComponentInChildren<Collider>() == null)
            {
                // Collider sencillo para no atravesar árboles y rocas (bloquea también la mirada, como es lógico)
                Bounds b = Limites(go);
                var col = go.AddComponent<CapsuleCollider>();
                Vector3 s = go.transform.lossyScale;
                float radio = nombre == "Arbol" ? 0.45f : Mathf.Min(b.extents.x, b.extents.z) * 0.9f;
                col.radius = radio / s.x;
                col.height = b.size.y / s.y;
                col.center = go.transform.InverseTransformPoint(b.center);
            }
            ocupados.Add(p);
            puestos++;
        }
    }

    static void CrearRecuperador(Terrain terreno, Vector3 p)
    {
        p.y = AlturaEn(terreno, p);
        var root = new GameObject("Recuperador");
        root.transform.position = p;
        root.layer = CAPA_INTERACTIVE;
        var col = root.AddComponent<CapsuleCollider>();
        col.height = 3.2f;
        col.radius = 0.6f;
        col.center = new Vector3(0f, 1.6f, 0f);

        Material morado = MaterialURP("Recuperador", new Color(0.55f, 0.25f, 0.9f), new Color(0.5f, 0.15f, 1f));
        Material piedra = MaterialURP("Piedra", new Color(0.45f, 0.45f, 0.5f), Color.black);

        // El primer Renderer hijo es el que cambia de material al mirarlo: el orbe
        var orbe = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orbe.name = "Orbe";
        UnityEngine.Object.DestroyImmediate(orbe.GetComponent<Collider>());
        orbe.transform.SetParent(root.transform, false);
        orbe.transform.localPosition = new Vector3(0f, 2.6f, 0f);
        orbe.transform.localScale = Vector3.one * 0.8f;
        orbe.GetComponent<Renderer>().sharedMaterial = morado;
        orbe.AddComponent<Flotar>().amplitud = 0.1f;

        var pilar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pilar.name = "Pilar";
        UnityEngine.Object.DestroyImmediate(pilar.GetComponent<Collider>());
        pilar.transform.SetParent(root.transform, false);
        pilar.transform.localPosition = new Vector3(0f, 1f, 0f);
        pilar.transform.localScale = new Vector3(0.6f, 1f, 0.6f);
        pilar.GetComponent<Renderer>().sharedMaterial = piedra;

        var rec = root.AddComponent<Recuperador>();
        rec.materialMirado = MaterialURP("Mirado", Color.white, new Color(1.5f, 1.5f, 1.5f));

        // Cartel en World Space encima del recuperador
        var canvas = CrearCanvasMundo("Cartel", root.transform, new Vector3(0f, 3.6f, 0f), new Vector2(900, 140), 0.004f);
        var txt = CrearTexto(canvas.transform, "Mira el orbe 2 s para atraer las monedas", 56);
        txt.color = Color.white;
        canvas.AddComponent<MirarCamara>();
    }

    static void CrearHUD(Transform camara)
    {
        var canvas = CrearCanvasMundo("HUD", camara, new Vector3(0f, -0.35f, 1.5f), new Vector2(600, 80), 0.0012f);
        var txt = CrearTexto(canvas.transform, "Recolectados: 0 / 0", 48);
        txt.color = new Color(1f, 0.9f, 0.4f);
        canvas.AddComponent<ContadorUI>().texto = txt;
    }

    static GameObject CrearCanvasMundo(string nombre, Transform padre, Vector3 posLocal, Vector2 tam, float escala)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        go.layer = 5; // UI
        go.transform.SetParent(padre, false);
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.WorldSpace;
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = tam;
        rt.localPosition = posLocal;
        rt.localScale = Vector3.one * escala;
        return go;
    }

    static Text CrearTexto(Transform padre, string contenido, int tam)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Outline));
        go.layer = 5;
        go.transform.SetParent(padre, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = tam;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.text = contenido;
        go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        return t;
    }

    // ==================================================================
    static Material MaterialURP(string nombre, Color baseColor, Color emision)
    {
        string ruta = CARPETA + "/Materiales/" + nombre + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;
        CrearCarpetas();
        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", 0.7f);
        if (emision.maxColorComponent > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    static Mesh BuscarMalla(string ruta)
    {
        return AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Mesh>().FirstOrDefault();
    }

    static float AlturaEn(Terrain t, Vector3 p) => t.SampleHeight(p) + t.transform.position.y;

    static Type BuscarTipo(string nombre) =>
        TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t => t.Name == nombre);

    static void AñadirABuild(string ruta)
    {
        var lista = EditorBuildSettings.scenes.Where(s => s.path != ruta).ToList();
        lista.Insert(0, new EditorBuildSettingsScene(ruta, true));
        string demo = SAMPLE + "/Scenes/HelloCardboard.unity";
        if (File.Exists(demo) && lista.All(s => s.path != demo))
            lista.Add(new EditorBuildSettingsScene(demo, false));
        EditorBuildSettings.scenes = lista.ToArray();
    }
}
