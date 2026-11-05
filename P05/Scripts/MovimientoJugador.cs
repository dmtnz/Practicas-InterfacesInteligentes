using UnityEngine;
using UnityEngine.InputSystem;

// Desplazamiento del jugador (va en el objeto Player / XR-Rig).
// El jugador avanza en la dirección hacia la que mira, usando:
//   1. El stick izquierdo de un mando (Bluetooth)
//   2. El botón del Cardboard mantenido pulsado (toca la pantalla)
//   3. WASD en el editor (para pruebas)
//   4. Opcional: mirar hacia el suelo dentro de un rango de ángulos
[RequireComponent(typeof(CharacterController))]
public class MovimientoJugador : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Cámara del jugador. Si se deja vacío se usa Camera.main")]
    public Transform camara;

    [Header("Movimiento")]
    public float velocidad = 3f;

    [Header("Andar con la vista")]
    [Tooltip("Si está activo, el jugador avanza al mirar hacia abajo entre anguloMinimo y anguloMaximo")]
    public bool andarMirandoAbajo = false;
    public float anguloMinimo = 35f;
    public float anguloMaximo = 70f;

    CharacterController controller;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (camara == null) camara = Camera.main.transform;
    }

    void Update()
    {
        // Direcciones de la cámara proyectadas en el plano horizontal
        Vector3 adelante = camara.forward;
        adelante.y = 0f;
        adelante.Normalize();

        Vector3 derecha = camara.right;
        derecha.y = 0f;
        derecha.Normalize();

        Vector2 entrada = LeerEntrada();
        Vector3 direccion = adelante * entrada.y + derecha * entrada.x;

        // SimpleMove aplica la gravedad, así el jugador sigue el relieve del terreno
        controller.SimpleMove(Vector3.ClampMagnitude(direccion, 1f) * velocidad);
    }

    Vector2 LeerEntrada()
    {
        // 1. Mando
        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.sqrMagnitude > 0.01f) return stick;
        }

        // 2. Botón del Cardboard (pulsa la pantalla) mantenido -> avanzar
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            return Vector2.up;

        // 3. Teclado (pruebas en el editor)
        if (Keyboard.current != null)
        {
            Vector2 teclas = Vector2.zero;
            if (Keyboard.current.wKey.isPressed) teclas.y += 1f;
            if (Keyboard.current.sKey.isPressed) teclas.y -= 1f;
            if (Keyboard.current.dKey.isPressed) teclas.x += 1f;
            if (Keyboard.current.aKey.isPressed) teclas.x -= 1f;
            if (teclas != Vector2.zero) return teclas;
        }

        // 4. Mirar hacia abajo
        if (andarMirandoAbajo)
        {
            float pitch = camara.eulerAngles.x;   // positivo = mirando hacia abajo
            if (pitch > 180f) pitch -= 360f;
            if (pitch > anguloMinimo && pitch < anguloMaximo) return Vector2.up;
        }

        return Vector2.zero;
    }
}
