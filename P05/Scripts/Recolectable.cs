using System;
using UnityEngine;

// Objeto que se recolecta con la vista.
// - Se recoge cuando el jugador lo está mirando Y está a menos de distanciaRecoleccion.
// - Cuando el Recuperador lanza su evento, vuela hacia el jugador y se recoge al llegar.
//
// Requisitos: tener un Collider en este mismo objeto y estar en la capa "Interactive".
// El CardboardReticlePointer llama por SendMessage a OnPointerEnter/Exit/Click.
[RequireComponent(typeof(Collider))]
public class Recolectable : MonoBehaviour
{
    // Contador global y evento para la UI
    public static int recolectados = 0;
    public static int total = 0;          // nº de recolectables que hay en la escena
    public static event Action<int> AlRecolectar;

    [Header("Recolección")]
    [Tooltip("Distancia máxima (desde la cámara) para recoger el objeto mirándolo. Debe ser menor que el alcance del retículo (10 por defecto)")]
    public float distanciaRecoleccion = 3f;

    [Header("Atracción hacia el jugador")]
    public float velocidadAtraccion = 6f;

    [Header("Feedback (opcional)")]
    public Material materialMirado;
    public AudioClip sonidoRecoger;

    Transform jugador;
    Renderer rend;
    Material materialOriginal;
    bool mirado, atraido, recogido;

    // Reinicia los estáticos al entrar en Play (por si la recarga de dominio está desactivada)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstaticos()
    {
        recolectados = 0;
        total = 0;
        AlRecolectar = null;
    }

    void Awake()     { total++; }
    void OnEnable()  { Recuperador.AlRecuperar += Atraer; }
    void OnDisable() { Recuperador.AlRecuperar -= Atraer; }

    void Start()
    {
        jugador = Camera.main.transform;
        rend = GetComponentInChildren<Renderer>();
        if (rend != null) materialOriginal = rend.sharedMaterial;
    }

    void Update()
    {
        if (recogido) return;

        if (atraido)
        {
            Vector3 destino = jugador.position + Vector3.down * 0.5f;
            transform.position = Vector3.MoveTowards(transform.position, destino,
                                                     velocidadAtraccion * Time.deltaTime);
            if (Vector3.Distance(transform.position, destino) < 0.6f) Recoger();
        }
        else if (mirado && Vector3.Distance(transform.position, jugador.position) <= distanciaRecoleccion)
        {
            Recoger();
        }
    }

    // Llamado por el evento del Recuperador
    void Atraer()
    {
        if (recogido) return;
        atraido = true;

        // Evita que la física interfiera mientras vuela hacia el jugador
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;
        GetComponent<Collider>().enabled = false;
    }

    void Recoger()
    {
        recogido = true;
        recolectados++;
        if (sonidoRecoger != null) AudioSource.PlayClipAtPoint(sonidoRecoger, transform.position);
        AlRecolectar?.Invoke(recolectados);

        // No se desactiva el GameObject: el retículo le va a enviar OnPointerExit en el siguiente
        // frame y, si estuviera inactivo, SendMessage daría el error "has no receiver".
        // Se oculta y se le quita el collider para que el rayo ya no lo detecte.
        GetComponent<Collider>().enabled = false;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
        foreach (var b in GetComponentsInChildren<Flotar>()) b.enabled = false;
    }

    // ---- Eventos de la mirada (los envía CardboardReticlePointer) ----
    public void OnPointerEnter()
    {
        mirado = true;
        CambiarMaterial(true);
    }

    public void OnPointerExit()
    {
        mirado = false;
        CambiarMaterial(false);
    }

    public void OnPointerClick()
    {
        // La recolección es solo con la vista; se deja vacío para que SendMessage no dé error.
    }

    void CambiarMaterial(bool mirando)
    {
        if (rend == null || materialMirado == null) return;
        rend.sharedMaterial = mirando ? materialMirado : materialOriginal;
    }
}
