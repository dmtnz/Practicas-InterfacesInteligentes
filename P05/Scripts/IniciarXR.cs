using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

// Se asegura de que el loader de Cardboard está iniciado al arrancar la app en el móvil.
// Normalmente lo hace XR Plug-in Management ("Initialize XR on Startup"), pero si no
// hubiera ningún loader activo se inicia a mano (igual que VrModeController de la demo).
public class IniciarXR : MonoBehaviour
{
#if !UNITY_EDITOR
    IEnumerator Start()
    {
        var manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null) yield break;

        if (manager.activeLoader == null)
        {
            yield return manager.InitializeLoader();
            if (manager.activeLoader == null)
            {
                Debug.LogError("[Práctica] No se pudo iniciar el loader de Cardboard XR");
                yield break;
            }
            manager.StartSubsystems();
        }
    }
#endif
}
