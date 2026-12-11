using System.Numerics;
using static EvacuacionCampus.Matematicas2D;

namespace EvacuacionCampus;

// Comprobaciones sin abrir la ventana: dotnet run -- --probar
internal static class Pruebas
{
    public static int Ejecutar()
    {
        int errores = 0;
        void Comprobar(string nombre, bool ok, string detalle = "")
        {
            Console.WriteLine($"{(ok ? "OK   " : "ERROR")} {nombre} {detalle}");
            if (!ok) errores++;
        }
        void Igual(string nombre, Vector2 obtenido, Vector2 esperado) =>
            Comprobar(nombre, Vector2.Distance(obtenido, esperado) < 0.001f, $"{obtenido}, esperado {esperado}");

        // Composición (práctica 4): el orden importa.
        var t = Traslacion(4, 1); var r = Rotacion(90); var s = Escala(2, 1);
        Igual("TRS", AplicarPunto(Multiplicar(t, Multiplicar(r, s)), new(1, 0)), new(4, 3));
        Igual("RTS", AplicarPunto(Multiplicar(r, Multiplicar(t, s)), new(1, 0)), new(-1, 6));
        Igual("TSR", AplicarPunto(Multiplicar(t, Multiplicar(s, r)), new(1, 0)), new(4, 2));
        Igual("ModeloTRS de la persona", AplicarPunto(ModeloTRS(new(4, 1), 90, 2), new(1, 0)), new(4, 3));

        // Pivote: el centro no se mueve.
        var pivote = RotarEnPivote(new(2, 2), 90);
        Igual("Punto alrededor del pivote", AplicarPunto(pivote, new(3, 2)), new(2, 3));
        Igual("Pivote fijo", AplicarPunto(pivote, new(2, 2)), new(2, 2));

        // Bézier: empieza en P0, termina en P3.
        Vector2 p0 = new(1, 1), p1 = new(2, 5), p2 = new(6, 5), p3 = new(7, 1);
        Igual("Bezier t=0 es P0", EvaluarBezier(p0, p1, p2, p3, 0), p0);
        Igual("Bezier t=0.5", EvaluarBezier(p0, p1, p2, p3, 0.5f), new(4, 4));
        Igual("Bezier t=1 es P3", EvaluarBezier(p0, p1, p2, p3, 1), p3);

        // Ruta de 7 puntos: dos tramos unidos en la puerta.
        var tramos = Agente.ConstruirTramos(new() { new(0, 0), new(1, 0), new(2, 0), new(3, 0), new(3, 1), new(3, 2), new(3, 3) });
        Comprobar("Ruta de 7 puntos forma 2 tramos", tramos.Count == 2);
        Igual("El tramo 2 empieza en la puerta", tramos[1][0], tramos[0][3]);

        // Los dos mocks.
        foreach (string caso in new[] { "libre", "obstaculo" })
        {
            try
            {
                (Peticion pet, Respuesta resp) = DatosLocales.Cargar(caso);
                var asignadas = resp.Resultado.Asignaciones.Where(a => a.Estado == "asignada").ToList();
                Comprobar($"Mock '{caso}' valido", true, $"({pet.Personas.Count} personas, {asignadas.Count} con ruta)");
                Comprobar($"Mock '{caso}' respeta la capacidad",
                    pet.Salidas.All(z => asignadas.Count(a => a.SalidaId == z.Id) <= z.Capacidad));

                var agente = new Agente(pet.Personas[0], asignadas.First(a => a.PersonaId == pet.Personas[0].Id));
                Salida destino = pet.Salidas.First(z => z.Id == agente.Asignacion!.SalidaId);
                Igual($"Mock '{caso}': la ruta inicia en la persona", agente.Posicion(0), new(pet.Personas[0].X, pet.Personas[0].Y));
                Igual($"Mock '{caso}': la ruta termina en la zona", agente.Posicion(1), new(destino.X, destino.Y));

                var bloqueadas = pet.Obstaculos.SelectMany(o => o.Puertas).Where(p => p.Bloqueada).Select(p => p.Id).ToHashSet();
                Comprobar($"Mock '{caso}': nadie sale por una puerta bloqueada", asignadas.All(a => !bloqueadas.Contains(a.PuertaId)));
                if (caso == "obstaculo") Comprobar("Caso obstaculo: la puerta Norte esta bloqueada", bloqueadas.Count > 0);
            }
            catch (Exception ex)
            {
                Comprobar($"Mock '{caso}'", false, ex.Message);
            }
        }

        // Un JSON inválido se rechaza.
        bool rechazado;
        try
        {
            DatosLocales.Validar(new Peticion { Personas = new() { new() }, Salidas = new() { new() { Capacidad = -1 } } }, new Respuesta());
            rechazado = false;
        }
        catch (InvalidDataException) { rechazado = true; }
        Comprobar("Capacidad negativa se rechaza", rechazado);

        Console.WriteLine($"Errores: {errores}");
        return errores == 0 ? 0 : 1;
    }
}
