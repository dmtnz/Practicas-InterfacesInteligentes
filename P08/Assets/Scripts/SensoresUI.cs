using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ejercicio 1: muestra en la interfaz los valores de todos los sensores disponibles en el móvil.
// Los sensores son InputDevices del Input System que están deshabilitados por defecto:
// se habilitan con InputSystem.EnableDevice() al entrar y se deshabilitan con DisableDevice() al salir.
public class SensoresUI : MonoBehaviour
{
    public float intervalo = 0.1f;   // segundos entre actualizaciones de la interfaz

    // Un sensor de la tabla de la práctica: cómo obtener el dispositivo y cómo escribir su valor
    class Sensor
    {
        public string nombre, unidad;
        public System.Func<InputDevice> dispositivo;
        public System.Func<InputDevice, string> valor;
        public Text texto;
    }

    static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static string F(float v, int d = 2) => v.ToString("F" + d, C);
    static string V(Vector3 v, int d = 2) => $"x {F(v.x, d)}\ny {F(v.y, d)}\nz {F(v.z, d)}";

    readonly List<Sensor> sensores = new List<Sensor>();
    Text textoBrujula, textoGps, textoDispositivos;
    float siguiente;

    void Awake()
    {
        sensores.Add(new Sensor { nombre = "Accelerometer", unidad = "g", dispositivo = () => Accelerometer.current,
            valor = d => V(((Accelerometer)d).acceleration.ReadValue()) });
        sensores.Add(new Sensor { nombre = "Gyroscope", unidad = "rad/s", dispositivo = () => UnityEngine.InputSystem.Gyroscope.current,
            valor = d => V(((UnityEngine.InputSystem.Gyroscope)d).angularVelocity.ReadValue()) });
        sensores.Add(new Sensor { nombre = "GravitySensor", unidad = "g", dispositivo = () => GravitySensor.current,
            valor = d => V(((GravitySensor)d).gravity.ReadValue()) });
        sensores.Add(new Sensor { nombre = "AttitudeSensor", unidad = "grados (Euler)", dispositivo = () => AttitudeSensor.current,
            valor = d => V(((AttitudeSensor)d).attitude.ReadValue().eulerAngles, 1) });
        sensores.Add(new Sensor { nombre = "LinearAccelerationSensor", unidad = "g", dispositivo = () => LinearAccelerationSensor.current,
            valor = d => V(((LinearAccelerationSensor)d).acceleration.ReadValue()) });
        sensores.Add(new Sensor { nombre = "MagneticFieldSensor", unidad = "μT", dispositivo = () => MagneticFieldSensor.current,
            valor = d => V(((MagneticFieldSensor)d).magneticField.ReadValue(), 1) });
        sensores.Add(new Sensor { nombre = "LightSensor", unidad = "lux", dispositivo = () => LightSensor.current,
            valor = d => F(((LightSensor)d).lightLevel.ReadValue(), 1) });
        sensores.Add(new Sensor { nombre = "PressureSensor", unidad = "hPa", dispositivo = () => PressureSensor.current,
            valor = d => F(((PressureSensor)d).atmosphericPressure.ReadValue(), 1) });
        sensores.Add(new Sensor { nombre = "ProximitySensor", unidad = "cm", dispositivo = () => ProximitySensor.current,
            valor = d => F(((ProximitySensor)d).distance.ReadValue(), 1) });
        sensores.Add(new Sensor { nombre = "HumiditySensor", unidad = "%", dispositivo = () => HumiditySensor.current,
            valor = d => F(((HumiditySensor)d).relativeHumidity.ReadValue(), 1) });
        sensores.Add(new Sensor { nombre = "AmbientTemperatureSensor", unidad = "°C", dispositivo = () => AmbientTemperatureSensor.current,
            valor = d => F(((AmbientTemperatureSensor)d).ambientTemperature.ReadValue(), 1) });
        sensores.Add(new Sensor { nombre = "StepCounter", unidad = "pasos", dispositivo = () => StepCounter.current,
            valor = d => ((StepCounter)d).stepCounter.ReadValue().ToString() });
    }

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Localizacion.Asegurar();
        CrearInterfaz();
    }

    void OnEnable()
    {
        foreach (var s in sensores)
        {
            var d = s.dispositivo();
            if (d != null && !d.enabled) InputSystem.EnableDevice(d);
        }
    }

    void OnDisable()
    {
        foreach (var s in sensores)
        {
            var d = s.dispositivo();
            if (d != null && d.enabled) InputSystem.DisableDevice(d);
        }
    }

    void CrearInterfaz()
    {
        Color fondo = UIConstructor.Hex("0B1F2A"), tarjeta = UIConstructor.Hex("16323F");
        Color blanco = Color.white, turquesa = UIConstructor.Hex("2BC4B0"), gris = UIConstructor.Hex("9FB3BC");

        var canvas = UIConstructor.Canvas("Canvas Sensores").transform;
        UIConstructor.Panel("Fondo", canvas, 0, 0, 1920, 1080, fondo);
        UIConstructor.Texto("Titulo", canvas, 40, 22, 1200, 60, 44, blanco, TextAnchor.UpperLeft, FontStyle.Bold).text = "Sensores del dispositivo";
        textoDispositivos = UIConstructor.Texto("Dispositivos", canvas, 40, 78, 1400, 40, 22, gris);
        UIConstructor.Boton("BotonPersonaje", canvas, 1540, 25, 340, 80, "Personaje  ›", UIConstructor.Hex("0E9F8E"), blanco,
                            () => SceneManager.LoadScene("Personaje"));

        // 12 sensores + brújula + GPS = 14 tarjetas en una rejilla de 5 columnas
        const float x0 = 40, y0 = 128, ancho = 352, alto = 290, sep = 18;
        int i = 0;
        foreach (var s in sensores)
        {
            float x = x0 + (i % 5) * (ancho + sep), y = y0 + (i / 5) * (alto + sep);
            var p = UIConstructor.Panel("Tarjeta " + s.nombre, canvas, x, y, ancho, alto, tarjeta).transform;
            UIConstructor.Texto("Nombre", p, 18, 14, ancho - 30, 34, 25, turquesa, TextAnchor.UpperLeft, FontStyle.Bold).text = s.nombre;
            UIConstructor.Texto("Unidad", p, 18, 48, ancho - 30, 30, 20, gris).text = s.unidad;
            s.texto = UIConstructor.Texto("Valor", p, 18, 86, ancho - 30, alto - 96, 31, blanco);
            i++;
        }
        float xb = x0 + (i % 5) * (ancho + sep), yb = y0 + (i / 5) * (alto + sep);
        var pb = UIConstructor.Panel("Tarjeta Brujula", canvas, xb, yb, ancho, alto, tarjeta).transform;
        UIConstructor.Texto("Nombre", pb, 18, 14, ancho - 30, 34, 25, turquesa, TextAnchor.UpperLeft, FontStyle.Bold).text = "Brújula (Input.compass)";
        textoBrujula = UIConstructor.Texto("Valor", pb, 18, 56, ancho - 30, alto - 66, 25, blanco);
        i++;
        float xg = x0 + (i % 5) * (ancho + sep), yg = y0 + (i / 5) * (alto + sep);
        var pg = UIConstructor.Panel("Tarjeta GPS", canvas, xg, yg, ancho * 2 + sep, alto, tarjeta).transform;
        UIConstructor.Texto("Nombre", pg, 18, 14, ancho * 2, 34, 25, turquesa, TextAnchor.UpperLeft, FontStyle.Bold).text = "GPS (Input.location)";
        textoGps = UIConstructor.Texto("Valor", pg, 18, 56, ancho * 2 - 20, alto - 66, 25, blanco);
    }

    void Update()
    {
        if (Time.unscaledTime < siguiente || textoGps == null) return;
        siguiente = Time.unscaledTime + intervalo;

        foreach (var s in sensores)
        {
            var d = s.dispositivo();
            if (d == null) s.texto.text = "<color=#9FB3BC>No disponible\nen este dispositivo</color>";
            else if (!d.enabled) s.texto.text = "<color=#E8913A>Deshabilitado</color>";
            else s.texto.text = s.valor(d);
        }

        textoBrujula.text = Input.compass.enabled
            ? $"Norte geográfico: {F(Input.compass.trueHeading, 1)}°\nNorte magnético: {F(Input.compass.magneticHeading, 1)}°\nPrecisión: ±{F(Input.compass.headingAccuracy, 1)}°"
            : "Desactivada";

        var sb = new StringBuilder();
        sb.Append("Estado: ").Append(Localizacion.Estado);
        if (Input.location.status == LocationServiceStatus.Running)
        {
            var g = Input.location.lastData;
            sb.Append($"\nLatitud: {g.latitude.ToString("F6", C)}    Longitud: {g.longitude.ToString("F6", C)}");
            sb.Append($"\nAltitud: {F(g.altitude, 1)} m    Precisión: ±{F(g.horizontalAccuracy, 1)} m");
            sb.Append($"\nHora: {System.DateTimeOffset.FromUnixTimeSeconds((long)g.timestamp).ToLocalTime():HH:mm:ss}");
        }
        textoGps.text = sb.ToString();

        int total = 0, activos = 0;
        foreach (var s in sensores) { var d = s.dispositivo(); if (d != null) { total++; if (d.enabled) activos++; } }
        textoDispositivos.text = $"InputSystem.devices: {InputSystem.devices.Count} dispositivos  ·  sensores disponibles: {total} de {sensores.Count}  ·  habilitados: {activos}";
    }
}
