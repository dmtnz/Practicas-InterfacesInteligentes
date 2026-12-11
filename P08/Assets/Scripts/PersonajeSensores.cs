using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ejercicio 2: el personaje se controla con los sensores del móvil.
//  a) Mira siempre al norte (brújula, Input.compass.trueHeading) con giro suave (Quaternion.Slerp).
//  b) Se desplaza con velocidad proporcional a la inclinación (acelerómetro), con zona muerta.
//  c) Se detiene fuera de un rango de latitud y longitud (Input.location.lastData) y muere si sigue fuera X segundos.
//  d) Attack al tocar la pantalla y Jump con un golpe brusco del móvil hacia arriba (parámetros Trigger).
[RequireComponent(typeof(Animator))]
public class PersonajeSensores : MonoBehaviour
{
    [Header("a) Brújula")]
    [Tooltip("Suavidad del giro hacia el norte (mayor = más rápido)")]
    public float velocidadGiro = 4f;
    [Tooltip("Grados que se suman a trueHeading. En el móvil de pruebas trueHeading ya da la dirección hacia la que mira el usuario en horizontal, así que vale 0")]
    public float correccionHorizontal = 0f;

    [Header("b) Acelerómetro")]
    public float velocidadMaxima = 3f;
    [Tooltip("Inclinación (en g) a la que se alcanza la velocidad máxima")]
    public float inclinacionMaxima = 0.5f;
    [Tooltip("Por debajo de este valor no se mueve (evita que las vibraciones lo desplacen)")]
    public float zonaMuerta = 0.1f;

    [Header("c) GPS")]
    public double latitudMin = 28.4810, latitudMax = 28.4830;
    public double longitudMin = -16.3230, longitudMax = -16.3200;
    [Tooltip("Si no hay una zona guardada, fija la zona alrededor de la primera posición GPS")]
    public bool fijarZonaAlArrancar = true;
    [Tooltip("Semiancho de la zona que crea el botón «Fijar zona aquí», en metros")]
    public float radioZonaMetros = 25f;
    [Tooltip("Segundos fuera de la zona antes de reproducir Death")]
    public float segundosHastaMuerte = 5f;

    [Header("d) Acciones")]
    [Tooltip("Pico de aceleración vertical (en g, por encima de la gravedad) que dispara Jump")]
    public float umbralSalto = 0.8f;
    public float esperaEntreAcciones = 0.8f;

    [Header("Cámara")]
    public Transform camara;
    public Vector3 desplazamientoCamara = new Vector3(0f, 3.2f, -5.5f);

    [Header("Simulación en el editor")]
    [Tooltip("En el editor: WASD = inclinar (se mantiene), X = poner plano, Q/E = girar sobre uno mismo, G = salir/entrar de la zona, Espacio = golpe hacia arriba, clic = tocar")]
    public bool simularEnEditor = true;

    // Parámetros del Animator
    static readonly int pDireccion = Animator.StringToHash("Direccion");
    static readonly int pAttack = Animator.StringToHash("Attack");
    static readonly int pJump = Animator.StringToHash("Jump");
    static readonly int pMuerto = Animator.StringToHash("Muerto");

    public enum Direccion { Idle, RunForward, RunBackward, RunLeft, RunRight, RunForwardLeft, RunForwardRight }

    Animator animator;
    Vector3 calibracion;              // valor del acelerómetro tomado como "plano"
    Vector3 gravedadFiltrada;         // filtro paso bajo para separar la gravedad del golpe
    float ultimaAccion = -10f, segundosFuera;
    bool dentroZona = true, muerto, zonaFijada;
    Direccion direccionActual;
    float rumbo;                      // grados respecto al norte hacia donde mira el usuario
    Vector3 lecturaAcc;
    float picoVertical;

    // Simulación en el editor
    float rumboSimulado;
    bool fueraSimulado;

    Text textoEstado;
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    bool Simulando => Application.isEditor && simularEnEditor;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animator.applyRootMotion = false;
        if (camara == null && Camera.main != null) camara = Camera.main.transform;
    }

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Localizacion.Asegurar();
        if (Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
        CargarZona();
        CrearInterfaz();
        if (!Simulando) StartCoroutine(CalibrarAlEntrar());
    }

    // Nadie juega con el móvil totalmente vertical ni totalmente plano: al entrar en la escena se toma
    // como «quieto» la postura en la que el usuario lo sujeta (se puede repetir con el botón Calibrar plano)
    System.Collections.IEnumerator CalibrarAlEntrar()
    {
        yield return new WaitForSeconds(1f);
        Vector3 suma = Vector3.zero;
        for (int i = 0; i < 15; i++) { suma += LeerAcelerometro(); yield return null; }
        Calibrar(suma / 15f);
    }

    void Calibrar(Vector3 reposo) => calibracion = new Vector3(reposo.x, 0f, reposo.z);

    void OnDestroy()
    {
        if (Accelerometer.current != null && Accelerometer.current.enabled) InputSystem.DisableDevice(Accelerometer.current);
    }

    // ------------------------------------------------------------------ lecturas
    Vector3 LeerAcelerometro()
    {
        if (Simulando)
        {
            // Inclinación simulada persistente: W/S/A/D inclinan poco a poco el «móvil» y se queda así; X lo deja plano
            var k = Keyboard.current;
            if (k != null)
            {
                float paso = 0.8f * Time.deltaTime;
                if (k.aKey.isPressed) inclinacionSimulada.x -= paso;
                if (k.dKey.isPressed) inclinacionSimulada.x += paso;
                if (k.wKey.isPressed) inclinacionSimulada.y -= paso;   // hacia delante: z del sensor negativa
                if (k.sKey.isPressed) inclinacionSimulada.y += paso;
                if (k.xKey.wasPressedThisFrame) inclinacionSimulada = Vector2.zero;
                inclinacionSimulada = Vector2.ClampMagnitude(inclinacionSimulada, 0.7f);
            }
            float x = inclinacionSimulada.x, z = inclinacionSimulada.y;
            float golpe = k != null && k.spaceKey.wasPressedThisFrame ? -2f : 0f;
            return new Vector3(x, -0.9f + golpe, z);
        }
        if (Accelerometer.current != null && Accelerometer.current.enabled)
            return Accelerometer.current.acceleration.ReadValue();
        return Input.acceleration;
    }

    Vector2 inclinacionSimulada;

    float LeerRumbo()
    {
        if (Simulando)
        {
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.qKey.isPressed) rumboSimulado -= 60f * Time.deltaTime;
                if (k.eKey.isPressed) rumboSimulado += 60f * Time.deltaTime;
            }
            return Mathf.Repeat(rumboSimulado, 360f);
        }
        // En las pruebas con el móvil (Android, horizontal izquierda) trueHeading ya da la dirección hacia
        // la que mira el usuario: comparado con una app de brújula, sumar 90º dejaba el norte girado 90º.
        // Se deja la corrección a 0 (configurable por si otro dispositivo se comporta distinto).
        return Mathf.Repeat(Input.compass.trueHeading + correccionHorizontal, 360f);
    }

    // ------------------------------------------------------------------ bucle principal
    void Update()
    {
        // a) Mirar al norte: el norte está a -rumbo grados respecto a donde mira el usuario (la cámara)
        rumbo = LeerRumbo();
        Quaternion haciaNorte = Quaternion.Euler(0f, -rumbo, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, haciaNorte, velocidadGiro * Time.deltaTime);

        lecturaAcc = LeerAcelerometro();
        ActualizarZona();

        if (!dentroZona || muerto)
        {
            // c) Fuera de la zona se ignora el acelerómetro y pasa a Idle
            CambiarDireccion(Direccion.Idle);
        }
        else
        {
            Mover(lecturaAcc);
            DetectarAcciones(lecturaAcc);
        }

        SeguirConCamara();
        ActualizarInterfaz();
    }

    // b) Movimiento proporcional a la inclinación
    void Mover(Vector3 acc)
    {
        Vector3 a = acc - calibracion;
        float lateral = a.x;
        float frontal = -a.z;   // se invierte z: el eje del sensor es el del móvil, no el del personaje
        if (Mathf.Abs(lateral) < zonaMuerta) lateral = 0f;
        if (Mathf.Abs(frontal) < zonaMuerta) frontal = 0f;

        Vector2 v = new Vector2(lateral, frontal) / inclinacionMaxima;
        if (v.magnitude > 1f) v.Normalize();
        // Se desplaza en los ejes del personaje (que mira al norte), sin girarse
        Vector3 desplazamiento = (transform.right * v.x + transform.forward * v.y) * velocidadMaxima;
        transform.position += desplazamiento * Time.deltaTime;

        CambiarDireccion(ElegirAnimacion(lateral, frontal));
    }

    static Direccion ElegirAnimacion(float lateral, float frontal)
    {
        if (frontal > 0f && lateral < 0f) return Direccion.RunForwardLeft;
        if (frontal > 0f && lateral > 0f) return Direccion.RunForwardRight;
        if (frontal > 0f) return Direccion.RunForward;
        if (frontal < 0f) return Direccion.RunBackward;
        if (lateral < 0f) return Direccion.RunLeft;
        if (lateral > 0f) return Direccion.RunRight;
        return Direccion.Idle;
    }

    void CambiarDireccion(Direccion d)
    {
        direccionActual = d;
        animator.SetInteger(pDireccion, (int)d);
    }

    // d) Attack al tocar la pantalla y Jump con un golpe hacia arriba
    void DetectarAcciones(Vector3 acc)
    {
        // Filtro paso bajo: lo que cambia despacio es la gravedad
        if (gravedadFiltrada == Vector3.zero) gravedadFiltrada = acc;
        gravedadFiltrada = Vector3.Lerp(gravedadFiltrada, acc, 5f * Time.deltaTime);
        // Componente de la aceleración en la dirección de la gravedad, descontando 1 g:
        // un golpe hacia arriba la hace crecer de golpe
        picoVertical = Vector3.Dot(acc, gravedadFiltrada.normalized) - gravedadFiltrada.magnitude;

        bool puede = Time.time - ultimaAccion > esperaEntreAcciones;
        if (puede && picoVertical > umbralSalto)
        {
            animator.SetTrigger(pJump);
            ultimaAccion = Time.time;
        }
        else if (puede && HaTocadoLaPantalla())
        {
            animator.SetTrigger(pAttack);
            ultimaAccion = Time.time;
        }
    }

    bool HaTocadoLaPantalla()
    {
        bool toque = false;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) toque = true;
        if (Simulando && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) toque = true;
        // Los toques sobre los botones de la interfaz no cuentan como ataque
        return toque && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
    }

    // c) Rango de latitud y longitud
    void ActualizarZona()
    {
        bool dentro = true;
        if (Simulando)
        {
            if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame) fueraSimulado = !fueraSimulado;
            dentro = !fueraSimulado;
        }
        else if (Input.location.status == LocationServiceStatus.Running)
        {
            var g = Input.location.lastData;
            if (!zonaFijada && fijarZonaAlArrancar) FijarZona(g.latitude, g.longitude);
            dentro = g.latitude >= latitudMin && g.latitude <= latitudMax &&
                     g.longitude >= longitudMin && g.longitude <= longitudMax;
        }
        // Sin GPS no se puede saber si se ha salido: se considera dentro

        if (dentro)
        {
            if (!dentroZona || muerto)
            {
                // Al volver a la zona se reinicia en Idle
                muerto = false;
                animator.SetBool(pMuerto, false);
            }
            segundosFuera = 0f;
        }
        else
        {
            segundosFuera += Time.deltaTime;
            if (!muerto && segundosFuera > segundosHastaMuerte)
            {
                muerto = true;
                animator.SetBool(pMuerto, true);
            }
        }
        dentroZona = dentro;
    }

    public void FijarZona(double lat, double lon)
    {
        double dLat = radioZonaMetros / 111320.0;
        double dLon = radioZonaMetros / (111320.0 * System.Math.Cos(lat * System.Math.PI / 180.0));
        latitudMin = lat - dLat; latitudMax = lat + dLat;
        longitudMin = lon - dLon; longitudMax = lon + dLon;
        zonaFijada = true;
        PlayerPrefs.SetString("zona", string.Join(";", new[] { latitudMin, latitudMax, longitudMin, longitudMax }.Select6()));
        PlayerPrefs.Save();
    }

    void CargarZona()
    {
        string z = PlayerPrefs.GetString("zona", "");
        var p = z.Split(';');
        if (p.Length == 4 && double.TryParse(p[0], NumberStyles.Float, C, out var a) && double.TryParse(p[1], NumberStyles.Float, C, out var b) &&
            double.TryParse(p[2], NumberStyles.Float, C, out var c) && double.TryParse(p[3], NumberStyles.Float, C, out var d))
        {
            latitudMin = a; latitudMax = b; longitudMin = c; longitudMax = d;
            zonaFijada = true;
        }
    }

    // Eventos que traen incrustados las animaciones de ataque del asset (los usaban sus scripts de ejemplo,
    // que hemos quitado). Se reciben aquí vacíos para que Unity no avise de «AnimationEvent has no receiver».
    void SetAttackStart() { }
    void SetAttackEnd() { }

    void SeguirConCamara()
    {
        if (camara == null) return;
        // La cámara representa al usuario: no gira con el personaje, solo lo sigue
        Vector3 objetivo = transform.position + desplazamientoCamara;
        camara.position = Vector3.Lerp(camara.position, objetivo, 4f * Time.deltaTime);
        camara.rotation = Quaternion.LookRotation(transform.position + Vector3.up * 1.0f - camara.position);
    }

    // ------------------------------------------------------------------ interfaz
    void CrearInterfaz()
    {
        var canvas = UIConstructor.Canvas("Canvas Personaje").transform;
        Color panel = new Color(0.04f, 0.12f, 0.16f, 0.78f), blanco = Color.white, turquesa = UIConstructor.Hex("0E9F8E");
        UIConstructor.Panel("PanelEstado", canvas, 24, 24, 700, 470, panel);
        textoEstado = UIConstructor.Texto("Estado", canvas, 44, 40, 660, 440, 27, blanco);
        UIConstructor.Boton("BotonSensores", canvas, 1556, 24, 340, 80, "‹  Sensores", turquesa, blanco, () => SceneManager.LoadScene("Sensores"));
        UIConstructor.Boton("BotonCalibrar", canvas, 1556, 120, 340, 80, "Calibrar plano", UIConstructor.Hex("4F7CC9"), blanco,
                            () => Calibrar(lecturaAcc));
        UIConstructor.Boton("BotonZona", canvas, 1556, 216, 340, 80, "Fijar zona aquí", UIConstructor.Hex("E8913A"), blanco, () =>
        {
            if (Input.location.status == LocationServiceStatus.Running)
                FijarZona(Input.location.lastData.latitude, Input.location.lastData.longitude);
        });
        UIConstructor.Texto("Ayuda", canvas, 24, 1020, 1872, 40, 24, new Color(1, 1, 1, 0.85f), TextAnchor.LowerLeft).text =
            "Inclina el móvil para moverte · toca la pantalla para atacar · golpe hacia arriba para saltar";
    }

    void ActualizarInterfaz()
    {
        if (textoEstado == null) return;
        string zona;
        if (Simulando) zona = fueraSimulado ? "<color=#FF8A80>FUERA (simulado)</color>" : "<color=#7FD6CA>dentro (simulado)</color>";
        else if (Input.location.status != LocationServiceStatus.Running) zona = "GPS " + Localizacion.Estado;
        else
        {
            var g = Input.location.lastData;
            zona = (dentroZona ? "<color=#7FD6CA>dentro</color>" : "<color=#FF8A80>FUERA</color>") +
                   $"\n  {g.latitude.ToString("F6", C)}, {g.longitude.ToString("F6", C)} (±{g.horizontalAccuracy:F0} m)";
        }
        string animacion = muerto ? "Death" : direccionActual.ToString();
        textoEstado.text =
            $"<b>Rumbo del usuario:</b> {rumbo:F0}°  (trueHeading {Input.compass.trueHeading:F0}°)\n" +
            $"<b>Giro del personaje:</b> {transform.eulerAngles.y:F0}° (mira al norte)\n" +
            $"<b>Acelerómetro:</b> x {lecturaAcc.x:F2}  y {lecturaAcc.y:F2}  z {lecturaAcc.z:F2}\n" +
            $"<b>Inclinación (sobre la calibración):</b> lateral {lecturaAcc.x - calibracion.x:F2} · frontal {-(lecturaAcc.z - calibracion.z):F2}\n" +
            $"<b>Pico vertical:</b> {picoVertical:F2} g (salto > {umbralSalto:F1})\n" +
            $"<b>Zona GPS:</b> {zona}\n" +
            (!dentroZona && !muerto ? $"<b>Fuera desde hace:</b> {segundosFuera:F1} s (Death a los {segundosHastaMuerte:F0} s)\n" : "") +
            $"<b>Animación:</b> {animacion}";
    }
}

static class Extensiones
{
    public static string[] Select6(this double[] v)
    {
        var r = new string[v.Length];
        for (int i = 0; i < v.Length; i++) r[i] = v[i].ToString("F7", CultureInfo.InvariantCulture);
        return r;
    }
}
