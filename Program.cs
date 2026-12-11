using System.Numerics;
using Raylib_cs;
using static EvacuacionCampus.Matematicas2D;

namespace EvacuacionCampus;

// Visualizador del Problema 5: Movilidad y evacuación en campus.
// Estructura basada en LaboratorioSistemasVivos: entrada -> actualización -> dibujo.
// Lee datos locales (mock JSON); no hace consultas HTTP.
internal static class Program
{
    // ---------- Mundo y pantalla ----------
    private const int AnchoVentana = 1340, AltoVentana = 800;
    private const float PxPorUnidad = 34;
    private const float AnchoMundo = 26, AltoMundo = 16;
    private static readonly Vector2 OrigenPantalla = new(50, 735);
    private const int PanelX = 965;

    // Triángulo local de la persona: apunta hacia +x. Nunca se sobrescribe.
    private static readonly Vector2[] GeometriaOriginal = { new(1, 0), new(-1, 1), new(-1, -1) };
    private const float TamanoAgente = 0.42f;
    private const float Velocidad = 1.5f;   // unidades por segundo
    private const int Muestras = 40;        // puntos por curva de Bézier

    // ---------- Estado ----------
    private static string caso = "libre";
    private static Peticion peticion = new();
    private static List<Agente> agentes = new();
    private static string mensaje = "";
    private static bool errorDatos;
    private static float tiempo;            // segundos de animación
    private static Texture2D texturaEscombro;
    private static bool hayTexturaEscombro;

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--probar")) return Pruebas.Ejecutar();

        CargarCaso("libre");
        Raylib.InitWindow(AnchoVentana, AltoVentana, "Evacuacion en campus");
        Raylib.SetTargetFPS(60);
        CargarTexturas();
        while (!Raylib.WindowShouldClose())
        {
            // 1. Entrada
            if (Raylib.IsKeyPressed(KeyboardKey.One)) CargarCaso("libre");
            if (Raylib.IsKeyPressed(KeyboardKey.Two)) CargarCaso("obstaculo");
            if (Raylib.IsKeyPressed(KeyboardKey.J)) CargarCaso(caso);
            if (Raylib.IsKeyPressed(KeyboardKey.R)) tiempo = 0;

            // 2. Actualización
            tiempo += Raylib.GetFrameTime();

            // 3. Dibujo (de atrás hacia adelante)
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.RayWhite);
            DibujarCampus();
            DibujarObstaculos();
            DibujarZonas();
            DibujarCuadricula();
            DibujarRutas();
            DibujarPersonas();
            DibujarEncabezado();
            DibujarPanel();
            Raylib.EndDrawing();
        }
        if (hayTexturaEscombro) Raylib.UnloadTexture(texturaEscombro);
        Raylib.CloseWindow();
        return 0;
    }

    private static Vector2 MundoAPantalla(Vector2 p) => new(
        OrigenPantalla.X + PxPorUnidad * p.X,
        OrigenPantalla.Y - PxPorUnidad * p.Y
    );

    // ---------- Datos ----------

    private static void CargarCaso(string nuevoCaso)
    {
        try
        {
            (Peticion p, Respuesta r) = DatosLocales.Cargar(nuevoCaso);
            peticion = p;
            caso = nuevoCaso;
            agentes = p.Personas.Select(persona =>
            {
                Asignacion? a = r.Resultado.Asignaciones.FirstOrDefault(x => x.PersonaId == persona.Id);
                return new Agente(persona, a);
            }).ToList();
            tiempo = 0;
            errorDatos = false;
            mensaje = $"Mock local '{nuevoCaso}' cargado. J vuelve a leer los archivos.";
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or InvalidDataException)
        {
            // Se conserva la escena anterior: un archivo inválido no se presenta como resultado.
            errorDatos = true;
            mensaje = $"Error en '{nuevoCaso}': {ex.Message} Se conserva la escena anterior.";
        }
    }

    // La imagen se carga después de abrir la ventana (Raylib necesita el contexto gráfico).
    private static void CargarTexturas()
    {
        string ruta = Path.Combine(AppContext.BaseDirectory, "recursos", "escombro.png");
        if (!File.Exists(ruta)) return;
        texturaEscombro = Raylib.LoadTexture(ruta);
        hayTexturaEscombro = texturaEscombro.Id != 0;
    }

    // ---------- Escenario ----------

    // Pasto y caminos de concreto (solo visuales: en una emergencia se cruza el pasto).
    private static void DibujarCampus()
    {
        Vector2 esquina = MundoAPantalla(new Vector2(0, AltoMundo));
        Raylib.DrawRectangleV(esquina, new Vector2(AnchoMundo, AltoMundo) * PxPorUnidad,
            new Color((byte)236, (byte)242, (byte)232, (byte)255));

        foreach (Camino c in peticion.Caminos)
        {
            Vector2 sup = MundoAPantalla(new Vector2(c.X, c.Y + c.Alto));
            Raylib.DrawRectangleV(sup, new Vector2(c.Ancho, c.Alto) * PxPorUnidad,
                new Color((byte)200, (byte)208, (byte)220, (byte)255));
        }
    }

    // Biblioteca (rectángulo blanco con muro negro y puertas) y escombro (imagen).
    private static void DibujarObstaculos()
    {
        foreach (Obstaculo o in peticion.Obstaculos)
        {
            Vector2 sup = MundoAPantalla(new Vector2(o.X, o.Y + o.Alto));
            var rect = new Rectangle(sup.X, sup.Y, o.Ancho * PxPorUnidad, o.Alto * PxPorUnidad);

            if (o.Tipo == "escombro")
            {
                if (hayTexturaEscombro)
                    Raylib.DrawTexturePro(texturaEscombro,
                        new Rectangle(0, 0, texturaEscombro.Width, texturaEscombro.Height),
                        rect, Vector2.Zero, 0f, Color.White);
                else
                    Raylib.DrawRectangleRec(rect, Color.Gray);
                continue;
            }

            Raylib.DrawRectangleRec(rect, Color.White);
            Raylib.DrawRectangleLinesEx(rect, 6, Color.Black);
            int ancho = Raylib.MeasureText(o.Nombre, 18);
            Raylib.DrawText(o.Nombre, (int)(rect.X + rect.Width / 2 - ancho / 2f), (int)(rect.Y + rect.Height + 8), 18, Color.Black);

            // Puerta: un rectángulo blanco que abre el muro (1 unidad de ancho, como los caminos).
            foreach (Puerta puerta in o.Puertas)
            {
                Vector2 pp = MundoAPantalla(new Vector2(puerta.X, puerta.Y));
                bool horizontal = MathF.Abs(puerta.Y - o.Y) < 0.01f || MathF.Abs(puerta.Y - (o.Y + o.Alto)) < 0.01f;
                Vector2 tam = horizontal ? new Vector2(PxPorUnidad, 14) : new Vector2(14, PxPorUnidad);
                Raylib.DrawRectangleV(pp - tam / 2, tam, Color.White);
            }
        }
    }

    // Zonas de evacuación: círculo verde al 50 %; el radio depende de la capacidad (escala).
    private static void DibujarZonas()
    {
        int capMax = peticion.Salidas.Max(s => s.Capacidad);
        foreach (Salida s in peticion.Salidas)
        {
            float radio = 1.5f * FactorVisual(s.Capacidad, capMax) * PxPorUnidad;
            Raylib.DrawCircleV(MundoAPantalla(new Vector2(s.X, s.Y)), radio, Raylib.ColorAlpha(Color.Lime, 0.5f));
        }
    }

    // Cuadrícula encima del escenario y debajo de rutas y personas.
    private static void DibujarCuadricula()
    {
        Color linea = Raylib.ColorAlpha(Color.DarkGray, 0.45f);
        for (int x = 0; x <= AnchoMundo; x++)
        {
            Vector2 a = MundoAPantalla(new Vector2(x, 0)), b = MundoAPantalla(new Vector2(x, AltoMundo));
            Raylib.DrawLineV(a, b, linea);
            if (x % 2 == 0) Raylib.DrawText(x.ToString(), (int)a.X - 5, (int)a.Y + 6, 13, Color.Gray);
        }
        for (int y = 0; y <= AltoMundo; y++)
        {
            Vector2 a = MundoAPantalla(new Vector2(0, y)), b = MundoAPantalla(new Vector2(AnchoMundo, y));
            Raylib.DrawLineV(a, b, linea);
            if (y % 2 == 0) Raylib.DrawText(y.ToString(), (int)a.X - 24, (int)a.Y - 6, 13, Color.Gray);
        }
        Vector2 esquina = MundoAPantalla(new Vector2(0, AltoMundo));
        Raylib.DrawRectangleLinesEx(new Rectangle(esquina.X, esquina.Y, AnchoMundo * PxPorUnidad,
            AltoMundo * PxPorUnidad), 3, Color.Black);
    }

    // ---------- Rutas y personas ----------

    // Cada ruta: tramos de Bézier dibujados con Muestras segmentos rectos.
    private static void DibujarRutas()
    {
        foreach (Agente a in agentes.Where(a => a.TieneRuta))
            foreach (Vector2[] p in a.Tramos)
            {
                Vector2 anterior = p[0];
                for (int i = 1; i < Muestras; i++)
                {
                    Vector2 actual = EvaluarBezier(p[0], p[1], p[2], p[3], i / (float)(Muestras - 1));
                    Raylib.DrawLineEx(MundoAPantalla(anterior), MundoAPantalla(actual), 2f, Color.Red);
                    anterior = actual;
                }
            }
    }

    // Cada cuadro parte de GeometriaOriginal con el modelo M = T R S.
    private static void DibujarPersonas()
    {
        foreach (Agente a in agentes)
        {
            float t = a.Progreso(tiempo, Velocidad);
            float[,] modelo = ModeloTRS(a.Posicion(t), a.AnguloGrados(t), TamanoAgente);
            Vector2 v0 = MundoAPantalla(AplicarPunto(modelo, GeometriaOriginal[0]));
            Vector2 v1 = MundoAPantalla(AplicarPunto(modelo, GeometriaOriginal[1]));
            Vector2 v2 = MundoAPantalla(AplicarPunto(modelo, GeometriaOriginal[2]));

            // Raylib rellena en sentido antihorario; con el eje y invertido se corrige el orden.
            float cruz = (v1.X - v0.X) * (v2.Y - v0.Y) - (v1.Y - v0.Y) * (v2.X - v0.X);
            Color color = a.TieneRuta ? Color.Blue : Color.Orange;
            if (cruz < 0) Raylib.DrawTriangle(v0, v1, v2, color);
            else Raylib.DrawTriangle(v0, v2, v1, color);
            Raylib.DrawLineV(v0, v1, Color.Black);
            Raylib.DrawLineV(v1, v2, Color.Black);
            Raylib.DrawLineV(v2, v0, Color.Black);
        }
    }

    // ---------- Interfaz ----------

    private static void DibujarEncabezado()
    {
        Raylib.DrawText("Movilidad y evacuacion en campus", 50, 20, 30, Color.DarkBlue);
        string nombreCaso = caso == "libre" ? "Caso 1: espacio libre con capacidad" : "Caso 2: puerta norte bloqueada por escombro";
        Raylib.DrawText(nombreCaso, 50, 60, 20, Color.DarkGray);
        Raylib.DrawText("1/2: caso   R: reiniciar   J: recargar JSON   ESC: salir", 50, 92, 17, Color.Gray);
        Raylib.DrawText(mensaje, 50, AltoVentana - 28, 16, errorDatos ? Color.Red : Color.DarkGray);
    }

    // Panel: solo lo que pasa en pantalla (rutas, velocidad, tiempo y simbología).
    private static void DibujarPanel()
    {
        Raylib.DrawRectangle(PanelX, 20, AnchoVentana - PanelX - 20, AltoVentana - 60, Raylib.ColorAlpha(Color.LightGray, 0.35f));
        int x = PanelX + 15, y = 35;
        void Linea(string texto, Color color, int tam = 17) { Raylib.DrawText(texto, x, y, tam, color); y += tam + 8; }

        var conRuta = agentes.Where(a => a.TieneRuta).ToList();
        int llegaron = conRuta.Count(a => a.Progreso(tiempo, Velocidad) >= 1f);
        int sinRuta = agentes.Count - conRuta.Count;

        Linea("Rutas", Color.DarkBlue, 22);
        Linea($"Personas con ruta: {conRuta.Count}", Color.Black);
        Linea($"En camino: {conRuta.Count - llegaron}", Color.Black);
        Linea($"Llegaron a su zona: {llegaron}", Color.Black);
        if (sinRuta > 0) Linea($"Sin ruta: {sinRuta}", Color.Orange);
        foreach (Salida s in peticion.Salidas)
            Linea($"  Zona {s.Nombre}: {conRuta.Count(a => a.Asignacion!.SalidaId == s.Id)} personas", Color.DarkGray, 16);
        y += 10;

        Linea("Animacion", Color.DarkBlue, 22);
        Linea($"Velocidad: {Velocidad:0.0} u/s", Color.Black);
        Linea($"Tiempo: {tiempo:0.0} s", Color.Black);
        y += 10;

        Linea("Simbologia", Color.DarkBlue, 22);
        Leyenda(ref y, x, Color.Blue, "Persona");
        if (sinRuta > 0) Leyenda(ref y, x, Color.Orange, "Persona sin ruta");
        Leyenda(ref y, x, Color.Red, "Ruta de evacuacion");
        Leyenda(ref y, x, Raylib.ColorAlpha(Color.Lime, 0.5f), "Zona de evacuacion");
        if (peticion.Obstaculos.Any(o => o.Tipo == "escombro"))
            Leyenda(ref y, x, Color.Gray, "Escombro (bloquea la puerta)");
        Raylib.DrawText("Tamano de la zona = capacidad", x, y + 4, 15, Color.DarkGray);
    }

    private static void Leyenda(ref int y, int x, Color color, string texto)
    {
        Raylib.DrawRectangle(x, y + 2, 14, 14, color);
        Raylib.DrawText(texto, x + 22, y, 16, Color.Black);
        y += 24;
    }
}
