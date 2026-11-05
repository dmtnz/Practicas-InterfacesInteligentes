using System.IO;
using System.Linq;
using UnityEditor.Build.Reporting;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

// Configuración de Android para Cardboard (Player Settings, plantillas Gradle y XR Plug-in Management),
// siguiendo la guía de Google y las diapositivas de la asignatura.
// Ejecutar desde "Práctica/5. Configurar Android para Cardboard" cuando estén instalados los módulos de Android.
public static class AndroidSetup
{
    const string CARPETA_GRADLE = "Assets/Plugins/Android";

    [MenuItem("Práctica/5. Configurar Android para Cardboard")]
    public static void Configurar()
    {
        var android = NamedBuildTarget.Android;

        // --- Resolution and Presentation ---
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.optimizedFramePacing = false;

        // --- Other Settings ---
        // Vulkan desactivado (indicación de la asignatura): solo OpenGLES3
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // el más alto instalado (≥ 35)
        PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.SetApplicationIdentifier(android, "com.ull.interfaces.cardboard");

        // --- Publishing Settings: plantillas Gradle ---
        bool gradleOk = CrearPlantillasGradle();

        // --- XR Plug-in Management: Cardboard en Android ---
        bool xrOk = ActivarCardboardXR();

        AssetDatabase.SaveAssets();
        Debug.Log($"[Práctica] Android configurado. Gradle: {(gradleOk ? "OK" : "FALTA")} · XR Cardboard: {(xrOk ? "OK" : "FALTA")}");
    }

    static bool CrearPlantillasGradle()
    {
        string motor = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.Android, BuildOptions.None);
        string origen = Path.Combine(motor ?? "", "Tools", "GradleTemplates");
        if (!Directory.Exists(origen))
        {
            Debug.LogError("[Práctica] No se encuentran las plantillas Gradle de Unity (" + origen + "). ¿Está instalado Android Build Support?");
            return false;
        }
        Directory.CreateDirectory(CARPETA_GRADLE);

        // mainTemplate.gradle (Custom Main Gradle Template) + dependencias de Cardboard
        string main = Path.Combine(CARPETA_GRADLE, "mainTemplate.gradle");
        if (!File.Exists(main)) File.Copy(Path.Combine(origen, "mainTemplate.gradle"), main);
        string texto = File.ReadAllText(main);
        string[] deps =
        {
            "implementation 'androidx.appcompat:appcompat:1.6.1'",
            "implementation 'com.google.android.gms:play-services-vision:20.1.3'",
            "implementation 'com.google.android.material:material:1.12.0'",
            "implementation 'com.google.protobuf:protobuf-javalite:3.19.4'",
        };
        int i = texto.IndexOf("dependencies {");
        if (i < 0) { Debug.LogError("[Práctica] mainTemplate.gradle sin bloque dependencies"); return false; }
        int fin = texto.IndexOf('\n', i) + 1;
        string añadir = "";
        foreach (string d in deps)
            if (!texto.Contains(d)) añadir += "    " + d + "\n";
        texto = texto.Insert(fin, añadir);
        File.WriteAllText(main, texto);

        // gradleTemplate.properties (Custom Gradle Properties Template)
        string props = Path.Combine(CARPETA_GRADLE, "gradleTemplate.properties");
        if (!File.Exists(props)) File.Copy(Path.Combine(origen, "gradleTemplate.properties"), props);
        string p = File.ReadAllText(props);
        foreach (string l in new[] { "android.enableJetifier=true", "android.useAndroidX=true" })
            if (!p.Contains(l)) p = p.TrimEnd('\n', '\r') + "\n" + l + "\n";
        File.WriteAllText(props, p);

        AssetDatabase.Refresh();
        return true;
    }

    static bool ActivarCardboardXR()
    {
        const string RUTA = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget porPlataforma);
        if (porPlataforma == null)
        {
            porPlataforma = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(RUTA);
            if (porPlataforma == null)
            {
                porPlataforma = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(porPlataforma, RUTA);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, porPlataforma, true);
        }

        if (!porPlataforma.HasManagerSettingsForBuildTarget(BuildTargetGroup.Android))
            porPlataforma.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.Android);

        var general = porPlataforma.SettingsForBuildTarget(BuildTargetGroup.Android);
        general.InitManagerOnStart = true;
        bool ok = XRPackageMetadataStore.AssignLoader(general.Manager, "Google.XR.Cardboard.XRLoader", BuildTargetGroup.Android);
        EditorUtility.SetDirty(porPlataforma);
        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(general.Manager);
        return ok || general.Manager.activeLoaders.Count > 0;
    }

    [MenuItem("Práctica/6. Compilar APK en Entrega")]
    public static void CompilarAPK()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[Práctica] No se pudo cambiar a Android. ¿Está instalado Android Build Support?");
                return;
            }
        }
        Configurar();

        string salida = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Entrega", "CardboardRecoleccion.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(salida));
        var opciones = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(e => e.enabled).Select(e => e.path).ToArray(),
            locationPathName = salida,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        BuildReport informe = BuildPipeline.BuildPlayer(opciones);
        var r = informe.summary;
        if (r.result == BuildResult.Succeeded)
            Debug.Log($"[Práctica] APK generada: {salida} ({r.totalSize / (1024f * 1024f):F1} MB, {r.totalTime.TotalMinutes:F1} min)");
        else
            Debug.LogError($"[Práctica] Build fallida: {r.result}, {r.totalErrors} errores");
    }
}
