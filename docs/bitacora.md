# Bitácora del proyecto final: Movilidad y evacuación en campus

## Sesión

- Proyecto: Problema 5, Movilidad y evacuación en campus
- Commit o rama:
- Datos del mock utilizados: `request-libre.json` / `response-libre.json` y `request-obstaculo.json` / `response-obstaculo.json`

## Pruebas

| Caso y parámetros | Predicción antes de ejecutar | Resultado observado | Explicación o corrección |
|---|---|---|---|
| Caso 1 (tecla 1), velocidad 1.5 | Las 12 personas salen por una puerta y llegan a una zona | | |
| Caso 2 (tecla 2) | Escombro en la puerta Norte; las 12 personas salen por Oeste y Este hacia las zonas de los extremos | | |
| R a mitad de la animación | Todas las personas vuelven a la biblioteca | | |
| J con un JSON inválido | Mensaje rojo y se conserva la escena anterior | | |
| `dotnet run -- --probar` | Errores: 0 | | |

## Error documentado

1. Intento:
2. Evidencia:
3. Causa:
4. Corrección:
5. Explicación:

## Datos del proyecto final

| Campo y origen | Unidad o rango | Variable gráfica | Regla de mapeo |
|---|---|---|---|
| `personas[].x, y` (request) | Unidades del campus | Posición | T: inicio de la curva |
| `ruta_asignada` (response) | 7 puntos (x, y) | Trayectoria y orientación | Dos tramos de Bézier (persona → puerta → zona); R con Atan2 de la tangente |
| `salidas[].capacidad` (request) | Entero ≥ 0 | Radio de la zona | S: 0.6 + 0.8 · Clamp(capacidad / máxima, 0, 1) |
| `estado` (response) | asignada u otro | Color de la persona | Azul con ruta, naranja sin ruta |
| `distancia` (response) | Unidades | Duración | tiempo = distancia / velocidad |
