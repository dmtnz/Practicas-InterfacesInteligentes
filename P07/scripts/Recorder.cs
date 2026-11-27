using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Recorder : MonoBehaviour
{
    // Variables de tipo AudioSource para usar en el código (una por altavoz)
    private AudioSource[] altavoces;

    // Micrófono que se usará y parámetros de la grabación
    private string microfono;
    public int duracion = 10;        // segundos máximos del AudioClip
    public int frecuencia = 44100;   // frecuencia de muestreo recomendada

    void Start()
    {
        // Recuperar los AudioSource de los altavoces (hijos de este objeto)
        altavoces = GetComponentsInChildren<AudioSource>();

        // Comprobar los dispositivos disponibles antes de usar ninguno
        if (Microphone.devices.Length == 0)
        {
            Debug.LogWarning("No se ha encontrado ningún micrófono");
            enabled = false;   // sin micrófono, el Update no hace nada
            return;
        }
        foreach (string dispositivo in Microphone.devices)
        {
            Debug.Log("Micrófono disponible: " + dispositivo);
        }
        microfono = Microphone.devices[0];

        // Iniciar la recogida de audio por el micrófono
        AudioClip clip = Microphone.Start(microfono, true, duracion, frecuencia);
        foreach (AudioSource altavoz in altavoces)
        {
            altavoz.clip = clip;
        }
    }

    void Update()
    {
        // Si se pulsa R, reproducir el clip que se ha vinculado a los altavoces
        if (Input.GetKeyDown(KeyCode.R))
        {
            foreach (AudioSource altavoz in altavoces)
            {
                altavoz.Play();
            }
        }

        // Si se pulsa T, finalizar la captación de audio por el micrófono
        if (Input.GetKeyDown(KeyCode.T))
        {
            Microphone.End(microfono);
            Debug.Log("Grabación detenida");
        }
    }
}