# Práctica: Google Cardboard, recolección con la mirada

Escena en Unity 6 (URP) para **Google Cardboard**. El jugador recorre un terreno decorado con assets de la Asset Store y recoge **monedas mirándolas**. Si mira durante 2 segundos el **orbe morado** del pilar, todas las monedas que quedan vuelan hacia él.

 **Vídeo de demostración:** [enlace al vídeo](video.mp4)

 **APK:** [`CardboardRecoleccion.apk`](CardboardRecoleccion.apk) (Android 8.0 o superior, ARM64)

 **Contenido de la entrega:** `CardboardRecoleccion.apk`, `README.md`, `Scripts/` (scripts de la escena y, en `Scripts/Editor/`, las herramientas de editor) y `capturas/`.

 **Participantes:** Daniel Martínez Sopo | Guillermo López Concepción

---

## 1. Proyecto y SDK de Cardboard

- Proyecto **Universal 3D (URP)** en Unity 6.6, con los módulos de **Android Build Support** (OpenJDK, SDK y NDK).
- **Google Cardboard XR Plugin** 1.36.0, instalado desde el Package Manager con *Add package from git URL*: `https://github.com/googlevr/cardboard-xr-plugin.git`.
- Se importa el sample **Hello Cardboard** y sus materiales se pasan a URP (eran del pipeline Built-in y salían en rosa).
- *Active Input Handling* en **Input System Package (New)**.


### Error de compilación de `CardboardStartup.cs`

En el editor, `Api.UpdateScreenParams()` daba el error *"Please initialize Cardboard XR loader before calling this function"*. En la línea 70 se añadió la directiva de compilación para que esa llamada solo se ejecute en el móvil:

```csharp
#if !UNITY_EDITOR //Modificación
        Api.UpdateScreenParams(); //Línea en el código
#endif //Modificación
```

## 2. Configuración de Android

| Ajuste | Valor |
|---|---|
| Orientación | Landscape Left |
| Optimized Frame Pacing | Desactivado |
| Graphics APIs | OpenGLES3 (Vulkan desactivado) |
| Minimum / Target API Level | 26 / la más alta instalada |
| Scripting Backend | IL2CPP |
| Target Architectures | ARM64 |
| Internet Access | Require |
| Application Entry Point | Activity |
| Gradle | *Custom Main Gradle Template* y *Custom Gradle Properties Template*, con las dependencias de Cardboard |
| XR Plug-in Management (Android) | Cardboard XR Plugin |

![XR Plug-in Management](capturas/01-xr-plugin.png)
![Player Settings: gráficos](capturas/02-player-graficos.png)
![Player Settings: Android](capturas/03-player-android.png)

## 3. Assets de la Asset Store

- **Low Poly Environment – Nature Free** (Polytope Studio): árboles, rocas, arbustos, setas y flores para decorar el terreno. Se carga su versión URP (`PT_Nature_Free_URP_17.unitypackage`).
- **Old Coin** (Gravity Potato): el modelo de la moneda que se recolecta. Su material era del Built-in, así que se le creó uno URP con sus texturas.

![My Assets](capturas/04-asset-store.png)

## 4. Escena

| Objeto | Función |
|---|---|
| **Terreno** | Terrain con relieve, césped en llano y tierra en pendientes. Los bordes elevados cierran el mapa. |
| **Player** | XR-Rig: `CharacterController` + `MovimientoJugador`. |
| └ **Cabeza** → **Main Camera** | Cámara con `TrackedPoseDriver` (seguimiento de cabeza), el `CardboardReticlePointer` (raycast de la mirada) y un **Canvas en World Space** con el contador. |
| **Setup** | `CardboardStartup` e `IniciarXR`. |
| **Recolectables** | 12 monedas: `Recolectable` + `SphereCollider`, capa **Interactive**. |
| **Recuperador** | Pilar con orbe: `Recuperador` + `CapsuleCollider`, capa **Interactive**, y un cartel. |
| **Decoracion** | ~260 objetos del pack de naturaleza repartidos por el terreno. |

El retículo solo envía eventos a los objetos de la capa **Interactive**, y estos necesitan un **Collider** en el mismo objeto que el script.

![Escena](capturas/05-escena.png)

La cámara lleva el **Tracked Pose Driver** (dispositivo XR HMD, rotación y posición del *center eye*):

![Cámara](capturas/06-camara.png)

## 5. Recolectar con la mirada

Cuando el retículo apunta a una moneda, le envía `OnPointerEnter` y la moneda se ilumina en blanco. Si además el jugador está a menos de **3 m**, se recoge y el contador sube.

| Inicio | Mirando una moneda | Moneda recogida |
|---|---|---|
| ![Inicio](capturas/07-inicio.png) | ![Mirando](capturas/08-mirando-moneda.png) | ![Recogida](capturas/09-moneda-recogida.png) |

El jugador se desplaza en la dirección en la que mira:
- **Móvil:** manteniendo pulsado el botón del Cardboard (la pantalla) o con el stick de un mando.
- **Editor:** con WASD.

## 6. Recuperar las monedas

El **Recuperador** lanza un evento estático (`AlRecuperar`) cuando se le mira 2 s seguidos o se pulsa el botón del Cardboard. Todas las monedas están suscritas a ese evento y vuelan hacia el jugador.

| Recuperador | Mirándolo: las monedas vuelan | Todas recogidas |
|---|---|---|
| ![Recuperador](capturas/10-recuperador.png) | ![Atrayendo](capturas/11-atrayendo.png) | ![Final](capturas/12-todas.png) |

## 7. Scripts

| Script | Descripción |
|---|---|
| `MovimientoJugador.cs` | Avanza hacia donde mira la cámara: stick del mando, botón del Cardboard, WASD (editor) u opcionalmente mirando al suelo. Usa `CharacterController.SimpleMove`. |
| `Recolectable.cs` | Recibe `OnPointerEnter/Exit/Click` del retículo. Cambia de material al mirarlo y se recoge a < 3 m. Al lanzarse `AlRecuperar` vuela hacia el jugador. |
| `Recuperador.cs` | Temporizador de mirada (2 s) que lanza el evento `AlRecuperar`. |
| `ContadorUI.cs` | Muestra "Recolectados: X / N" en el Canvas World Space de la cámara. |
| `Flotar.cs` | Hace girar y flotar las monedas y el orbe. |
| `MirarCamara.cs` | Orienta el cartel del recuperador hacia el jugador. |
| `IniciarXR.cs` | En el móvil, inicia el loader de Cardboard si XR Management no lo ha hecho. |
| `EditorMouseLook.cs` | Solo editor: simula el giro de cabeza con las flechas o con botón derecho + ratón. |
| `CardboardStartup.cs` | Script de la demo, con la corrección del `#if !UNITY_EDITOR`. |
| `Editor/*.cs` | Herramientas del menú **Práctica**: crear la escena, configurar Android, compilar la APK y hacer capturas. |


**Problemas resueltos:**
- Al recoger una moneda no se desactiva el GameObject: se ocultan su render y su collider. Si se desactivara, el retículo daría *"SendMessage OnPointerExit has no receiver"*.
- La plantilla URP trae activadas las *Enter Play Mode Options* (no recargan escena ni dominio). El retículo conservaba el objeto mirado de la sesión anterior y daba `UnassignedReferenceException`, así que se desactivaron.
