using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class TV : MonoBehaviour
{
    // Material de la pantalla, textura de la cámara y directorio donde guardar las imágenes
    private Material tvMaterial;
    private WebCamTexture webcamTexture;
    private string savePath;

    int captureCounter = 1;

    void Start()
    {
        // Material del objeto sobre el que se pinta (la pantalla)
        tvMaterial = GetComponent<Renderer>().material;

        // Comprobar las cámaras disponibles antes de usar ninguna
        WebCamDevice[] camaras = WebCamTexture.devices;
        if (camaras.Length == 0)
        {
            Debug.LogWarning("No se ha encontrado ninguna cámara");
            enabled = false;
            return;
        }
        foreach (WebCamDevice camara in camaras)
        {
            Debug.Log("Cámara disponible: " + camara.name);
        }

        // Inicializar la WebCamTexture con la primera cámara
        webcamTexture = new WebCamTexture(camaras[0].name);

        // Ejercicio 4: nombre de la cámara en la consola
        Debug.Log("Usando la cámara: " + webcamTexture.deviceName);

        // Carpeta Capturas junto a la carpeta Assets del proyecto
        savePath = Path.Combine(Application.dataPath, "..", "Capturas");
        Directory.CreateDirectory(savePath);
    }

    void Update()
    {
        // S: asignar a la mainTexture del material lo que capta la cámara y empezar
        if (Input.GetKeyDown("s"))
        {
            tvMaterial.mainTexture = webcamTexture;
            webcamTexture.Play();
        }

        // P: pausar el vídeo (se queda congelado el último fotograma)
        if (Input.GetKeyDown("p"))
        {
            webcamTexture.Pause();
        }

        // O: detener la cámara (se libera la webcam)
        if (Input.GetKeyDown("o"))
        {
            webcamTexture.Stop();
        }

        // X: tomar un fotograma y guardarlo como PNG (ejercicio 5)
        if (Input.GetKeyDown("x"))
        {
            if (!webcamTexture.isPlaying)
            {
                Debug.LogWarning("Pulsa S para encender la cámara antes de capturar");
                return;
            }
            Texture2D snapshot = new Texture2D(webcamTexture.width, webcamTexture.height);
            snapshot.SetPixels(webcamTexture.GetPixels());
            snapshot.Apply();
            string fichero = Path.Combine(savePath, "captura" + captureCounter.ToString() + ".png");
            File.WriteAllBytes(fichero, snapshot.EncodeToPNG());
            Debug.Log("Fotograma guardado en " + fichero);
            captureCounter++;
        }
    }
}