using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Herramientas de editor de la práctica (menú «Practica Sensores»):
//  1. Configura el proyecto para Android (horizontal izquierda, IL2CPP, ARM64, entrada antigua + nueva).
//  3. Compila la APK en la carpeta Entrega.
public static class ConfigurarAndroid
{
    [MenuItem("Practica Sensores/1. Configurar proyecto Android")]
    public static void Configurar()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.companyName = "ULL";
        PlayerSettings.productName = "P08 Sensores";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.ull.p08sensores");
        // La práctica pide la orientación horizontal izquierda
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

        // La práctica usa la API antigua (Input.compass, Input.location) y la nueva (sensores, Touchscreen): «Both»
        var ajustes = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
        var so = new SerializedObject(ajustes);
        var entrada = so.FindProperty("activeInputHandler");
        bool reiniciar = entrada != null && entrada.intValue != 2;
        if (reiniciar)
        {
            entrada.intValue = 2;
            so.ApplyModifiedProperties();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Practica] Proyecto configurado para Android" + (reiniciar ? " (reiniciando por el cambio de Active Input Handling)" : ""));
        if (reiniciar) EditorApplication.OpenProject(Directory.GetCurrentDirectory());
    }

    [MenuItem("Practica Sensores/3. Compilar APK en Entrega")]
    public static void Compilar()
    {
        // Se compila en Builds (IL2CPP deja ahí su carpeta de símbolos) y solo la APK se copia a Entrega
        string raiz = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string carpeta = Path.Combine(raiz, "Builds");
        string entrega = Path.Combine(raiz, "Entrega");
        Directory.CreateDirectory(carpeta);
        Directory.CreateDirectory(entrega);
        var opciones = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Sensores.unity", "Assets/Scenes/Personaje.unity" },
            locationPathName = Path.Combine(carpeta, "P08-Sensores.apk"),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        BuildReport r = BuildPipeline.BuildPlayer(opciones);
        if (r.summary.result == BuildResult.Succeeded)
            File.Copy(opciones.locationPathName, Path.Combine(entrega, "P08-Sensores.apk"), true);
        Debug.Log($"[Practica] Build {r.summary.result}: {r.summary.totalErrors} errores, {r.summary.totalSize / (1024 * 1024)} MB -> {opciones.locationPathName}");
    }
}

// Añade al manifiesto de Android los permisos que necesitan el GPS, la brújula y el contador de pasos
public class PermisosManifiesto : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1;

    public void OnPostGenerateGradleAndroidProject(string ruta)
    {
        string manifiesto = Path.Combine(ruta, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(manifiesto)) return;
        string xml = File.ReadAllText(manifiesto);
        string[] permisos =
        {
            "android.permission.ACCESS_FINE_LOCATION",
            "android.permission.ACCESS_COARSE_LOCATION",
            "android.permission.ACTIVITY_RECOGNITION",
            "android.permission.HIGH_SAMPLING_RATE_SENSORS"
        };
        string extra = "";
        foreach (var p in permisos)
            if (!xml.Contains("\"" + p + "\"")) extra += $"\n  <uses-permission android:name=\"{p}\" />";
        if (extra.Length == 0) return;
        int i = xml.IndexOf("<application");
        if (i < 0) return;
        xml = xml.Insert(i, extra.TrimStart('\n') + "\n  ");
        File.WriteAllText(manifiesto, xml);
    }
}
