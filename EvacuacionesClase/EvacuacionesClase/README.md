# Simulacro de incendio en la FICCT – Segundo Parcial de Programación Gráfica

Simulacro de incendio jugable en primera persona, ambientado en la FICCT y hecho en **Unity 6.7 LTS (6000.7.0f1)** con **URP**.
El jugador tiene que evacuar el edificio, ayudar a otras personas y llegar al **punto de encuentro (patio)** antes de que el fuego y el humo lo impidan.

El proyecto amplía el simulacro de evacuación hecho en clase (scripts del ingeniero en `Assets/Scripts`).

## Ejecutable para Windows

- **Descargar el juego (.zip):** [ver en Google Drive](https://drive.google.com/file/d/1YRARrodXHeYybDHI7XdJLTzw8f2Wyi7b/view?usp=sharing)
- Descomprimir el ZIP y abrir `EvacuacionesClase.exe`. No hace falta tener Unity instalado.

## Video de la partida

- **Video corto (2:54, acelerado, sin cortes):** [`Videos/Simulacro_Partida_Completa-Version rapida.mp4`](../../Videos/Simulacro_Partida_Completa-Version%20rapida.mp4)
- **Video de la partida completa (3:56, menos acelerado):** [ver en Google Drive](https://drive.google.com/file/d/10jaCoVLzqrsWuK19F_ghNMXDFuf8s2Nm/view?usp=sharing)

---

## Cómo abrirlo y jugar

1. Abrir la carpeta `EvacuacionesClase/EvacuacionesClase` con Unity Hub (versión **6000.7.0f1**).
2. Abrir la escena **`Assets/Scenes/Escenario`**.
3. Presionar **Play**.

Si la escena está vacía o se quiere volver a construir todo:

| Menú | Qué hace |
|---|---|
| **FICCT → Generar Facultad** | Construye el edificio de la FICCT (planta baja + 4 pisos), patio, cancha y estacionamiento |
| **FICCT → Configurar Simulacro (personas, fuego, misiones)** | Hornea el NavMesh y crea personas, fuegos, extintores, pulsadores, bocinas, señales y misiones |
| **FICCT → Regenerar Todo (Facultad + Simulacro)** | Hace los dos pasos anteriores seguidos |
| **FICCT → Usar Shader Graph en las señales de salida** | Asigna el material de Shader Graph a las señales de salida |

Después de usar un menú, guardar la escena con **Ctrl + S**.

---

## Controles

| Tecla | Acción |
|---|---|
| **W A S D** / flechas | Caminar |
| **Ratón** | Mirar |
| **Espacio** | Saltar (permite subir encima de mesas y sillas) |
| **C** o **Ctrl izquierdo** | Agacharse (en el humo se pierde vida más lento) |
| **E** | Interactuar: ayudar a una persona, avisar, agarrar extintor u objetos, activar el pulsador, usar el lavamanos |
| **B** | Ayudar a docentes y autoridades (Decano, Vicedecano, docentes) |
| **M** | Agarrar de la mano a una persona para llevarla (otra vez M la suelta) |
| **Clic izquierdo** (mantener) | Usar el extintor |
| **Clic derecho** | Lanzar el objeto que se tiene en la mano (rompe vidrios y despeja escombros) |
| **T** | Desatascarse si se queda trabado entre muebles |
| **R** | Reiniciar el simulacro |

---

## Cómo se juega

1. El jugador empieza en el **Aula 44 (Piso 4)**.
2. A los **30 segundos** se incendia una computadora del **Lab 45**. Los estudiantes que lo ven salen corriendo y uno va a activar el **pulsador de alarma**.
   **Solo un estudiante (una persona o el jugador) puede activar la alarma.**
3. Con la alarma:
   - suenan las **bocinas** (sonido 3D: más fuerte cerca, más bajo lejos o en otro piso);
   - se **cortan las luces normales** y quedan las **luces de emergencia**;
   - las **señales de salida** pasan a parpadear;
   - las personas **evacúan** hacia el patio.
4. El fuego **crece y se propaga**: primero en el Piso 4 y luego baja **un piso cada 4 minutos**. Si alcanza una computadora o impresora, se aviva y se propaga más rápido. A los 4 minutos el humo se vuelve más denso (detalles en la sección **El fuego: cómo se expande**).
5. A los 45 segundos de la alarma ocurre un **derrumbe** que bloquea la salida de emergencia al patio. Las personas **recalculan su ruta**.
6. En la pantalla se muestra siempre **la persona por salvar más cercana** y **el fuego pequeño más cercano**, con su piso, su lugar y la distancia.
7. El simulacro termina al llegar al punto de encuentro (patio), si el jugador muere, o al cumplirse el tiempo límite (20 minutos). Aparece la **pantalla de resultados** con el botón **Reiniciar**.

---

## El fuego: cómo se expande

### Inicio
- A los **30 segundos** se incendia una **computadora del Lab 45 (Piso 4)**. La llama empieza pequeña y crece poco a poco.
- Desde ese momento aparecen **fuegos pequeños en todos los pisos**, uno cada 10 segundos aproximadamente. Estos fuegos **nunca crecen**: siempre se pueden apagar con el extintor y son los de la misión de apagar 3 fuegos.

### Expansión piso por piso
Los fuegos grandes no se pueden apagar.
Cuando un foco grande se expande:
- **crece casi al doble** de tamaño y echa **más humo**.

### Computadoras e impresoras
Si el fuego llega a una **computadora** o una **impresora** (por ejemplo, cuando entra a un laboratorio como el **Lab 46**):
- aparece el aviso *"¡El fuego alcanzó una computadora y se AVIVÓ!"*;
- la computadora queda **quemada** (negra) y ya no se puede agarrar;
- se enciende un **foco nuevo sobre la computadora**;
- ese fuego se **aviva**: crece más, se propaga.

Por eso, en los laboratorios llenos de computadoras, el fuego se extiende mucho más rápido.

### Humo y daño
- Cerca de un fuego, el jugador **pierde vida más rápido de pie que agachado** (C).
- Mojarse la cara en un **lavamanos** limpia la vista del humo y reduce el daño a la mitad durante 40 segundos.
- Las personas también se asfixian si se quedan en el humo. Los heridos que nadie rescata pueden **morir**, y aparecen en la pantalla de resultados como *fallecidos*.

---

## El guardia y los centros internos

En los **centros internos** de la planta baja (**Sistemas**, **Redes** e **Informática**) **no hay bocina**, así que la gente de adentro no escucha la alarma.

- El **guardia** (camisa roja y pantalón negro) está sentado en su puesto, **debajo de la escalera de la planta baja**.
- Cuando suena la alarma dice *"¡Voy a avisar a los centros internos!"* y sale **corriendo** a recorrerlos en este orden:
  1. **C.I. Sistemas**
  2. **C.I. Redes**
  3. **C.I. Informática**
- En la puerta de cada uno grita *"¡Hay un incendio, salgan!"*. El **encargado** del centro interno empieza a gritar *"¡SALGAN TODOS, ES UN INCENDIO!"* y todos los que están adentro evacúan, incluido el estudiante que está con el celular en el sofá de Redes.
- Después de avisar al último centro interno, el guardia también evacúa hacia el patio.
- Si el jugador llega antes que el guardia, también puede avisarles con **E**.

---

## Misiones

| Misión | Cómo cumplirla |
|---|---|
| **Salvar al menos 3 personas** atrapadas o heridas | Encontrarlas, presionar **E** (o **B** con docentes y autoridades) y llevarlas fuera del edificio |
| **Activar el pulsador de alarma** | Presionar **E** en un pulsador rojo de cualquier piso (si un estudiante no lo activó antes) |
| **Apagar al menos 3 fuegos pequeños** | Agarrar un extintor (gabinetes rojos junto a la escalera de cada piso) y apagarlos con clic izquierdo |
| **Llegar al punto de encuentro** | Salir del edificio y llegar al patio |

La pantalla de resultados muestra el **tiempo de evacuación**, las **personas salvadas** y **guiadas**, el **puntaje de rescate**, las **misiones cumplidas**, los **fallecidos** y si el simulacro fue un **ÉXITO** o un **FRACASO**.

### Personas que necesitan ayuda

| Piso | Quién | Dónde |
|---|---|---|
| Piso 1 y Piso 2 | Docentes que piden ayuda (**B**) | Pasillo y descansos de la escalera |
| Piso 2 | Herido | Baño de hombres |
| Piso 2 | Estudiante **desorientado** (se queda quieto hasta que lo guías) | Hall, junto a la escalera |
| Piso 3 | Atrapados que piden ayuda desde la ventana | Aulas 35 y 37 (fuego en la puerta) |
| Piso 3 | **Decano** y **Vicedecano** (**B**) | Sus oficinas |
| Piso 4 | Herido | Auditorio |
| Piso 4 | Auxiliares | Sala de auxiliares y Lab 48 |
| Escalera | Personas que se **caen** al evacuar | Descanso entre tramos (aparecen al azar) |

También hay situaciones donde se puede ayudar:
- 3 estudiantes con **audífonos** en el Lab 42 que no escuchan la alarma (avisarles con **E**);
- un estudiante en **shock** que tapa la puerta del aula 12 (hacerlo reaccionar con **E** o empujándolo);
- estudiantes **aturdidos** en los halls de los pisos 2 y 3;
- estudiantes del aula 24 que **vuelven por su mochila** (agarrar la mochila o llevarlos de la mano con **M**);
- en los **centros internos** no hay bocina: el **guardia** va a avisar a cada encargado, que grita para que todos salgan.

---

## Dónde está implementado cada requerimiento

### 1. Ambiente de la FICCT

| Requerimiento | Dónde |
|---|---|
| Edificio de 4 pisos, aulas, laboratorios, escalera, patio | `Assets/FICCT/Editor/GeneradorFICCT.cs` → `Generar()`, `PlantaBaja()`, `Piso1()`, `Piso2()`, `Piso3()`, `Piso4()`, `PisoAulas()`, `Aula()`, `Laboratorio()`, `EscaleraHall()`, `Exterior()` |
| Patio como punto de encuentro | `GeneradorFICCT.cs` → `Puntos()` (objeto `FICCT/Puntos/PuntoEncuentro`) y `SimulacroFICCT.EnPuntoEncuentro()` |
| Al menos dos salidas, una de emergencia | `Assets/FICCT/Editor/ConfigurarSimulacro.cs` → `Configurar()`: `Salida_Principal`, `Salida_Emergencia_Patio`, `Salida_Galeria` |
| Colisiones coherentes y límites del escenario | Colisionadores en `GeneradorFICCT.cs` (`Caja()`, `Tramo()`), `GeneradorFICCT.Limites()` con `Assets/Scripts/LimiteEscenario.cs`; las personas tienen colisión sólida y el jugador las empuja (`Assets/FICCT/Scripts/EmpujarJugador.cs`) |

### 2. Personas con NavMesh

| Requerimiento | Dónde |
|---|---|
| NavMesh del edificio | `ConfigurarSimulacro.cs` → `HornearNavMesh()` (NavMeshSurface, `Assets/FICCT/NavMesh_FICCT.asset`) |
| Más de 20 personas en distintas aulas y pisos (unas 90) | `ConfigurarSimulacro.cs` → `CrearPersonas()` |
| Actividad antes de la alarma (clases, caminar por pasillos, entrar y salir de aulas, café, kiosco…) | `Assets/FICCT/Scripts/PersonaFICCT.cs` → `Update()` (estado `Rutina`), `SiguientePunto()`; rutas en `ConfigurarSimulacro.Caminante()` |
| Evacuación al sonar la alarma | `PersonaFICCT.cs` → `Alarma()`, `EmpezarEvacuacion()`, `Evacuar()` |
| Distinta velocidad y ruta | `PersonaFICCT.cs` → `EmpezarEvacuacion()` (velocidad al azar, salida preferida) y `CambiarSalida()` |
| Persona desorientada que espera al jugador | `PersonaFICCT.cs` → campo `desorientada`, estado `EsperandoAyuda`; creada en `ConfigurarSimulacro.CrearPersonas()` (`Estudiante_Desorientado_P2`) |
| Guardia que avisa a los centros internos | `PersonaFICCT.cs` → campos `esGuardia` y `rutaGuardia`, estado `AvisandoCI`, `RondaGuardia()`; `SimulacroFICCT.AvisarCentroInterno()` y `PersonaFICCT.GritarEvacuacion()`; creado en `ConfigurarSimulacro.CrearPersonas()` (`Guardia` y `Ruta_Guardia_Centros_Internos`) |
| Otros comportamientos (shock, audífonos, mochila, caídas en la escalera, empujones) | `PersonaFICCT.cs` → `Caer()`, `Desmayarse()`, `Empujar()`, `EmpujarAlDeAdelante()`, `VolverPorMochila()`, `RondaGuardia()`, `GritarEvacuacion()`; `SimulacroFICCT.VigilarGradas()` |

### 3. Misiones extra

| Requerimiento | Dónde |
|---|---|
| Personas atrapadas o heridas que siguen al jugador con E | `PersonaFICCT.cs` → `PuedeInteractuar`, `Interactuar()`, `SeguirAlJugador()`, `Seguir()`; jugador: `Assets/FICCT/Scripts/InteraccionJugador.cs`; creadas en `ConfigurarSimulacro.Rescate()` y `RescateConRol()` |
| Misión del pulsador de alarma | `Assets/FICCT/Scripts/PulsadorAlarma.cs` → `Activar()`; `SimulacroFICCT.ActivarAlarma()` |
| Misión de apagar 3 fuegos | `SimulacroFICCT.FuegoApagado()`; campos `misionPersonas` y `misionFuegos` |
| Pantalla de resultados y reinicio | `Assets/FICCT/Scripts/SimulacroFICCT.cs` → `Terminar()`, `Reiniciar()` |

### 4. Nuevas implementaciones

| Requerimiento | Dónde |
|---|---|
| **4.1 Extintor** con raycast y partículas; los pequeños se apagan y los grandes no | `Assets/FICCT/Scripts/Extintor.cs` → `Recoger()`, `Update()` (`Physics.SphereCastAll` + partículas de espuma); `Assets/FICCT/Scripts/FuegoFICCT.cs` → `Extinguir()` (campo `pequeno`) |
| **4.2 Propagación del fuego y del humo** con corrutinas | `FuegoFICCT.cs` → corrutinas `Crecer()`, `Expandirse()`, `CrecerMas()` y método `Propagar()` / `NuevoFoco()`; `SimulacroFICCT.cs` → corrutinas `Secuencia()`, `Propagar()`, `EncenderLuego()`, `HumoMasDenso()`, `HumoPersonas()` |
| Fuego que baja un piso cada 4 minutos | `FuegoFICCT.LlegaAlPiso()` y `FuegoFICCT.Piso()`; campo `minutosPorPiso` en `SimulacroFICCT.cs` |
| Fuego que se aviva con computadoras e impresoras | `FuegoFICCT.cs` → `RevisarCombustibles()` (busca objetos `Computadora` e `Impresora`), `Quemar()`, campo `Avivado` |
| Humo: más daño de pie que agachado | `FuegoFICCT.Update()` (`danoHumoDePie` / `danoHumoAgachado`); agacharse en `Assets/Scripts/ControladorPrimeraPersona.cs` → `Agacharse()` |
| **4.3 Ruta bloqueada** con NavMeshObstacle (carve) y personas que recalculan | `Assets/FICCT/Scripts/RutaBloqueada.cs` → `Activar()`; creada en `ConfigurarSimulacro.CrearFuegos()` (`Derrumbe_Pasillo_Salida_Emergencia`); `SimulacroFICCT.DerrumbeLuego()` y `PersonaFICCT.Recalcular()` |
| **4.4 Señales con Shader Graph** (normal / emergencia / bloqueada) | Shader Graph: `Assets/FICCT/Shaders/SenalSalida.shadergraph` (propiedades `_Estado`, `_ColorNormal`, `_ColorEmergencia`, `_ColorBloqueada`, `_Velocidad`); script `Assets/FICCT/Scripts/SenalSalida.cs`; asignación en `ConfigurarSimulacro.UsarShaderGraphEnSenales()` |
| **4.4 Luces normales cortadas y luces de emergencia** | `SimulacroFICCT.ActivarAlarma()` (apaga las luces `Luz_Normal` y enciende `lucesEmergencia`); `Assets/FICCT/Scripts/LuzEmergencia.cs`; creadas en `ConfigurarSimulacro.CrearLucesEmergencia()` |

### Extras

| Extra | Dónde |
|---|---|
| Bocinas con sonido 3D | `Assets/FICCT/Scripts/Bocina.cs`, `ConfigurarSimulacro.CrearBocinas()` |
| Sonido del fuego, del extintor y del vidrio roto | `FuegoFICCT.SonarFuego()`, `Assets/FICCT/Scripts/SonidosFICCT.cs` |
| Agarrar y lanzar objetos (sillas, computadoras, libros, mochilas, basureros…) | `Assets/FICCT/Scripts/Agarrable.cs`, `Assets/FICCT/Scripts/Proyectil.cs` |
| Despejar escombros lanzando objetos | `Assets/FICCT/Scripts/EscombrosBloqueo.cs` |
| Lavamanos: mojarse la cara para ver mejor y resistir el humo | `Assets/FICCT/Scripts/Lavamanos.cs`, `SimulacroFICCT.MojarCara()` |
| Guía en pantalla (persona y fuego más cercanos) | `SimulacroFICCT.Guia()` |

---

## Ajustes rápidos

Se cambian en el **Inspector** del objeto **Simulacro** (componente *Simulacro FICCT*):

| Campo | Valor por defecto |
|---|---|
| Segundos Hasta Incendio | 30 |
| Segundos Hasta Alarma Automatica | 70 |
| Segundos Hasta Derrumbe | 45 |
| Tiempo Limite | 1200 (20 min) |
| Mision Personas | 3 |
| Mision Fuegos | 3 |
| Minutos Por Piso | 4 |

---

## Historial del desarrollo

El repositorio de GitHub se creó el 10/12/2026, y el proyecto completo se subió el 13/12/2026, incluyendo lo que se aumento en el examen:

| Fecha | Avance |
|---|---|
| 07/11/2026 | Se crea el proyecto en clase: escena `Escenario`, carpetas de materiales, prefabs y scripts |
| 14/11/2026 | Prefabs base del ingeniero (paredes, pisos, marcadores de salida y alarma) y `LimiteEscenario` |
| 27–28/11/2026 | Sonidos de alarma y fuego, prefab del fuego y `GestorEmergencia` |
| 04–05/12/2026 | Scripts de emergencia de la clase (`Fuego`, `HumoAmbiente`, `LucesAlarma`, `PersonaEvacuando`), NavMesh y prefab de persona |
| 10/12/2026 | Llega el enunciado del Segundo Parcial y se crea el repositorio en GitHub |
| 11/12/2026 | Generador del edificio de la FICCT (`GeneradorFICCT`): 4 pisos, aulas, laboratorios, patio, estacionamiento y materiales, partículas de fuego, humo, espuma y agua, y el **Shader Graph** de las señales de salida|
| 12/12/2026 | Personas del simulacro (estudiantes, docentes, decano, vicedecano, auxiliares)|
| 13/12/2026 | Se sube el ejecutable y videos |

Commits del repositorio (13/12/2026):

| Hora | Commit |
|---|---|
| 19:46 | README actualizado |
| 20:09 | Video de la partida y links del video completo y del ejecutable en el README |
| 20:19 – 20:27 | Ejecutable para Windows, subido por partes (librerías, datos del juego, runtime Mono, UnityPlayer y `.exe`) |

## Estructura del proyecto

```
Assets/
├── FICCT/
│   ├── Editor/
│   │   ├── GeneradorFICCT.cs        Construye el edificio
│   │   └── ConfigurarSimulacro.cs   Arma el simulacro (personas, fuego, misiones)
│   ├── Scripts/                     Lógica del simulacro en tiempo de juego
│   ├── Shaders/SenalSalida.shadergraph
│   └── NavMesh_FICCT.asset
├── Scripts/                         Scripts base del simulacro de clase (ingeniero)
├── Audio/                           Sonidos (Fuego.wav, Alarma.wav)
└── Scenes/Escenario.unity           Escena principal
```
