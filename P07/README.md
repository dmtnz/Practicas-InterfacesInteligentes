# Práctica 7 - Interfaces Multimodales: micrófono y cámara

Práctica en Unity 6.6 (URP) sobre el uso de los componentes de entrada del dispositivo: el **micrófono** y la **cámara**. Se hace en dos escenas:

- **Guerreros** (ejercicio 1): escena de la práctica 4, en la que suena un efecto de sonido cuando un guerrero alcanza su objetivo.
- **Microfono** (ejercicios 2 a 5): espacio abierto con una pantalla central y dos altavoces. Los altavoces reproducen lo que capta el micrófono y la pantalla muestra lo que capta la webcam, de la que se pueden guardar fotogramas.

🎥 **Vídeos de demostración:**
- [Ejercicio 1: sonido de los guerreros](ejer1.mp4)
- [Ejercicios 2 a 5: micrófono y cámara](ejer2to5.mp4)

📁 **Contenido de la entrega:** `README.md`, los dos vídeos, `scripts/` e `img/`.

---

## Preparación del proyecto

- Proyecto nuevo **Universal 3D (URP)** en Unity 6.6.
- Los scripts de la práctica 4 usan el sistema de entrada antiguo (`Input.GetAxis`), así que en *Project Settings → Player → Active Input Handling* se ha puesto **Both**.
- Se importaron los sonidos de la carpeta adjunta del enunciado en `Assets/Sonidos`.
- En Windows hay que permitir el acceso de las aplicaciones de escritorio al micrófono y a la cámara (*Configuración → Privacidad y seguridad*).

---

## Ejercicio 1 - Sonido al alcanzar un objetivo

![Guerreros](img/guerreros.gif)

Se ha reconstruido la escena de los guerreros de la práctica 4 con sus scripts (`AgenteHumanoide`, `ZonaDeteccion` y `MovimientoJugador`):

| Objeto | Configuración |
|---|---|
| **Jugador** | Cubo con tag `Cubo`, `Rigidbody` (rotación X y Z congelada) y `MovimientoJugador`. Se mueve con WASD o las flechas. |
| **Guerrero1** | Tag `Tipo1`, `AgenteHumanoide` con *Escudo Asignado* = `EscudoA` y un `AudioSource`. |
| **Guerrero2** | Tag `Tipo2`, `AgenteHumanoide` y un `AudioSource`. |
| **EscudoA / EscudoB** | Cilindros aplanados con tag `Escudo2`, a la misma altura que el centro de los guerreros. |

El comportamiento es el de la práctica 4: si el cubo choca con un guerrero `Tipo2`, el `Tipo1` va a su escudo asignado, y si choca con un `Tipo1`, el `Tipo2` va al escudo `Escudo2` más cercano.

**Reproducción del sonido.** Cada guerrero tiene un componente **`AudioSource`** con el sonido `katana` asignado desde el editor (campo *Audio Generator*) y *Play On Awake* desactivado, para que no suene al empezar. En `AgenteHumanoide` se recupera el componente en `Start()`:

```csharp
audioLlegada = GetComponent<AudioSource>();
```

En `Update()`, cuando el guerrero está a menos de `margenLlegada` de su objetivo, se reproduce el sonido y se deja de perseguir el objetivo, de modo que suena **una sola vez** por llegada:

```csharp
else
{
    // Ha alcanzado el objetivo: reproduce el sonido una vez y deja de perseguirlo
    if (audioLlegada != null) audioLlegada.Play();
    objetivoActual = null;
}
```

La llegada se detecta por distancia y no con `OnCollisionEnter`, porque los guerreros tienen un `Rigidbody` **cinemático** y los escudos no tienen `Rigidbody`. Entre un cinemático y un collider estático Unity no genera eventos de colisión. El choque con el jugador sí los genera, porque el `Rigidbody` del jugador no es cinemático.

---

## Ejercicio 2 - Reproducir el sonido del micrófono

![Escena del micrófono](img/microfono.png)

Escena `Microfono`:
- Suelo amplio.
- **Pantalla** central: un cubo aplanado con un material URP *Unlit*.
- Objeto vacío **Altavoces** con dos hijos, `AltavozIzq` y `AltavozDer`. Cada hijo tiene un `AudioSource` sin clip y con *Play On Awake* desactivado.

El script **`Recorder`** va en el objeto padre `Altavoces` y sigue la plantilla del enunciado:

1. En `Start()` recupera los `AudioSource` de los altavoces con `GetComponentsInChildren<AudioSource>()`.
2. Comprueba los dispositivos disponibles con `Microphone.devices`. Si no hay ninguno, avisa y desactiva el script; si hay varios, los muestra en la consola y usa el primero.
3. Inicia la grabación con `Microphone.Start(microfono, true, 10, 44100)`: un `AudioClip` de 10 segundos en bucle a 44100 Hz. Ese clip se asigna a los dos altavoces.
4. En `Update()`, con la tecla **R** los altavoces reproducen el clip (`Play()`), y con la tecla **T** se finaliza la captación de audio (`Microphone.End(microfono)`).

El micrófono se arranca una sola vez desde el padre, en lugar de un script por altavoz, para no llamar dos veces a `Microphone.Start` sobre el mismo dispositivo.

---

## Ejercicios 3, 4 y 5 - Cámara

![Pantalla con la cámara](img/camara.png)

El script **`TV`** va en el objeto `Pantalla` y sigue la plantilla del enunciado.

**Ejercicio 3: imagen de la cámara en la pantalla.** En `Start()` se obtiene el material de la pantalla (`GetComponent<Renderer>().material`) y se crea un `WebCamTexture` con la primera cámara disponible. Las teclas son:

| Tecla | Acción |
|---|---|
| **S** | Asigna la `WebCamTexture` a la `mainTexture` del material y empieza la captura con `Play()`. |
| **P** | Pausa el vídeo con `Pause()`: se queda el último fotograma. |
| **O** | Detiene la cámara con `Stop()` y la libera. |
| **X** | Guarda un fotograma (ejercicio 5). |

Se usa `GetKeyDown` en vez de `GetKey` para que cada pulsación ejecute la acción una sola vez. Con `GetKey`, mantener la X pulsada guardaría una imagen en cada frame.

En la cara del cubo que mira a la cámara la imagen aparecía cabeza abajo, por la orientación de las coordenadas UV de esa cara. Se corrigió poniendo el *Tiling Y* del material `MatPantalla` a **-1**. Las capturas guardadas no se veían afectadas, porque copian directamente los píxeles de la cámara.

**Ejercicio 4: nombre de la cámara.** Al arrancar se muestran en la consola todas las cámaras de `WebCamTexture.devices` y el nombre de la que se usa (`webcamTexture.deviceName`). En este equipo es la *Integrated Camera*. También salen los micrófonos que detecta el `Recorder`:

![Consola](img/consola.png)

**Ejercicio 5: guardar fotogramas.** Al pulsar **X**, si la cámara está encendida, se crea una `Texture2D` del tamaño de la imagen, se le copian los píxeles con `GetPixels`/`SetPixels`, se aplica con `Apply()` y se guarda en PNG con `EncodeToPNG()`. Los ficheros se llaman `captura1.png`, `captura2.png`, etc. (con un contador) y se guardan en la carpeta `Capturas`, junto a `Assets`. La ruta de cada fichero se muestra en la consola.

Fotograma guardado:

![Captura guardada](img/captura1.png)

---

## Scripts

| Script | Escena | Descripción |
|---|---|---|
| `AgenteHumanoide.cs` | Guerreros | Script de la práctica 4, modificado para reproducir el `AudioSource` al alcanzar el objetivo. |
| `MovimientoJugador.cs` | Guerreros | De la práctica 4, sin cambios: movimiento del cubo. |
| `ZonaDeteccion.cs` | Guerreros | De la práctica 4, sin cambios: se incluye porque `AgenteHumanoide` se suscribe a su evento. |
| `Recorder.cs` | Microfono | Graba con el micrófono y lo reproduce por los altavoces (R) y detiene la grabación (T). |
| `Tv.cs` | Microfono | Muestra la webcam en la pantalla (S/P/O), escribe el nombre de la cámara y guarda fotogramas en PNG (X). |
