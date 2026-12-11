# Movilidad y evacuación en campus · Sistemas Vivos (Problema 5)

Visualizador en C# (.NET 8 + Raylib-cs 8.0.0) basado en la estructura de **LaboratorioSistemasVivos**. Personas dentro de la biblioteca salen por sus puertas y se desplazan hacia tres zonas de evacuación con distinta capacidad, considerando la congestión. Trabaja con **datos locales (mock JSON)** compatibles con el contrato acordado con primero; no hace consultas HTTP.

## Ejecución

Abre esta carpeta en VS Code. En la terminal:

```powershell
dotnet restore
dotnet build
dotnet run
```

Pruebas numéricas y de contrato, sin abrir la ventana:

```powershell
dotnet run -- --probar
```

## Controles

| Tecla | Acción |
|---|---|
| 1 / 2 | Caso 1: espacio libre con capacidad / Caso 2: puerta norte bloqueada por escombro |
| R | Reinicia la animación (t = 0) |
| J | Vuelve a leer los archivos JSON del caso actual |
| ESC | Salir |

La velocidad (1.5 u/s) y las muestras por curva (40) son constantes en `Program.cs`. El panel lateral muestra solo lo que pasa en pantalla: rutas (con ruta, en camino, llegaron, personas por zona), velocidad, tiempo y la simbología de lo que se ve.

## Organización

- `Matematicas2D.cs`: traslación, escala, rotación, composición TRS, pivote (probado en Pruebas.cs), factor visual y Bézier (De Casteljau).
- `Contrato.cs`: modelos del JSON (snake_case) y validación de lo esencial: personas y salidas, capacidad ≥ 0, ids existentes y rutas de 3k + 1 puntos.
- `Agente.cs`: estado visual de cada persona: curva de su ruta, progreso y orientación.
- `Program.cs`: entrada, actualización y dibujo (campus, obstáculos, salidas, rutas, agentes y panel).
- `Pruebas.cs`: comprobaciones numéricas y de los mocks sin framework externo.
- `datos/`: `request-libre.json`, `response-libre.json`, `request-obstaculo.json`, `response-obstaculo.json`.
- `recursos/escombro.png`: imagen del escombro (fondo transparente).
- `docs/bitacora.md`: registro de pruebas y errores.

## Coordenadas

El campus mide 26 × 16 unidades. La biblioteca ocupa x 8 a 17.5, y 1.5 a 6, con puertas Norte (12.75, 6), Oeste (8, 3.75) y Este (17.5, 3.75). Zonas: Izquierda (2, 6.5), Centro (12.5, 11.5) y Derecha (23.5, 7). El mundo usa x a la derecha e y hacia arriba; la conversión a pantalla usa origen (50, 735) y 34 píxeles por unidad, invirtiendo y. Todas las posiciones (personas, salidas, obstáculos y rutas) usan el mismo sistema de coordenadas.

## Contrato (resumen)

**Request** (`request-*.json`): `escenario`, `personas[] {id, x, y}`, `salidas[] {id, nombre, x, y, capacidad}`, `obstaculos[] {id, nombre, tipo, x, y, ancho, alto, puertas[] {id, nombre, x, y, bloqueada}}` (tipo `edificio` o `escombro`), `caminos[] {x, y, ancho, alto}` (solo visual). El JSON puede traer más campos (`rutas`, `restricciones`); el visualizador los ignora.

**Response** (`response-*.json`): `resultado.asignaciones[] {persona_id, salida_id, puerta_id, ruta_asignada[] {x, y}, distancia, estado}`. El visualizador usa solo las asignaciones; `validaciones` y los conteos de la API se ignoran.

Estados: `asignada` (tiene ruta y se dibuja en azul); cualquier otro estado (por ejemplo `pendiente`) se queda en su lugar en naranja.

Si un archivo no cumple el contrato (ids que no existen, capacidad negativa, ruta con menos de 2 puntos, números inválidos), se muestra el error en rojo y **se conserva la escena anterior**: un dato inválido nunca se presenta como resultado. En la API real, ese caso corresponde a un status **400 Bad Request**.

## Mapeo visual

| Dato y origen | Unidad o rango | Variable gráfica | Regla |
|---|---|---|---|
| `personas[].x, y` (request) | Unidades del campus | Posición del agente | **T**: inicio de la curva (P0) |
| `ruta_asignada` (response) | 7 puntos (x, y) | Trayectoria | Dos tramos de **Bézier** cúbica: persona → puerta (P0–P3) y puerta → zona (P3–P6). En general, 3k + 1 puntos forman k tramos |
| Tangente de la ruta | Ángulo −180° a 180° | Orientación del triángulo | **R**: `Atan2(dy, dx)` sobre la curva |
| `salidas[].capacidad` (request) | Entero ≥ 0 | Radio de la zona de evacuación | **S**: `0.6 + 0.8 · Clamp(capacidad / capacidadMaxima, 0, 1)` |
| `distancia` (response) | Unidades | Duración de la animación | `tiempo = distancia / velocidad` |
| `estado` (response) | asignada u otro | Color de la persona | Azul con ruta, naranja sin ruta. Las rutas se dibujan en rojo |

Cada agente se dibuja en cada cuadro desde `GeometriaOriginal` con el modelo **M = T R S** (primero escala, luego orienta y al final coloca). Nunca se transforma un vértice ya transformado.

## Casos de prueba

| Caso | Datos | Qué se espera |
|---|---|---|
| 1. Espacio libre con capacidad | Zonas con capacidad 6, 5, 6 para 12 personas | Las 12 salen por las puertas Norte, Oeste y Este y llegan a su zona |
| 2. Salida saturada u obstáculo | Escombro sobre la puerta Norte (`bloqueada: true`) | Nadie sale por el centro: las 12 personas se desvían a las puertas Oeste y Este y llegan a las zonas de los extremos (6 y 6) |
| Contrato inválido | Capacidad negativa o id inexistente | Error en pantalla, escena anterior conservada (en la API: 400) |

Los archivos contienen valores elegidos para el proyecto. No son resultados de una simulación de evacuación real.
