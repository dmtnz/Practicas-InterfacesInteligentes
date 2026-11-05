using UnityEngine;

// Efecto visual: gira el objeto y lo hace subir y bajar suavemente.
// Se pone en el hijo que lleva el modelo, no en el objeto con el collider.
public class Flotar : MonoBehaviour
{
    public float velocidadGiro = 60f;
    public float amplitud = 0.15f;
    public float frecuencia = 1f;

    Vector3 posInicial;
    float desfase;

    void Start()
    {
        posInicial = transform.localPosition;
        desfase = Random.value * 10f;
    }

    void Update()
    {
        transform.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.World);
        float y = Mathf.Sin((Time.time + desfase) * frecuencia * Mathf.PI * 2f) * amplitud;
        transform.localPosition = posInicial + Vector3.up * y;
    }
}
