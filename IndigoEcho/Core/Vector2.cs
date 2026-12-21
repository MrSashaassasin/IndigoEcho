using System;

namespace IndigoEcho.Core
{
    /// <summary>
    /// Двумерный вектор. Используется для позиции и скорости объектов.
    /// </summary>
    public struct Vector2 : IEquatable<Vector2>
    {
        public float X;
        public float Y;

        public Vector2(float x, float y) { X = x; Y = y; }

        public static Vector2 Zero => new Vector2(0f, 0f);

        public float Length => MathF.Sqrt(X * X + Y * Y);
        public float LengthSquared => X * X + Y * Y;

        public Vector2 Normalized()
        {
            float len = Length;
            return len > 0.0001f ? new Vector2(X / len, Y / len) : Zero;
        }

        public static float Distance(Vector2 a, Vector2 b) => (a - b).Length;

        public static Vector2 Lerp(Vector2 a, Vector2 b, float t)
            => new Vector2(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);

        public static Vector2 operator +(Vector2 a, Vector2 b)
            => new Vector2(a.X + b.X, a.Y + b.Y);
        public static Vector2 operator -(Vector2 a, Vector2 b)
            => new Vector2(a.X - b.X, a.Y - b.Y);
        public static Vector2 operator *(Vector2 v, float f)
            => new Vector2(v.X * f, v.Y * f);
        public static Vector2 operator *(float f, Vector2 v)
            => new Vector2(v.X * f, v.Y * f);

        public static bool operator ==(Vector2 a, Vector2 b) => a.Equals(b);
        public static bool operator !=(Vector2 a, Vector2 b) => !a.Equals(b);

        public bool Equals(Vector2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object? obj) => obj is Vector2 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);

        public override string ToString() => $"({X:F1}; {Y:F1})";
    }
}
