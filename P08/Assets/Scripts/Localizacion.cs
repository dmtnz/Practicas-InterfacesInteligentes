using System.Collections;
using UnityEngine;

// Arranca el servicio de localización (GPS) y la brújula una sola vez para toda la aplicación.
// Input.location.Start() es necesario para que Input.compass.trueHeading tenga en cuenta el norte geográfico.
public class Localizacion : MonoBehaviour
{
    static Localizacion instancia;
    public static string Estado { get; private set; } = "sin iniciar";

    public static void Asegurar()
    {
        if (instancia != null) return;
        var go = new GameObject("Localizacion");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<Localizacion>();
    }

    IEnumerator Start()
    {
        Permisos.Pedir();
        Input.compass.enabled = true;

        // Esperar a que el usuario responda al permiso de ubicación (máx. 20 s)
        float limite = Time.realtimeSinceStartup + 20f;
        while (!Permisos.Ubicacion && Time.realtimeSinceStartup < limite)
        {
            Estado = "esperando permiso";
            yield return new WaitForSeconds(0.5f);
        }

        if (!Input.location.isEnabledByUser)
        {
            Estado = "ubicación desactivada en el móvil";
            yield break;
        }

        Input.location.Start(1f, 0.5f);   // precisión deseada 1 m, actualizar cada 0,5 m
        Input.compass.enabled = true;
        Estado = "iniciando";
        while (Input.location.status == LocationServiceStatus.Initializing) yield return new WaitForSeconds(0.5f);
        Estado = Input.location.status == LocationServiceStatus.Running ? "activo" : "error (" + Input.location.status + ")";
    }

    void Update()
    {
        if (Input.location.status == LocationServiceStatus.Running) Estado = "activo";
    }

    void OnApplicationQuit()
    {
        Input.location.Stop();
        Input.compass.enabled = false;
    }
}
