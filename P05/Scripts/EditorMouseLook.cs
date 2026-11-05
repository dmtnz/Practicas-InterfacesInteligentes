using UnityEngine;
using UnityEngine.InputSystem;

// Solo para pruebas en el editor (en el móvil no hace nada): simula el giro de cabeza.
//  - Botón derecho del ratón + mover el ratón
//  - Flechas del teclado
// Va en el PADRE de la cámara (Cabeza), no en la cámara: el TrackedPoseDriver le pisaría la rotación.
public class EditorMouseLook : MonoBehaviour
{
    public float sensibilidad = 0.15f;
    public float velocidadFlechas = 90f;   // grados por segundo
    float yaw, pitch;

#if UNITY_EDITOR
    void Update()
    {
        if (Mouse.current != null && Mouse.current.rightButton.isPressed)
        {
            Vector2 d = Mouse.current.delta.ReadValue();
            yaw += d.x * sensibilidad;
            pitch -= d.y * sensibilidad;
        }

        if (Keyboard.current != null)
        {
            float v = velocidadFlechas * Time.deltaTime;
            if (Keyboard.current.leftArrowKey.isPressed)  yaw -= v;
            if (Keyboard.current.rightArrowKey.isPressed) yaw += v;
            if (Keyboard.current.upArrowKey.isPressed)    pitch -= v;
            if (Keyboard.current.downArrowKey.isPressed)  pitch += v;
        }

        pitch = Mathf.Clamp(pitch, -80f, 80f);
        transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
    }
#endif
}
