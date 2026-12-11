using System.Numerics;
using static EvacuacionCampus.Matematicas2D;

namespace EvacuacionCampus;

// Estado visual de una persona: su ruta en tramos de Bézier y su avance.
// Nunca modifica los datos originales del JSON.
internal sealed class Agente
{
    public Persona Persona { get; }
    public Asignacion? Asignacion { get; }

    // ruta_asignada con 7 puntos = 2 tramos cúbicos: persona -> puerta (P0..P3) y puerta -> zona (P3..P6).
    public List<Vector2[]> Tramos { get; } = new();
    private readonly List<float> longitudes = new();
    public bool TieneRuta => Tramos.Count > 0;

    public Agente(Persona persona, Asignacion? asignacion)
    {
        Persona = persona;
        Asignacion = asignacion;
        if (asignacion?.Estado != "asignada") return;

        List<Vector2> ruta = asignacion.RutaAsignada.Select(p => new Vector2(p.X, p.Y)).ToList();
        Tramos.AddRange(ConstruirTramos(ruta));
        longitudes.AddRange(Tramos.Select(LongitudCurva));
    }

    // 3k + 1 puntos forman k tramos que comparten extremos (P0..P3, P3..P6, ...).
    public static List<Vector2[]> ConstruirTramos(List<Vector2> ruta)
    {
        var tramos = new List<Vector2[]>();
        for (int i = 0; i + 3 < ruta.Count; i += 3)
            tramos.Add(new[] { ruta[i], ruta[i + 1], ruta[i + 2], ruta[i + 3] });
        return tramos;
    }

    public static float LongitudCurva(Vector2[] c)
    {
        float total = 0;
        Vector2 anterior = c[0];
        for (int i = 1; i <= 100; i++)
        {
            Vector2 actual = EvaluarBezier(c[0], c[1], c[2], c[3], i / 100f);
            total += Vector2.Distance(anterior, actual);
            anterior = actual;
        }
        return total;
    }

    // Progreso de 0 a 1 sobre toda la ruta: tiempo = distancia / velocidad.
    // La distancia viene del JSON; si falta, se mide la curva.
    public float Progreso(float tiempo, float velocidad)
    {
        float distancia = Asignacion?.Distancia ?? longitudes.Sum();
        return distancia <= 0 ? 0 : Math.Clamp(tiempo * velocidad / distancia, 0f, 1f);
    }

    // Convierte el progreso global en (tramo, t local) según la longitud de cada tramo,
    // para que la persona camine a ritmo parejo aunque los tramos midan distinto.
    private (Vector2[] tramo, float t) Ubicar(float progreso)
    {
        float restante = progreso * longitudes.Sum();
        for (int i = 0; i < Tramos.Count - 1; i++)
        {
            if (restante <= longitudes[i]) return (Tramos[i], restante / longitudes[i]);
            restante -= longitudes[i];
        }
        return (Tramos[^1], Math.Clamp(restante / longitudes[^1], 0f, 1f));
    }

    public Vector2 Posicion(float progreso)
    {
        if (!TieneRuta) return new Vector2(Persona.X, Persona.Y);
        (Vector2[] c, float t) = Ubicar(progreso);
        return EvaluarBezier(c[0], c[1], c[2], c[3], t);
    }

    // Orientación: hacia donde avanza sobre la curva; sin ruta, hacia arriba.
    public float AnguloGrados(float progreso)
    {
        if (!TieneRuta) return 90;
        (Vector2[] c, float t) = Ubicar(progreso);
        return Matematicas2D.AnguloGrados(TangenteBezier(c[0], c[1], c[2], c[3], t));
    }
}
