using System;
using Godot;

namespace HowToLiveAsASlime;

/// <summary>
/// Small, one-time sculpting vocabulary for the field props. The caller lays out
/// the actual branches, shoots and cap profiles. One colored mesh per local
/// group, no per-node callbacks, no generation or random sampling during play.
/// </summary>
internal sealed class FieldCraft
{
    private readonly SurfaceTool _tool = new();
    private readonly Vector3 _origin;
    private readonly StandardMaterial3D _paint;

    internal FieldCraft(Vector3 origin = default)
    {
        _origin = origin;
        _paint = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = .93f,
            MetallicSpecular = .13f
        };
        _tool.Begin(Mesh.PrimitiveType.Triangles);
    }

    internal static Vector3 Flat(Vector2 p) => new(p.X, 0f, p.Y);

    internal static Vector3 Heading(float radians) =>
        new(Mathf.Cos(radians), 0f, Mathf.Sin(radians));

    private void Corner(Vector3 v, Color ink)
    {
        _tool.SetColor(ink.SrgbToLinear());
        _tool.AddVertex(v - _origin);
    }

    internal void Triangle(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
    {
        var n = (c - a).Cross(b - a);
        if (n.LengthSquared() < .00000000001f) return;
        _tool.SetNormal(n.Normalized());
        Corner(a, ca); Corner(b, cb); Corner(c, cc);
    }

    internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color from, Color to)
    {
        Triangle(a, b, c, from, to, to);
        Triangle(a, c, d, from, to, from);
    }

    // Ring frame follows the longer stroke. The facets continue from brown at
    // the buried end to a sunlit cut or a lighter shoot at the growing end.
    internal void Branch(Vector3 p, Vector3 q, float near, float far,
        Color root, Color tip, int sides = 7, float phase = .23f)
    {
        var u = (q - p).Normalized();
        if (u.IsZeroApprox()) return;
        var r = u.Cross(Mathf.Abs(u.Y) > .9f ? Vector3.Back : Vector3.Up).Normalized();
        var f = u.Cross(r);
        Vector3 Rim(int i)
        {
            float angle = Mathf.Tau * i / sides + phase;
            return r * Mathf.Cos(angle) + f * Mathf.Sin(angle);
        }
        Vector3 a = Rim(0);
        for (int i = 1; i <= sides; i++)
        {
            Vector3 b = Rim(i);
            float shade = .038f * (1f + Mathf.Sin(i * 2.18f));
            var old = root.Darkened(shade);
            var next = tip.Darkened(shade);
            Quad(p + a * near, q + a * far, q + b * far, p + b * near, old, next);
            if (near > 0) Triangle(p, p + a * near, p + b * near, old, old, old);
            if (far > 0) Triangle(q, q + b * far, q + a * far, next, next, next);
            a = b;
        }
    }

    internal readonly record struct Band(float Height, float Radius, Color Color, float Lean = 0, float Depth = 1);

    // Nonuniform turned shapes: windswept shelf caps, striped fruit, rock
    // pillows and the splayed wicker rims on the stall baskets.
    internal void Turn(Vector3 p, Vector3 across, int sides, float wrinkle, params Band[] profile)
    {
        var front = Vector3.Up.Cross(across);
        Vector3 Point(Band ring, int i)
        {
            float a = i * Mathf.Tau / sides;
            float r = ring.Radius * (1f + wrinkle * (.57f * Mathf.Sin(3f * a) + .43f * Mathf.Cos(5f * a)));
            return p + across * (ring.Lean + r * Mathf.Cos(a)) +
                   front * (ring.Depth * r * Mathf.Sin(a)) + Vector3.Up * ring.Height;
        }
        for (int i = 0; i < sides; i++)
        {
            var a = Point(profile[0], i);
            var b = Point(profile[0], i+1);
            float dark = .052f * (1f + Mathf.Sin(i * 2.08f));
            for (int j = 1; j < profile.Length; j++)
            {
                var c = Point(profile[j], i);
                var d = Point(profile[j], i+1);
                Quad(a, c, d, b, profile[j-1].Color.Darkened(dark), profile[j].Color.Darkened(dark));
                a = c; b = d;
            }
        }
    }

    internal void Leaf(Vector3 stem, Vector3 tip, float width, float curl, Color baseColor, Color tipColor)
    {
        var mid = stem.Lerp(tip,.47f) + Vector3.Up * curl;
        var rim = (tip - stem).Cross(Vector3.Up).Normalized() * width;
        var vein = mid + Vector3.Up * (width * .42f);
        var moss = baseColor.Lerp(tipColor,.48f);
        Triangle(stem, mid + rim, vein, baseColor, moss, tipColor);
        Triangle(tip, vein, mid + rim, tipColor, tipColor, moss);
        Triangle(stem, vein, mid - rim, baseColor, moss, moss);
        Triangle(tip, mid - rim, vein, tipColor, moss, moss);
    }

    internal void Fans(Vector3 p, float height, float a, Color shadow, Color light, int count = 7)
    {
        for (int k = 0; k < count; k++)
        {
            float t = k / (float)count;
            Vector3 front = Heading(a + k * 2.4f);
            Leaf(p, p + (front * (1f - t * .75f) + Vector3.Up * (.36f + .68f * t)) * height,
                height * (.115f + .025f * Mathf.Sin(a + k)), height * .21f, shadow, light.Darkened(.14f * t));
        }
    }

    internal ArrayMesh Bake()
    {
        _tool.SetMaterial(_paint);
        var mesh = _tool.Commit();
        _tool.Dispose();
        return mesh;
    }

    internal MeshInstance3D Place(Node3D parent, string name, float distance = 74f)
    {
        var node = new MeshInstance3D
        {
            Name = name,
            Mesh = Bake(),
            Position = parent.ToLocal(_origin),
            VisibilityRangeEnd = distance,
            VisibilityRangeEndMargin = distance * .085f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        parent.AddChild(node);
        return node;
    }
}
