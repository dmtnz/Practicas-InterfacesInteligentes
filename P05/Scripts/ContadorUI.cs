using UnityEngine;
using UnityEngine.UI;

// Muestra "Recolectados: X / N" en un Text de UI.
// En VR el Canvas tiene que estar en modo World Space (Screen Space - Overlay no se ve en las gafas).
// En la escena va en un Canvas World Space hijo de la cámara, a 1,5 m por delante.
public class ContadorUI : MonoBehaviour
{
    public Text texto;

    void OnEnable()  { Recolectable.AlRecolectar += Actualizar; }
    void OnDisable() { Recolectable.AlRecolectar -= Actualizar; }

    void Start()
    {
        // Start se ejecuta después de todos los Awake, así que Recolectable.total ya está calculado
        Actualizar(Recolectable.recolectados);
    }

    void Actualizar(int recogidos)
    {
        if (texto == null) return;
        int total = Recolectable.total;
        texto.text = recogidos >= total && total > 0
            ? "¡Todos recolectados!"
            : $"Recolectados: {recogidos} / {total}";
    }
}
