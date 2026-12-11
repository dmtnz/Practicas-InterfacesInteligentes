# Interfaces Multimodales – Uso de componentes en Unity3D (Parte 2): Sensores

**Unity 6.6 (6000.6.3f1) · URP · Android (IL2CPP, ARM64, API mínima 26) · Orientación horizontal izquierda**

![Ejecución de la práctica](P08-Sensores.gif)

La APK `P08-Sensores.apk` contiene dos escenas: **Sensores** (ejercicio 1) y **Personaje** (ejercicio 2). Se pasa de una a otra con el botón de la esquina superior derecha.

---

## 1. Aplicación que muestra los sensores del móvil

**Script:** `SensoresUI.cs`, con la interfaz construida por código en `UIConstructor.cs`.

Para cada sensor del nuevo Input System, el script:

- comprueba si el dispositivo existe con `X.current`;
- lo activa en `OnEnable` con `InputSystem.EnableDevice(...)` y lo desactiva en `OnDisable` con `InputSystem.DisableDevice(...)`;
- comprueba en cada tarjeta que está activo con `InputDevice.enabled`;
- muestra su valor cada 0,1 s.

En la cabecera aparecen el número total de dispositivos (`InputSystem.devices.Count`), los sensores presentes y los activos. Los sensores que el móvil no tiene salen como *"No disponible en este dispositivo"*.

| Sensor (Input System) | Magnitud mostrada | Unidad |
|---|---|---|
| `Accelerometer` | aceleración x, y, z | g |
| `Gyroscope` | velocidad angular x, y, z | rad/s |
| `GravitySensor` | gravedad x, y, z | g |
| `AttitudeSensor` | orientación (ángulos de Euler) | grados |
| `LinearAccelerationSensor` | aceleración sin gravedad x, y, z | g |
| `MagneticFieldSensor` | campo magnético x, y, z | µT |
| `LightSensor` | iluminancia | lux |
| `PressureSensor` | presión atmosférica | hPa |
| `ProximitySensor` | distancia | cm |
| `HumiditySensor` | humedad relativa | % |
| `AmbientTemperatureSensor` | temperatura | °C |
| `StepCounter` | pasos | pasos |

También se muestran la **brújula** (`Input.compass`: `trueHeading`, `magneticHeading`, `headingAccuracy`) y el **GPS** (`Input.location.lastData`: latitud, longitud, altitud, precisión y hora de la lectura). Ambos se arrancan una sola vez desde `Localizacion.cs`, que primero pide los permisos en tiempo de ejecución (`Permisos.cs`).

### Medidas tomadas

Medidas tomadas el 11/12/2026. En el laboratorio el móvil estaba apoyado plano sobre la mesa (lectura de GPS de las 10:04:08). En el jardín estaba en la mano, en horizontal e inclinado hacia el usuario (lectura de las 10:06:59).

| Sensor | Laboratorio | Jardín de la ESIT |
|---|---|---|
| Acelerómetro (g) | x −0,01 · y −0,06 · z −0,99 | x 0,00 · y −0,79 · z −0,60 |
| Giroscopio (rad/s) | x 0,00 · y 0,00 · z 0,00 | x 0,01 · y 0,00 · z 0,00 |
| Gravedad (g) | x −0,01 · y −0,06 · z −1,00 | x 0,00 · y −0,79 · z −0,62 |
| Actitud (°) | x 359,4 · y 356,4 · z 273,1 | x 360,0 · y 308,1 · z 269,7 |
| Aceleración lineal (g) | x 0,01 · y 0,00 · z 0,00 | x 0,00 · y 0,00 · z 0,03 |
| Campo magnético (µT) | x 64,8 · y 41,4 · z 14,9 | x 2,1 · y 8,3 · z −33,8 |
| Luz (lux) | 109 | 3014 |
| Presión (hPa) | 959,1 | 958,8 |
| Proximidad (cm) | 5,0 (nada delante) | 5,0 (nada delante) |
| Humedad (%) | no disponible | no disponible |
| Temperatura (°C) | no disponible | no disponible |
| Podómetro (pasos) | 0 | 17 682 (desde el último reinicio del móvil) |
| Brújula, `trueHeading` (°) | 29,7 (magnético 33,1 · ±1°) | 13,0 (magnético 16,4 · ±1°) |
| Latitud / longitud | 28,483090 / −16,321390 | 28,482700 / −16,321580 |
| Altitud (m) | 602,8 | 604,3 |
| Precisión GPS (m) | ±26,4 | ±3,8 |

**Comentario:**

- **Postura del móvil.** En el laboratorio el móvil está plano, así que toda la gravedad cae en el eje z (−1 g). En el jardín se sujeta inclinado y la gravedad se reparte entre y (−0,79) y z (−0,60). El giroscopio y la aceleración lineal están casi a 0 en los dos casos porque el móvil está quieto.
- **Luz.** Unos 109 lux con la luz artificial del laboratorio frente a unos 3000 lux al aire libre: casi 30 veces más.
- **Campo magnético.** En el jardín el módulo es de unos 35 µT, en el orden del campo terrestre en Canarias (unos 38 µT). En el laboratorio sube a unos 78 µT: los ordenadores, los cables y la estructura metálica del edificio lo distorsionan. Por eso la brújula es menos fiable dentro, aunque declare una precisión de ±1°. La diferencia entre norte geográfico y magnético es la misma en los dos sitios, unos 3,4°: es la declinación magnética que aplica Android.
- **GPS.** Dentro del edificio la precisión es de ±26 m, y en las primeras pruebas en interior llegó a ±80 m. Al aire libre baja a ±3,8 m. Por eso la prueba de la zona y de Death se hace fuera: con ±26 m de error, una zona de ±25 m no sirve.
- **Presión y altitud.** La presión es 0,3 hPa mayor en el laboratorio, unos 2,5 m más abajo. Encaja con la altitud del GPS, 1,5 m más baja dentro, dentro de su error.
- **Podómetro.** Marca 0 en el laboratorio porque el sensor no informa hasta que detecta un paso. En el jardín, después de caminar, da el total de pasos acumulado desde que se encendió el móvil (17 682).
- **No disponibles.** Este móvil no tiene sensor de humedad ni de temperatura ambiente, y la aplicación los muestra como "No disponible".

![Sensores en el laboratorio](capturas/captura-laboratorio.jpg)
![Sensores en el jardín de la ESIT](capturas/sensores-jardin.png)

---

## 2. Personaje controlado con los sensores

**Script:** `PersonajeSensores.cs`, en el personaje *Female Warrior Assassin* (Asset Store). El Animator Controller (`Assets/Practica/Personaje.controller`) usa estos parámetros:

| Parámetro | Tipo | Uso |
|---|---|---|
| `Direccion` | int | 0 Idle · 1 RunForward · 2 RunBackward · 3 RunLeft · 4 RunRight · 5 RunForwardLeft · 6 RunForwardRight |
| `Attack` | trigger | ataque; al terminar vuelve a Idle y de ahí al estado de movimiento que toque |
| `Jump` | trigger | salto; igual que el ataque |
| `Muerto` | bool | `Death` mientras sea verdadero; al ponerse a falso vuelve a Idle |

### a) Mirar siempre al norte

- Al empezar se activan la brújula y la localización, porque `trueHeading` solo vale algo con la localización en marcha: `Input.compass.enabled = true` e `Input.location.Start()`.
- En cada frame se lee `Input.compass.trueHeading`, que es hacia dónde mira el usuario. Al principio sumábamos 90° porque la aplicación va en horizontal izquierda. Al probarlo en el móvil junto a una app de brújula, el norte salía girado 90°: con el norte a la izquierda, el personaje miraba hacia el usuario. En Android, `trueHeading` ya tiene en cuenta la orientación horizontal, así que la corrección (`correccionHorizontal`) se ha dejado a 0.
- El personaje se gira `-rumbo` grados en Y. Así su frente (+Z) queda siempre apuntando al norte real, aunque el usuario gire sobre sí mismo.
- El giro es suave: `Quaternion.Slerp(rotación actual, objetivo, velocidadGiro · Δt)`.
- Mientras solo gira, el personaje sigue en **Idle**.
- Una flecha roja con una "N" en el suelo marca el norte.

### b) Movimiento según la inclinación (acelerómetro)

- Con el móvil plano en horizontal, el eje **z** del acelerómetro mide la inclinación adelante/atrás y el **x** la lateral.
- Hacia delante, z es negativa, así que se invierte: `frontal = -a.z`, `lateral = a.x`.
- Zona muerta: si `|valor| < 0,1` en un eje, ese eje cuenta como 0. Por eso pequeños temblores no mueven al personaje.
- La velocidad es proporcional a la inclinación: `velocidad = velocidadMáxima · clamp(|inclinación| / inclinaciónMáxima, 0, 1)`.
- El desplazamiento se hace en los ejes locales del personaje: `transform.forward` y `transform.right`. Así sigue mirando al norte mientras corre de lado o hacia atrás.
- La animación se elige según la combinación de ejes: RunForward, RunBackward, RunLeft, RunRight, RunForwardLeft o RunForwardRight.
- **Calibración:** nadie sujeta el móvil totalmente vertical ni totalmente plano. Por eso, al entrar en la escena, la postura en la que se sujeta el móvil durante el primer segundo se toma como reposo, y la inclinación se mide desde ahí. El botón **Calibrar plano** repite esa calibración en cualquier momento. Sin ella, la postura normal para mirar la pantalla ya daba un eje z de unos −0,6 y el personaje corría hacia delante sin parar.

### c) Límite geográfico (GPS)

- La posición sale de `Input.location.lastData` (latitud y longitud).
- La zona permitida es un rectángulo `[latitudMin, latitudMax] × [longitudMin, longitudMax]`.
- Con la primera lectura de GPS se fija automáticamente una zona de ±25 m alrededor de esa posición, que se guarda en `PlayerPrefs`. El botón **Fijar zona aquí** la vuelve a centrar en la posición actual. También se puede desactivar `fijarZonaAlArrancar` y escribir los límites a mano en el Inspector.
- **Fuera de la zona:** se ignora el acelerómetro y el personaje se queda en **Idle**.
- Si sigue fuera más de `segundosHastaMuerte` (5 s), `Muerto = true` y se reproduce **Death**.
- **Al volver a entrar:** `Muerto = false` y el personaje vuelve a **Idle**.

Zona usada en la prueba del jardín (botón **Fijar zona aquí** en 28,482990, −16,321680): latitud ≈ 28,482765 – 28,483215 · longitud ≈ −16,321936 – −16,321424. En el vídeo, al bajar de 28,482765 de latitud la zona pasa a "FUERA", a los 5 s cae en Death y al volver a entrar se levanta en Idle.

### d) Ataque y salto

- **Ataque:** al tocar la pantalla (`Touchscreen.current.primaryTouch.press.wasPressedThisFrame`) se lanza el trigger `Attack`. Los toques sobre los botones de la interfaz no cuentan.
- **Salto:** se busca un pico de aceleración hacia arriba.
  - Se filtra el acelerómetro con un paso bajo para estimar la gravedad.
  - Se calcula `pico = a · ĝ − |g|`, es decir, la aceleración que sobra en la dirección vertical.
  - Si el pico supera `umbralSalto` (0,8 g, configurable), se lanza el trigger `Jump`.
- Entre dos acciones seguidas hay una espera mínima de 0,8 s para que un mismo golpe no dispare varias.
- Ambas animaciones vuelven solas al estado de movimiento cuando terminan.

![Personaje mirando al norte](capturas/personaje-norte.png)

*El usuario mira hacia el sur (rumbo 188°): el norte queda a su espalda y por eso el personaje mira hacia la cámara.*
![Personaje fuera de zona / Death](capturas/personaje-death.png)

Vídeo de la prueba en el jardín (movimiento, norte, salida de la zona, Death y vuelta a Idle): [`capturas/video1.mp4`](capturas/video1.mp4)

---

## Instalación y permisos

1. Instalar `P08-Sensores.apk` en el móvil, permitiendo orígenes desconocidos.
2. Al abrir la aplicación, aceptar los permisos de **ubicación precisa** (GPS y brújula verdadera) y de **actividad física** (podómetro).
3. Tener la ubicación del móvil activada.

Permisos añadidos al manifiesto (`ConfigurarAndroid.cs`, clase `PermisosManifiesto`): `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION`, `ACTIVITY_RECOGNITION` y `HIGH_SAMPLING_RATE_SENSORS`.

**Active Input Handling = Both:** el enunciado combina el nuevo Input System (sensores y pantalla táctil) con `Input.compass` e `Input.location`, que pertenecen a la API clásica.

## Prueba en el editor (sin móvil)

`PersonajeSensores` tiene la opción **Simular en editor**, con estos controles:

| Tecla | Acción |
|---|---|
| W / A / S / D | inclinar; la inclinación se mantiene |
| X | dejar el móvil plano |
| Q / E | girar sobre uno mismo |
| G | salir o entrar de la zona |
| Espacio | golpe hacia arriba (salto) |
| Clic | toque (ataque) |

## Scripts

| Script | Función |
|---|---|
| `SensoresUI.cs` | ejercicio 1: activa los sensores y los muestra |
| `PersonajeSensores.cs` | ejercicio 2: norte, movimiento, zona GPS, ataque y salto |
| `Localizacion.cs` | arranca y para la brújula y el GPS una sola vez para toda la aplicación |
| `Permisos.cs` | permisos de Android en tiempo de ejecución |
| `UIConstructor.cs` | ayudas para crear la interfaz por código |
| `Editor/Practica/ConfigurarAndroid.cs` | ajustes del proyecto, permisos del manifiesto y compilación de la APK |
| `Editor/Practica/MontarEscenas.cs` | crea las escenas y el Animator, y pasa los materiales a URP |
