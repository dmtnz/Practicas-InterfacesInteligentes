# Práctica: XR Interaction Toolkit + Meta XR Simulator

Escena en Unity 6 (URP) con un **cubo** y una **esfera** que se seleccionan con un **Ray Interactor** y cambian de color, y un **zombi de la Asset Store** que se coge con un **Direct Interactor** y actualiza la UI al agarrarlo. Se prueba con el **Meta XR Simulator**.

🎥 **Vídeo de demostración:** [enlace al vídeo](video.mp4)

---

## 1. Instalación de paquetes

Desde el Package Manager:

- **Unity Registry:** XR Plugin Management, OpenXR Plugin y XR Interaction Toolkit 3.6.1. De este último se importa el sample **Starter Assets** y, cuando lo pide, **TMP Essential Resources**.
- **Asset Store:** Meta XR Core SDK y el pack *3D Characters Zombie City Streets Lowpoly Pack - Lite*, del que sale el objeto interactuable.
- **Meta XR Simulator:** se instala desde el *Project Setup Tool* de Meta (recomendación *Newest Meta XR Simulator*). Se descarga un `.msi` que se instala como programa de Windows.

![Paquetes instalados](img/01-paquetes.png)

## 2. Configuración de OpenXR y del simulador

- **XR Plug-in Management → OpenXR**, activado en la pestaña **Standalone (Windows)**, que es la que usa el simulador.
- **Interaction Profiles:** Oculus Touch, Meta Quest Touch Plus, Meta Quest Touch Pro y Eye Gaze (opcional).
- **Feature Group:** Meta XR.
- Los avisos de *Project Validation* y del *Project Setup Tool* de Meta se resolvieron con *Fix* / *Apply*, salvo los opcionales (Meta XR Operator y los de la Platform SDK).

![OpenXR](img/02-openxr.png)

En la aplicación **Meta XR Simulator** se activa el interruptor *XR Simulator runtime enabled* para que sea el runtime OpenXR del sistema. Así, al pulsar Play en Unity la escena se abre en el simulador.

![Simulador](img/03-simulador.png)

## 3. Escena

1. Se elimina la **Main Camera**, porque el rig XR ya trae su propia cámara.
2. Se añade el prefab **XR Origin (XR Rig)** de los Starter Assets. Incluye la locomoción (Move, Turn y Teleportation).
3. Se añaden un **Plane**, un **Cube** (`z = 3`), una **Sphere** (`z = 6`) y una **Mesa** con el **zombi** encima (`z = 0.7`), cada uno a una distancia distinta.
4. Se añade un **Canvas en World Space** con un texto TextMeshPro que hace de UI.

### Ray Interactor y Direct Interactor

En XRI 3.x el XR Origin trae por defecto un *Near-Far Interactor*, que combina rayo y agarre directo. Para seguir el enunciado, en cada mando (Left/Right Controller):

- Se desactiva el **Near-Far Interactor**.
- Se añaden los prefabs **Ray Interactor** y **Direct Interactor** de los Starter Assets, con `Position = 0`, su *Handedness* y el *Select Input* copiado del Near-Far (`XRI Left/Right Interaction/Select`).

![Hierarchy](img/04-hierarchy.png)

### Interaction Layers

Para que cada interactor solo actúe sobre sus objetos se usan **Interaction Layer Masks**:

| Capa | Interactor | Interactuables |
|---|---|---|
| `Ray` | Ray Interactor | Cube y Sphere |
| `Direct` | Direct Interactor | Zombi |

De esta forma el zombi no se puede coger con el rayo (el rayo se pone rojo) y el cubo y la esfera no se cogen con la mano.

![Interaction Layers](img/05-interaction-layers.png)
![Ray Interactor](img/06-ray-interactor.png)

## 4. Objetos interactuables

Cada objeto lleva los tres componentes que piden los apuntes: **Collider** (con *Is Trigger* desactivado), **Rigidbody** y **XR Grab Interactable**.

| Objeto | Collider | Interaction Layer | Script |
|---|---|---|---|
| Cube | Box Collider | Ray | `CambiarColorAlSeleccionar` |
| Sphere | Sphere Collider | Ray | `CambiarColorAlSeleccionar` |
| Zombi | Capsule Collider (ajustado al cuerpo) | Direct | `ActualizarUIAlAgarrar` |

![Cubo](img/07-cubo.png)
![Cubo - XR Grab Interactable](img/07b-cubo-grab.png)
![Zombi](img/08-zombi.png)
![Zombi - XR Grab Interactable](img/08b-zombi-grab.png)

## 5. Scripts

Los dos scripts siguen el **patrón observador**: se suscriben con `AddListener` a los eventos `selectEntered` y `selectExited` del `XR Grab Interactable`, y reaccionan cuando el interactor selecciona o suelta el objeto.

- **`CambiarColorAlSeleccionar.cs`** (cubo y esfera): al seleccionar, cambia el color del material (`_BaseColor` en URP) al color configurado en el Inspector. Al soltar, vuelve al color original.
- **`ActualizarUIAlAgarrar.cs`** (zombi): al agarrar, muestra en el texto de la UI *"Zombi AGARRADO"* y cuántas veces se ha cogido. Al soltar, muestra *"Zombi soltado"*.

## 6. Resultado

Controles usados en el Meta XR Simulator: **WASD** para moverse, **flechas o botón derecho + ratón** para girar y **U (Grip)** para seleccionar o agarrar.

| Cubo/esfera seleccionados con el rayo | Zombi agarrado con el Direct Interactor |
|---|---|
| ![Color](img/09-play-color.png) | ![Zombi](img/10-play-zombi.png) |
