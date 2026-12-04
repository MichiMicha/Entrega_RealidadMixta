# Garden's Race

Juego de conducción en Unity donde se maneja un carro por un circuito y se atrapan todas las frutas lo más rápido posible.

# Contenido

1. Cómo se juega
2. Controles
3. Requisitos y cómo abrirlo
4. Estructura del proyecto
5. Modelo de simulación

# Cómo se juega

1. En `1_Inicio` se elige **Jugar** (la canasta) o **Salir** (la manzana).
2. En `2_Tutorial` se aprende a manejar y a recoger frutas. Al atrapar todas, pasa solo a `3_Juego`.
3. En `3_Juego` el jugador empieza **a pie**. Se acerca al carro y pulsa **E** ("Conducir") para subirse; con E de nuevo se baja por el lado izquierdo.
4. El **cronómetro arranca al subirse al carro** y se detiene en pausa.
5. El carro detecta las frutas que toca. Un `LevelManager` cuenta cuántas hay y cuántas se recogieron.
6. Al atrapar todas, el cronómetro termina, el tiempo se guarda en el ranking (`ranking.json`, dentro de `Application.persistentDataPath`) y, a los 2 segundos, se carga `4_Final`.



`1_Inicio`  Menú principal 
`2_Tutorial` Tutorial (siguiente: `3_Juego`) 
`3_Juego`Partida con cronómetro (siguiente: `4_Final`) 
`4_Final` Pantalla de resultado y ranking

## Controles


Acelerar | `W` o `↑` | Gatillo derecho |
Frenar / reversa | `S` o `↓` | Gatillo izquierdo |
Girar | `A` / `D` o `←` / `→` | Stick izquierdo |
Subir y bajar del carro | `E` | `Y` / triángulo |
Cambiar de vista | `2` | Cruceta derecha |
Reiniciar | `R` | Select |
Pausa | `Esc` | Start |

`PlayerController` lee la entrada y llama a `Drive(acelerador, freno, timón)` del vehículo: acelerador de 0 a 1, freno de 0 a 1 y timón de −1 a 1. Con el carro casi parado, `S` da **reversa** (4 m/s², hasta 5 m/s). `InputScheme` detecta cuál dispositivo se usó por última vez para mostrar las ayudas correctas en pantalla.

# Requisitos y cómo abrirlo

- **Unity:** `6000.3.23f1`
- **Render pipeline:** URP (perfiles `PC_RPAsset` y `Mobile_RPAsset` en `Assets/Settings/`).
- **Entrada:** paquete *Input System* de Unity (`Assets/InputSystem_Actions.inputactions`).
- **Texto:** TextMesh Pro.

Pasos:

1. Clonar o descomprimir el proyecto.
2. Abrirlo desde Unity Hub con la versión indicada arriba.
3. Abrir `Assets/Scenes/1_Inicio.unity` y pulsar *Play* (o compilar desde *File → Build Settings*).

## Estructura del proyecto

```
Assets/
├── Scenes/              Escenas del juego (Inicio, Tutorial, Juego, Final)
├── Scripts/
│   ├── Player/          PlayerController, Pawn, VehiclePawn, FirstPersonPawn
│   ├── Simulation/      Simulate, ISimulable y ejemplos (Particle, ParticleWorld)
│   ├── Input/           InputScheme, ControlText
│   ├── Interaction/     IInteractable, InteractableButton
│   ├── UI/              HUD, VehicleHUD, MainMenu, PauseMenu, sliders y ayudas
│   ├── Arduino/         ArduinoController, ArduinoSerial (no se usa)
│   └── (raíz)           Fruit, GameTimer, LevelManager, ScoreBoard, ScoreBoardUI,
│                        SceneLoader, RecorridoMenu, TutorialSteps
├── Prefabs/             Player, HUD, Canvas, menús y carros (carpeta carros/)
├── Modelos/             Carros, frutas y rampa
├── Interfaz/            Botones, menú, velocímetro y pantalla de victoria
├── Music/               Música de menú, juego y victoria
├── Settings/            Configuración de URP
├── Arduino/             Sketch del volante (no se usa)
└── (paquetes de terceros)  BEDRILL, FastMesh, SimpleNaturePack, LowPolyCityFree, TextMesh Pro
```

Scripts principales:

| Script | Qué hace |
|---|---|
| `Simulate` | Llama a `Simulate(h)` de cada objeto simulable dentro de `FixedUpdate` y fija `Time.fixedDeltaTime = h` |
| `VehiclePawn` | El carro: aceleración, aire, llantas, derrape, choques, cabina y recolección de frutas |
| `PlayerController` | Convierte la entrada del jugador en órdenes al personaje o al vehículo |
| `Fruit`, `LevelManager` | Frutas y conteo; al completar, cambia de escena |
| `GameTimer`, `ScoreBoard` | Cronómetro y ranking guardado en `ranking.json` |
| `HUD`, `VehicleHUD` | Velocímetro, cronómetro y rumbo en pantalla |

### Orden de `Simulate(h)` dentro del vehículo

Cada **h = 0,02 s** (50 veces por segundo), siempre en este orden:

1. **Suelo** (`ProbeGround`): un rayo por llanta da el contacto y la compresión de los resortes.
2. **Pedales:** acelerador y timón se suavizan.
3. **Fuerzas** (`ComputeClassicForces`): peso y suspensión, aire, motor o freno, rodadura y llantas.
4. **Integración:** `v += a·h`, `x += v·h`; el rumbo avanza con `ψ += r·h` solo si el carro toca el suelo.
5. **Choques** (`CollideWithScene`): se corrige la velocidad al tocar paredes.
6. **Cabina y chasis** (`IntegrateAttitude`, `CabinInput`): cabeceo, balanceo y rebote de la cabina.
7. **Frutas** (`CollectFruits`): se detectan las frutas que toca la caja del carro y se guarda la pose para dibujar.
