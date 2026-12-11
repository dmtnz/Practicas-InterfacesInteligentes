using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

// Permisos de Android que necesitan los sensores: ubicación (GPS y brújula con trueHeading)
// y reconocimiento de actividad (contador de pasos, Android 10 o superior).
public static class Permisos
{
    public const string ActividadFisica = "android.permission.ACTIVITY_RECOGNITION";

    public static void Pedir()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
            Permission.RequestUserPermission(Permission.FineLocation);
        if (!Permission.HasUserAuthorizedPermission(ActividadFisica))
            Permission.RequestUserPermission(ActividadFisica);
#endif
    }

    public static bool Ubicacion
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Permission.FineLocation);
#else
            return true;
#endif
        }
    }
}
