using System.IO;
using UnityEditor;
using UnityEngine;

// Guarda una captura de la vista Game (en modo Play) en Entrega/capturas, para el README.
public static class Capturas
{
    [MenuItem("Práctica/Captura de la vista Game %#k")]   // Ctrl+Shift+K
    public static void Capturar()
    {
        string carpeta = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Entrega", "capturas"));
        Directory.CreateDirectory(carpeta);
        int n = 1;
        string ruta;
        do { ruta = Path.Combine(carpeta, $"game_{n:00}.png"); n++; } while (File.Exists(ruta));
        ScreenCapture.CaptureScreenshot(ruta, 2);
        Debug.Log("[Práctica] Captura guardada en " + ruta);
    }
}
