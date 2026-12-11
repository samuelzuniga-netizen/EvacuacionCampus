using System.Text.Json;

namespace EvacuacionCampus;

// Modelos del contrato JSON (Problema 5: Movilidad y evacuación).
// En el archivo los nombres van en snake_case (persona_id, ruta_asignada...).
// Coordenadas (x, y) en unidades del campus; capacidad en personas.

internal sealed class Persona { public string Id { get; set; } = ""; public float X { get; set; } public float Y { get; set; } }

internal sealed class Salida
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public int Capacidad { get; set; }
}

internal sealed class Puerta
{
    public string Id { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public bool Bloqueada { get; set; }
}

// Rectángulo: (x, y) es la esquina inferior izquierda.
// tipo "edificio": las personas empiezan dentro y salen por sus puertas.
// tipo "escombro": bloquea el paso (por ejemplo, una puerta).
internal sealed class Obstaculo
{
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = "edificio";
    public float X { get; set; }
    public float Y { get; set; }
    public float Ancho { get; set; }
    public float Alto { get; set; }
    public List<Puerta> Puertas { get; set; } = new();
}

// Camino de concreto (solo visual).
internal sealed class Camino { public float X { get; set; } public float Y { get; set; } public float Ancho { get; set; } public float Alto { get; set; } }

internal sealed class Peticion
{
    public List<Persona> Personas { get; set; } = new();
    public List<Salida> Salidas { get; set; } = new();
    public List<Obstaculo> Obstaculos { get; set; } = new();
    public List<Camino> Caminos { get; set; } = new();
}

internal sealed class Punto { public float X { get; set; } public float Y { get; set; } }

internal sealed class Asignacion
{
    public string PersonaId { get; set; } = "";
    public string SalidaId { get; set; } = "";
    public string PuertaId { get; set; } = "";
    public List<Punto> RutaAsignada { get; set; } = new();
    public float? Distancia { get; set; }
    public string Estado { get; set; } = "";
}

internal sealed class Resultado { public List<Asignacion> Asignaciones { get; set; } = new(); }
internal sealed class Respuesta { public Resultado Resultado { get; set; } = new(); }

internal static class DatosLocales
{
    private static readonly JsonSerializerOptions Opciones = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    // Lee request y response de un caso ("libre" u "obstaculo") y los valida.
    public static (Peticion, Respuesta) Cargar(string caso)
    {
        string carpeta = Path.Combine(AppContext.BaseDirectory, "datos");
        Peticion peticion = JsonSerializer.Deserialize<Peticion>(
            File.ReadAllText(Path.Combine(carpeta, $"request-{caso}.json")), Opciones) ?? new();
        Respuesta respuesta = JsonSerializer.Deserialize<Respuesta>(
            File.ReadAllText(Path.Combine(carpeta, $"response-{caso}.json")), Opciones) ?? new();
        Validar(peticion, respuesta);
        return (peticion, respuesta);
    }

    // Lo esencial: hay personas y salidas, capacidades válidas,
    // y cada asignación apunta a ids que existen con una ruta de 3k + 1 puntos.
    public static void Validar(Peticion peticion, Respuesta respuesta)
    {
        if (peticion.Personas.Count == 0 || peticion.Salidas.Count == 0)
            throw new InvalidDataException("Faltan personas o salidas.");
        if (peticion.Salidas.Any(s => s.Capacidad < 0))
            throw new InvalidDataException("La capacidad no puede ser negativa.");

        foreach (Asignacion a in respuesta.Resultado.Asignaciones.Where(a => a.Estado == "asignada"))
        {
            if (!peticion.Personas.Any(p => p.Id == a.PersonaId) || !peticion.Salidas.Any(s => s.Id == a.SalidaId))
                throw new InvalidDataException($"La asignación de '{a.PersonaId}' usa un id que no existe.");
            int n = a.RutaAsignada.Count;
            if (n < 4 || (n - 1) % 3 != 0)
                throw new InvalidDataException($"La ruta de '{a.PersonaId}' debe tener 3k + 1 puntos.");
        }
    }
}
