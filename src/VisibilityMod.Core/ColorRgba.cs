using System;

namespace VisibilityMod;

/// <summary>
/// Plain RGBA color struct shared by the testable core helpers. Keeps the core
/// free of Unity/game assembly references.
/// </summary>
public readonly struct ColorRgba : IEquatable<ColorRgba>
{
    public ColorRgba(float r, float g, float b, float a = 1f)
    {
        R = r;
        G = g;
        B = b;
        A = a;
    }

    public float R { get; }
    public float G { get; }
    public float B { get; }
    public float A { get; }

    public bool Equals(ColorRgba other) =>
        R.Equals(other.R) && G.Equals(other.G) && B.Equals(other.B) && A.Equals(other.A);

    public override bool Equals(object obj) => obj is ColorRgba other && Equals(other);

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = R.GetHashCode();
            hash = (hash * 397) ^ G.GetHashCode();
            hash = (hash * 397) ^ B.GetHashCode();
            hash = (hash * 397) ^ A.GetHashCode();
            return hash;
        }
    }

    public static bool operator ==(ColorRgba left, ColorRgba right) => left.Equals(right);
    public static bool operator !=(ColorRgba left, ColorRgba right) => !left.Equals(right);

    public override string ToString() => $"RGBA({R}, {G}, {B}, {A})";
}
