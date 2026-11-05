using System;
using UnityEngine;

// Objeto que, al seleccionarlo con la vista, hace que todos los recolectables
// que quedan en la escena vuelen hacia el jugador.
// Se activa manteniendo la mirada tiempoMirada segundos, o con el botón del Cardboard.
//
// Requisitos: Collider en este mismo objeto y capa "Interactive".
[RequireComponent(typeof(Collider))]
public class Recuperador : MonoBehaviour
{
    public static event Action AlRecuperar;

    [Tooltip("Segundos que hay que mantener la mirada para activarlo")]
    public float tiempoMirada = 2f;

    [Header("Feedback (opcional)")]
    public Material materialMirado;

    Renderer rend;
    Material materialOriginal;
    bool mirado, activadoEstaMirada;
    float temporizador;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstaticos()
    {
        AlRecuperar = null;
    }

    void Start()
    {
        rend = GetComponentInChildren<Renderer>();
        if (rend != null) materialOriginal = rend.sharedMaterial;
    }

    void Update()
    {
        if (!mirado || activadoEstaMirada) return;

        temporizador += Time.deltaTime;
        if (temporizador >= tiempoMirada) Activar();
    }

    void Activar()
    {
        activadoEstaMirada = true;   // no se repite hasta apartar la vista
        Debug.Log("Recuperador activado: los recolectables vuelven al jugador");
        AlRecuperar?.Invoke();
    }

    // ---- Eventos de la mirada (los envía CardboardReticlePointer) ----
    public void OnPointerEnter()
    {
        mirado = true;
        temporizador = 0f;
        activadoEstaMirada = false;
        if (rend != null && materialMirado != null) rend.sharedMaterial = materialMirado;
    }

    public void OnPointerExit()
    {
        mirado = false;
        temporizador = 0f;
        if (rend != null && materialOriginal != null) rend.sharedMaterial = materialOriginal;
    }

    public void OnPointerClick()
    {
        if (!activadoEstaMirada) Activar();
    }
}
