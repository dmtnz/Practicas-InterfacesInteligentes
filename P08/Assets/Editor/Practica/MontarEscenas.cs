using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// «Practica Sensores/2. Crear escenas»: genera el Animator Controller del personaje,
// pasa sus materiales a URP y crea las escenas Sensores y Personaje.
public static class MontarEscenas
{
    const string CARPETA = "Assets/Practica";

    // Estado del Animator -> palabras que se buscan en el nombre de los clips del asset (en orden de preferencia)
    static readonly (string estado, string[] claves)[] Estados =
    {
        ("Idle",            new[] { "idle" }),
        ("RunForward",      new[] { "runforward", "run_forward", "run forward", "runfwd", "run_f", "run" }),
        ("RunBackward",     new[] { "runbackward", "run_backward", "run backward", "runback", "run_b", "back" }),
        ("RunLeft",         new[] { "runleft", "run_left", "run left", "strafeleft", "left" }),
        ("RunRight",        new[] { "runright", "run_right", "run right", "straferight", "right" }),
        ("RunForwardLeft",  new[] { "runforwardleft", "run_forward_left", "forwardleft", "run_fl", "fwdleft" }),
        ("RunForwardRight", new[] { "runforwardright", "run_forward_right", "forwardright", "run_fr", "fwdright" }),
        ("Attack",          new[] { "attack", "slash", "hit" }),
        ("Jump",            new[] { "jump" }),
        ("Death",           new[] { "death", "die", "dead" }),
    };

    [MenuItem("Practica Sensores/2. Crear escenas")]
    public static void Crear()
    {
        Directory.CreateDirectory(CARPETA);
        GameObject modelo = BuscarModelo();
        var clips = BuscarClips();
        Debug.Log("[Practica] Modelo: " + (modelo ? AssetDatabase.GetAssetPath(modelo) : "ninguno") +
                  "\nClips: " + string.Join(", ", clips.Select(c => c.name + " (" + AssetDatabase.GetAssetPath(c) + ")")));

        AjustarBucles(clips);
        clips = BuscarClips();
        PasarMaterialesAURP(modelo);
        var controlador = CrearControlador(clips);
        CrearEscenaSensores();
        CrearEscenaPersonaje(modelo, controlador);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Sensores.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Personaje.unity", true),
        };
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ búsqueda en el asset
    static GameObject BuscarModelo()
    {
        // Primero el prefab preparado para URP; si no, cualquier prefab con malla animada; si no, el FBX con más huesos
        var prefabs = AssetDatabase.FindAssets("t:Prefab").Select(AssetDatabase.GUIDToAssetPath)
                                   .OrderByDescending(p => p.Contains("/URP/")).ThenBy(p => p.Contains("HDRP"));
        foreach (string p0 in prefabs)
        {
            string p = p0;
            if (p.StartsWith("Assets/Practica") || p.Contains("/Camera/")) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (go != null && go.GetComponentInChildren<SkinnedMeshRenderer>() != null) return go;
        }
        GameObject mejor = null; int huesos = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model"))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            var smr = go != null ? go.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (smr != null && smr.bones.Length > huesos) { mejor = go; huesos = smr.bones.Length; }
        }
        return mejor;
    }

    static List<AnimationClip> BuscarClips()
    {
        var clips = new List<AnimationClip>();
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip"))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (p.StartsWith("Packages")) continue;
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(p))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__") && !clips.Contains(c)) clips.Add(c);
        }
        return clips;
    }

    static string Norm(string s) => s.ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("-", "").Replace("rfa", "");

    static AnimationClip Elegir(List<AnimationClip> clips, string[] claves, HashSet<AnimationClip> usados)
    {
        // 1º nombre exacto (Idle y no CombatIdle); 2º el nombre más corto que contenga la clave
        foreach (var k in claves)
        {
            var c = clips.FirstOrDefault(x => !usados.Contains(x) && Norm(x.name) == Norm(k));
            if (c != null) return c;
        }
        foreach (var k in claves)
        {
            var c = clips.Where(x => !usados.Contains(x) && Norm(x.name).Contains(Norm(k)))
                         .OrderBy(x => x.name.Length).FirstOrDefault();
            if (c != null) return c;
        }
        return null;
    }

    // Idle y las carreras tienen que repetirse en bucle; las acciones no
    static void AjustarBucles(List<AnimationClip> clips)
    {
        var enBucle = new HashSet<string> { "idle", "runforward", "runbackward", "runleft", "runright", "runforwardleft", "runforwardright" };
        var rutas = clips.Where(c => enBucle.Contains(Norm(c.name)))
                         .Select(c => AssetDatabase.GetAssetPath(c)).Distinct();
        foreach (var ruta in rutas)
        {
            var imp = AssetImporter.GetAtPath(ruta) as ModelImporter;
            if (imp == null) continue;
            var lista = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            bool cambio = false;
            foreach (var ca in lista)
                if (enBucle.Contains(Norm(ca.name)) && !ca.loopTime) { ca.loopTime = true; cambio = true; }
            if (cambio) { imp.clipAnimations = lista; imp.SaveAndReimport(); Debug.Log("[Practica] Bucle activado en " + ruta); }
        }
    }

    // ------------------------------------------------------------------ Animator
    static AnimatorController CrearControlador(List<AnimationClip> clips)
    {
        string ruta = CARPETA + "/Personaje.controller";
        AssetDatabase.DeleteAsset(ruta);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        ac.AddParameter("Direccion", AnimatorControllerParameterType.Int);
        ac.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
        ac.AddParameter("Muerto", AnimatorControllerParameterType.Bool);
        var sm = ac.layers[0].stateMachine;

        // Los diagonales se buscan antes que los simples para que «left» no se quede con «forward left»
        var orden = new[] { 5, 6, 0, 1, 2, 3, 4, 7, 8, 9 };
        var usados = new HashSet<AnimationClip>();
        var estados = new Dictionary<string, AnimatorState>();
        var asignacion = new List<string>();
        foreach (int i in orden)
        {
            var (nombre, claves) = Estados[i];
            var clip = Elegir(clips, claves, usados);
            if (clip != null) usados.Add(clip);
            var st = sm.AddState(nombre, new Vector3(300 + (i % 4) * 230, 60 + (i / 4) * 90));
            st.motion = clip;
            estados[nombre] = st;
            asignacion.Add($"{nombre} <- {(clip ? clip.name : "(sin clip)")}");
        }
        sm.defaultState = estados["Idle"];
        Debug.Log("[Practica] Animator:\n" + string.Join("\n", asignacion));

        // Locomoción: Idle <-> cada carrera según el entero Direccion (0 = Idle, 1..6 = carreras)
        string[] carreras = { "RunForward", "RunBackward", "RunLeft", "RunRight", "RunForwardLeft", "RunForwardRight" };
        for (int k = 0; k < carreras.Length; k++)
        {
            int valor = k + 1;
            var ida = estados["Idle"].AddTransition(estados[carreras[k]]);
            ida.hasExitTime = false; ida.duration = 0.15f;
            ida.AddCondition(AnimatorConditionMode.Equals, valor, "Direccion");
            var vuelta = estados[carreras[k]].AddTransition(estados["Idle"]);
            vuelta.hasExitTime = false; vuelta.duration = 0.15f;
            vuelta.AddCondition(AnimatorConditionMode.NotEqual, valor, "Direccion");
        }

        // Acciones de un solo disparo: Trigger -> acción -> al terminar, vuelve a Idle (y de ahí al movimiento)
        foreach (var accion in new[] { "Attack", "Jump" })
        {
            var t = sm.AddAnyStateTransition(estados[accion]);
            t.hasExitTime = false; t.duration = 0.1f; t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0, accion);
            t.AddCondition(AnimatorConditionMode.IfNot, 0, "Muerto");
            var fin = estados[accion].AddTransition(estados["Idle"]);
            fin.hasExitTime = true; fin.exitTime = 0.9f; fin.duration = 0.15f;
        }

        // Death mientras «Muerto» sea verdadero; al volver a la zona, reinicio en Idle
        var muerte = sm.AddAnyStateTransition(estados["Death"]);
        muerte.hasExitTime = false; muerte.duration = 0.2f; muerte.canTransitionToSelf = false;
        muerte.AddCondition(AnimatorConditionMode.If, 0, "Muerto");
        var revivir = estados["Death"].AddTransition(estados["Idle"]);
        revivir.hasExitTime = false; revivir.duration = 0.2f;
        revivir.AddCondition(AnimatorConditionMode.IfNot, 0, "Muerto");

        EditorUtility.SetDirty(ac);
        return ac;
    }

    // ------------------------------------------------------------------ materiales Built-in -> URP Lit
    static void PasarMaterialesAURP(GameObject modelo)
    {
        if (modelo == null) return;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var mats = modelo.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct();
        foreach (var m in mats)
        {
            string s = m.shader != null ? m.shader.name : "";
            if (s.StartsWith("Universal Render Pipeline") || s.StartsWith("Shader Graphs")) continue;
            Texture tex = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Color color = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Texture normal = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            Texture metal = m.HasProperty("_MetallicGlossMap") ? m.GetTexture("_MetallicGlossMap") : null;
            Texture emision = m.HasProperty("_EmissionMap") ? m.GetTexture("_EmissionMap") : null;
            m.shader = lit;
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", color);
            if (normal) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
            if (metal) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
            if (emision) { m.SetTexture("_EmissionMap", emision); m.SetColor("_EmissionColor", Color.white); m.EnableKeyword("_EMISSION"); }
            m.SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(m);
        }
    }

    // ------------------------------------------------------------------ escenas
    static void CrearEscenaSensores()
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        cam.tag = "MainCamera";
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.12f, 0.16f);
        new GameObject("Sensores", typeof(SensoresUI));
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Sensores.unity");
    }

    static void CrearEscenaPersonaje(GameObject modelo, AnimatorController controlador)
    {
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.transform.SetPositionAndRotation(new Vector3(0f, 3.2f, -5.5f), Quaternion.Euler(18f, 0f, 0f));
        cam.fieldOfView = 55f;

        // Suelo con cuadrícula para que se aprecie el desplazamiento
        var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
        suelo.name = "Suelo";
        suelo.transform.localScale = new Vector3(20f, 1f, 20f);
        suelo.GetComponent<Renderer>().sharedMaterial = MaterialCuadricula();

        GameObject personaje;
        if (modelo != null)
        {
            var instancia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            PrefabUtility.UnpackPrefabInstance(instancia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // Nos quedamos con el objeto que lleva el Animator (las rutas de un rig Generic son relativas a él)
            var animOriginal = instancia.GetComponentInChildren<Animator>(true);
            personaje = animOriginal != null ? animOriginal.gameObject : instancia;
            if (personaje != instancia)
            {
                personaje.transform.SetParent(null, true);
                Object.DestroyImmediate(instancia);
            }
            // Fuera los scripts de ejemplo del asset (movimiento, cámara, input...) y físicas: los sustituye PersonajeSensores
            foreach (var mb in personaje.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var cc in personaje.GetComponentsInChildren<CharacterController>(true)) Object.DestroyImmediate(cc);
            foreach (var rb in personaje.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            foreach (var c in personaje.GetComponentsInChildren<Camera>(true)) Object.DestroyImmediate(c.gameObject);
            personaje.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            personaje.name = "Personaje";
        }
        else
        {
            personaje = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            personaje.name = "Personaje (sin modelo)";
            personaje.transform.position = Vector3.up;
        }
        var anim = personaje.GetComponent<Animator>();
        if (anim == null) anim = personaje.AddComponent<Animator>();
        anim.runtimeAnimatorController = controlador;
        anim.applyRootMotion = false;
        var control = personaje.AddComponent<PersonajeSensores>();
        control.camara = cam.transform;

        // Flecha en el suelo bajo el personaje: siempre apunta al norte (gira con él)
        var flecha = new GameObject("Indicador Norte");
        flecha.transform.SetParent(personaje.transform, false);
        var matRojo = MaterialColor("Norte", new Color(0.85f, 0.2f, 0.2f));
        var palo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(palo.GetComponent<Collider>());
        palo.transform.SetParent(flecha.transform, false);
        palo.transform.localPosition = new Vector3(0f, 0.02f, 0.9f);
        palo.transform.localScale = new Vector3(0.12f, 0.02f, 1.0f);
        palo.GetComponent<Renderer>().sharedMaterial = matRojo;
        var punta = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(punta.GetComponent<Collider>());
        punta.transform.SetParent(flecha.transform, false);
        punta.transform.localPosition = new Vector3(0f, 0.02f, 1.45f);
        punta.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
        punta.transform.localScale = new Vector3(0.35f, 0.02f, 0.35f);
        punta.GetComponent<Renderer>().sharedMaterial = matRojo;
        var letra = new GameObject("N", typeof(TextMesh));
        letra.transform.SetParent(flecha.transform, false);
        letra.transform.localPosition = new Vector3(0f, 0.03f, 1.95f);
        letra.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var tm = letra.GetComponent<TextMesh>();
        tm.text = "N"; tm.fontSize = 60; tm.characterSize = 0.06f; tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(0.85f, 0.2f, 0.2f); tm.fontStyle = FontStyle.Bold;

        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Personaje.unity");
    }

    static Material MaterialColor(string nombre, Color c)
    {
        string ruta = $"{CARPETA}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, ruta); }
        m.SetColor("_BaseColor", c);
        return m;
    }

    static Material MaterialCuadricula()
    {
        string rutaTex = CARPETA + "/Cuadricula.png";
        if (!File.Exists(rutaTex))
        {
            var t = new Texture2D(256, 256);
            Color a = new Color(0.36f, 0.42f, 0.36f), b = new Color(0.30f, 0.35f, 0.30f), linea = new Color(0.22f, 0.26f, 0.22f);
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    bool borde = x < 3 || y < 3;
                    t.SetPixel(x, y, borde ? linea : ((x / 128 + y / 128) % 2 == 0 ? a : b));
                }
            File.WriteAllBytes(rutaTex, t.EncodeToPNG());
            AssetDatabase.ImportAsset(rutaTex);
        }
        var m = MaterialColor("Suelo", Color.white);
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTex));
        m.SetTextureScale("_BaseMap", new Vector2(50f, 50f));
        m.SetFloat("_Smoothness", 0.1f);
        return m;
    }
}
