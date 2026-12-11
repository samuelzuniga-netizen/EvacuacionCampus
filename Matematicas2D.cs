using System.Numerics;

namespace EvacuacionCampus;

// Base: LaboratorioSistemasVivos (prácticas 3 y 4) + curvas de Bézier.
// Convención: puntos columna, p nueva = M por p.
// Todas las matrices son afines 2D con última fila (0, 0, 1).
internal static class Matematicas2D
{
    // ---------- Práctica 3: transformaciones básicas ----------

    public static float[,] Traslacion(float tx, float ty) => new float[,]
    {
        { 1, 0, tx }, { 0, 1, ty }, { 0, 0, 1 }
    };

    public static float[,] Escala(float sx, float sy) => new float[,]
    {
        { sx, 0, 0 }, { 0, sy, 0 }, { 0, 0, 1 }
    };

    // Recibe grados (legibles para el usuario) y convierte a radianes
    // justo antes de MathF.Cos y MathF.Sin.
    public static float[,] Rotacion(float anguloGrados)
    {
        float theta = anguloGrados * MathF.PI / 180f;
        float c = MathF.Cos(theta);
        float s = MathF.Sin(theta);
        return new float[,]
        {
            { c, -s, 0 }, { s, c, 0 }, { 0, 0, 1 }
        };
    }

    public static Vector2 AplicarPunto(float[,] m, Vector2 p)
    {
        float x = m[0, 0] * p.X + m[0, 1] * p.Y + m[0, 2];
        float y = m[1, 0] * p.X + m[1, 1] * p.Y + m[1, 2];
        return new Vector2(x, y);
    }

    // ---------- Práctica 4: composición y pivote ----------

    public static float[,] Multiplicar(float[,] a, float[,] b)
    {
        float[,] c = new float[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                for (int k = 0; k < 3; k++)
                    c[i, j] += a[i, k] * b[k, j];
        return c;
    }

    // M = T R S: primero escala, luego rota y al final traslada.
    public static float[,] ModeloTRS(Vector2 posicion, float anguloGrados, float escala) =>
        Multiplicar(Traslacion(posicion.X, posicion.Y),
            Multiplicar(Rotacion(anguloGrados), Escala(escala, escala)));

    // M = T(c) R T(-c): gira alrededor de un centro que queda fijo.
    public static float[,] RotarEnPivote(Vector2 centro, float grados) => Multiplicar(
        Traslacion(centro.X, centro.Y),
        Multiplicar(Rotacion(grados), Traslacion(-centro.X, -centro.Y))
    );

    // ---------- Factor visual (práctica 3, energía como tamaño) ----------

    // Convierte un dato a una escala limitada entre 0.6 y 1.4.
    public static float FactorVisual(float valor, float maximo)
    {
        if (maximo <= 0) return 0.6f;
        float n = Math.Clamp(valor / maximo, 0f, 1f);
        return 0.6f + 0.8f * n;
    }

    // Ángulo en grados de una dirección (Atan2 devuelve radianes).
    public static float AnguloGrados(Vector2 direccion) =>
        MathF.Atan2(direccion.Y, direccion.X) * 180f / MathF.PI;

    // ---------- Práctica de Bézier: De Casteljau ----------

    public static Vector2 EvaluarBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        Vector2 a = Vector2.Lerp(p0, p1, t);
        Vector2 b = Vector2.Lerp(p1, p2, t);
        Vector2 c = Vector2.Lerp(p2, p3, t);
        Vector2 d = Vector2.Lerp(a, b, t);
        Vector2 e = Vector2.Lerp(b, c, t);
        return Vector2.Lerp(d, e, t);
    }

    // Dirección de avance (tangente aproximada) para orientar al agente.
    public static Vector2 TangenteBezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        const float h = 0.01f;
        float t0 = Math.Clamp(t - h, 0f, 1f);
        float t1 = Math.Clamp(t + h, 0f, 1f);
        return EvaluarBezier(p0, p1, p2, p3, t1) - EvaluarBezier(p0, p1, p2, p3, t0);
    }
}
