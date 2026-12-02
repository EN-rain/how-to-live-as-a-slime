using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;

namespace HowToLiveAsASlime;

/// <summary>
/// Godot 4.6 C# compatibility helpers for GDScript math, Variant extraction,
/// formatting, truthiness, random utilities, and collection convenience methods.
/// </summary>
public static class GdCompat
{
    public const float PI = Mathf.Pi;
    public const float TAU = Mathf.Tau;
    public const float INF = float.PositiveInfinity;
    public const float NAN = float.NaN;

    // ── Math ────────────────────────────────────────────────────────────────
    public static float minf(float a, float b) => Mathf.Min(a, b);
    public static float minf(double a, double b) => (float)Math.Min(a, b);
    public static float maxf(float a, float b) => Mathf.Max(a, b);
    public static float maxf(double a, double b) => (float)Math.Max(a, b);
    public static int mini(int a, int b) => Math.Min(a, b);
    public static int mini(long a, long b) => (int)Math.Min(a, b);
    public static int maxi(int a, int b) => Math.Max(a, b);
    public static int maxi(long a, long b) => (int)Math.Max(a, b);
    public static float absf(float a) => Mathf.Abs(a);
    public static float absf(double a) => (float)Math.Abs(a);
    public static int absi(int a) => Math.Abs(a);
    public static float abs(float a) => Mathf.Abs(a);
    public static float abs(double a) => (float)Math.Abs(a);
    public static int abs(int a) => Math.Abs(a);
    public static float min(float a, float b) => Mathf.Min(a, b);
    public static float min(double a, double b) => (float)Math.Min(a, b);
    public static int min(int a, int b) => Math.Min(a, b);
    public static float max(float a, float b) => Mathf.Max(a, b);
    public static float max(double a, double b) => (float)Math.Max(a, b);
    public static int max(int a, int b) => Math.Max(a, b);

    public static float clampf(float v, float lo, float hi) => Mathf.Clamp(v, lo, hi);
    public static float clampf(double v, double lo, double hi) => (float)Math.Clamp(v, lo, hi);
    public static int clampi(int v, int lo, int hi) => Math.Clamp(v, lo, hi);
    public static int clampi(long v, long lo, long hi) => (int)Math.Clamp(v, lo, hi);
    public static float clamp(float v, float lo, float hi) => Mathf.Clamp(v, lo, hi);
    public static float clamp(double v, double lo, double hi) => (float)Math.Clamp(v, lo, hi);
    public static int clamp(int v, int lo, int hi) => Math.Clamp(v, lo, hi);

    public static float lerpf(float a, float b, float t) => Mathf.Lerp(a, b, t);
    public static float lerpf(double a, double b, double t) => (float)Mathf.Lerp(a, b, t);
    public static float lerp(float a, float b, float t) => Mathf.Lerp(a, b, t);
    public static float lerp(double a, double b, double t) => (float)Mathf.Lerp(a, b, t);
    public static Vector2 lerp(Vector2 a, Vector2 b, float t) => a.Lerp(b, t);
    public static Vector3 lerp(Vector3 a, Vector3 b, float t) => a.Lerp(b, t);
    public static Color lerp(Color a, Color b, float t) => a.Lerp(b, t);
    public static float lerp_angle(float a, float b, float t) => Mathf.LerpAngle(a, b, t);
    public static float lerp_angle(double a, double b, double t) => (float)Mathf.LerpAngle(a, b, t);
    public static float inverse_lerp(float a, float b, float v) => Mathf.InverseLerp(a, b, v);
    public static float inverse_lerp(double a, double b, double v) => (float)Mathf.InverseLerp(a, b, v);
    public static float remap(float v, float istart, float istop, float ostart, float ostop) =>
        Mathf.Remap(v, istart, istop, ostart, ostop);
    public static float remap(double v, double istart, double istop, double ostart, double ostop) =>
        (float)Mathf.Remap(v, istart, istop, ostart, ostop);
    public static float smoothstep(float edge0, float edge1, float x) => Mathf.SmoothStep(edge0, edge1, x);
    public static float smoothstep(double edge0, double edge1, double x) => (float)Mathf.SmoothStep(edge0, edge1, x);
    public static float move_toward(float from, float to, float delta) => Mathf.MoveToward(from, to, delta);
    public static float move_toward(double from, double to, double delta) => (float)Mathf.MoveToward(from, to, delta);
    public static float snappedf(float x, float step) => Mathf.Snapped(x, step);
    public static float snapped(float x, float step) => Mathf.Snapped(x, step);
    public static int snappedi(double x, int step) => (int)Mathf.Snapped(x, step);
    public static float ease(float s, float curve) => Mathf.Ease(s, curve);
    public static float cubic_interpolate(float from, float to, float pre, float post, float weight) =>
        Mathf.CubicInterpolate(from, to, pre, post, weight);

    public static float fmod(float x, float y) => x % y;
    public static float fmod(double x, double y) => (float)(x % y);
    public static float fposmod(float x, float y) => Mathf.PosMod(x, y);
    public static float fposmod(double x, double y) => (float)Mathf.PosMod(x, y);
    public static int posmod(int x, int y) => Mathf.PosMod(x, y);
    public static float wrapf(float v, float lo, float hi) => Mathf.Wrap(v, lo, hi);
    public static float wrapf(double v, double lo, double hi) => (float)Mathf.Wrap(v, lo, hi);
    public static int wrapi(int v, int lo, int hi) => Mathf.Wrap(v, lo, hi);
    public static float pingpong(float v, float len) => Mathf.PingPong(v, len);

    public static float sqrt(float x) => Mathf.Sqrt(x);
    public static float sqrt(double x) => (float)Math.Sqrt(x);
    public static float pow(float x, float y) => Mathf.Pow(x, y);
    public static float pow(double x, double y) => (float)Math.Pow(x, y);
    public static float sin(float x) => Mathf.Sin(x);
    public static float sin(double x) => (float)Math.Sin(x);
    public static float cos(float x) => Mathf.Cos(x);
    public static float cos(double x) => (float)Math.Cos(x);
    public static float tan(float x) => Mathf.Tan(x);
    public static float tan(double x) => (float)Math.Tan(x);
    public static float asin(float x) => Mathf.Asin(x);
    public static float asin(double x) => (float)Math.Asin(x);
    public static float acos(float x) => Mathf.Acos(x);
    public static float acos(double x) => (float)Math.Acos(x);
    public static float atan(float x) => Mathf.Atan(x);
    public static float atan(double x) => (float)Math.Atan(x);
    public static float atan2(float y, float x) => Mathf.Atan2(y, x);
    public static float atan2(double y, double x) => (float)Math.Atan2(y, x);
    public static float exp(float x) => Mathf.Exp(x);
    public static float exp(double x) => (float)Math.Exp(x);
    public static float log(float x) => Mathf.Log(x);
    public static float log(double x) => (float)Math.Log(x);
    public static float floor(float x) => Mathf.Floor(x);
    public static float floor(double x) => (float)Math.Floor(x);
    public static float floorf(float x) => Mathf.Floor(x);
    public static float floorf(double x) => (float)Math.Floor(x);
    public static int floori(float x) => Mathf.FloorToInt(x);
    public static int floori(double x) => (int)Math.Floor(x);
    public static float ceil(float x) => Mathf.Ceil(x);
    public static float ceil(double x) => (float)Math.Ceiling(x);
    public static float ceilf(float x) => Mathf.Ceil(x);
    public static float ceilf(double x) => (float)Math.Ceiling(x);
    public static int ceili(float x) => Mathf.CeilToInt(x);
    public static int ceili(double x) => (int)Math.Ceiling(x);
    public static float round(float x) => Mathf.Round(x);
    public static float round(double x) => (float)Math.Round(x);
    public static float roundf(float x) => Mathf.Round(x);
    public static float roundf(double x) => (float)Math.Round(x);
    public static float tanh(float x) => Mathf.Tanh(x);
    public static float tanh(double x) => (float)Mathf.Tanh(x);
    public static float angle_difference(float from, float to) => Mathf.AngleDifference(from, to);
    public static float angle_difference(double from, double to) => (float)Mathf.AngleDifference(from, to);
    public static int roundi(float x) => Mathf.RoundToInt(x);
    public static int roundi(double x) => (int)Math.Round(x);
    public static float sign(float x) => Mathf.Sign(x);
    public static float sign(double x) => (float)Mathf.Sign(x);
    public static float signf(float x) => Mathf.Sign(x);
    public static int signi(int x) => Math.Sign(x);
    public static float deg_to_rad(float d) => Mathf.DegToRad(d);
    public static float deg_to_rad(double d) => (float)Mathf.DegToRad(d);
    public static float rad_to_deg(float r) => Mathf.RadToDeg(r);
    public static float rad_to_deg(double r) => (float)Mathf.RadToDeg(r);

    public static bool is_equal_approx(float a, float b) => Mathf.IsEqualApprox(a, b);
    public static bool is_equal_approx(double a, double b) => Mathf.IsEqualApprox(a, b);
    public static bool is_zero_approx(float a) => Mathf.IsZeroApprox(a);
    public static bool is_zero_approx(double a) => Mathf.IsZeroApprox(a);
    public static bool is_finite(float a) => float.IsFinite(a);
    public static bool is_finite(double a) => double.IsFinite(a);
    public static bool is_nan(float a) => float.IsNaN(a);
    public static bool is_inf(float a) => float.IsInfinity(a);

    public static float randf() => GD.Randf();
    public static uint randi() => GD.Randi();
    public static float randf_range(float from, float to) => (float)GD.RandRange(from, to);
    public static float randf_range(double from, double to) => (float)GD.RandRange(from, to);
    public static int randi_range(int from, int to) => GD.RandRange(from, to);
    public static void randomize() => GD.Randomize();
    public static void seed(ulong s) => GD.Seed(s);
    public static void seed(long s) => GD.Seed((ulong)s);

    public static bool is_instance_valid(GodotObject obj) => GodotObject.IsInstanceValid(obj);
    public static bool is_instance_valid(Variant v) =>
        v.VariantType == Variant.Type.Object && GodotObject.IsInstanceValid(v.AsGodotObject());

    public static void print(params object[] args) => GD.Print(args);
    public static void push_warning(params object[] args) => GD.PushWarning(args);
    public static void push_error(params object[] args) => GD.PushError(args);

    public static string str(params object[] args)
    {
        if (args == null || args.Length == 0) return "";
        if (args.Length == 1) return args[0]?.ToString() ?? "";
        var sb = new StringBuilder();
        foreach (var a in args) sb.Append(a?.ToString() ?? "");
        return sb.ToString();
    }

    public static float db_to_linear(float db) => Mathf.DbToLinear(db);
    public static float db_to_linear(double db) => (float)Mathf.DbToLinear(db);
    public static float linear_to_db(float lin) => Mathf.LinearToDb(lin);
    public static float linear_to_db(double lin) => (float)Mathf.LinearToDb(lin);

    public static Variant.Type @typeof(Variant v) => v.VariantType;
    public static Variant.Type @typeof(object obj)
    {
        if (obj == null) return Variant.Type.Nil;
        return obj switch
        {
            Variant v => v.VariantType,
            bool => Variant.Type.Bool,
            int or long or uint or ulong or short or byte => Variant.Type.Int,
            float or double => Variant.Type.Float,
            string => Variant.Type.String,
            StringName => Variant.Type.StringName,
            NodePath => Variant.Type.NodePath,
            Vector2 => Variant.Type.Vector2,
            Vector2I => Variant.Type.Vector2I,
            Vector3 => Variant.Type.Vector3,
            Vector3I => Variant.Type.Vector3I,
            Color => Variant.Type.Color,
            Transform3D => Variant.Type.Transform3D,
            Basis => Variant.Type.Basis,
            Quaternion => Variant.Type.Quaternion,
            Aabb => Variant.Type.Aabb,
            Rect2 => Variant.Type.Rect2,
            GDict => Variant.Type.Dictionary,
            GArray => Variant.Type.Array,
            float[] => Variant.Type.PackedFloat32Array,
            int[] => Variant.Type.PackedInt32Array,
            Vector2[] => Variant.Type.PackedVector2Array,
            Vector3[] => Variant.Type.PackedVector3Array,
            Color[] => Variant.Type.PackedColorArray,
            string[] => Variant.Type.PackedStringArray,
            byte[] => Variant.Type.PackedByteArray,
            GodotObject => Variant.Type.Object,
            _ => Variant.Type.Nil,
        };
    }

    public static string type_string(Variant.Type t) => t.ToString();

    public static int hash(object obj) => obj?.GetHashCode() ?? 0;

    // ── GDScript "%" String Formatting ──────────────────────────────────────
    private static readonly Regex FmtTokenRe = new(@"%(%|(?<flags>[-+0 #]*)(?<width>\d+)?(?:\.(?<prec>\d+))?(?<spec>[sdifoxXeg]))", RegexOptions.Compiled);

    public static string Format(string fmt, object arg)
    {
        if (arg is GArray ga)
        {
            var arr = new object[ga.Count];
            for (int i = 0; i < ga.Count; i++) arr[i] = VariantToObj(ga[i]);
            return FormatArgs(fmt, arr);
        }
        if (arg is object[] oa) return FormatArgs(fmt, oa);
        return FormatArgs(fmt, new[] { arg is Variant v ? VariantToObj(v) : arg });
    }

    public static string FormatArgs(string fmt, params object[] args)
    {
        if (string.IsNullOrEmpty(fmt)) return "";
        int idx = 0;
        return FmtTokenRe.Replace(fmt, m =>
        {
            if (m.Value == "%%") return "%";
            object val = idx < args.Length ? args[idx++] : "";
            if (val is Variant v) val = VariantToObj(v);
            string flags = m.Groups["flags"].Value;
            string widthStr = m.Groups["width"].Value;
            string precStr = m.Groups["prec"].Value;
            string spec = m.Groups["spec"].Value;
            int width = string.IsNullOrEmpty(widthStr) ? 0 : int.Parse(widthStr);
            bool zeroPad = flags.Contains('0');
            bool leftAlign = flags.Contains('-');
            bool plusSign = flags.Contains('+');

            string formatted;
            switch (spec)
            {
                case "d":
                case "i":
                    if (val is ulong uv)
                    {
                        formatted = unchecked((long)uv).ToString(CultureInfo.InvariantCulture);
                        if (plusSign && unchecked((long)uv) >= 0) formatted = "+" + formatted;
                    }
                    else
                    {
                        long iv = Convert.ToInt64(val ?? 0, CultureInfo.InvariantCulture);
                        formatted = iv.ToString(CultureInfo.InvariantCulture);
                        if (plusSign && iv >= 0) formatted = "+" + formatted;
                    }
                    break;
                case "f":
                case "g":
                case "e":
                    double dv = Convert.ToDouble(val ?? 0.0, CultureInfo.InvariantCulture);
                    int prec = string.IsNullOrEmpty(precStr) ? (spec == "f" ? 6 : -1) : int.Parse(precStr);
                    string fspec = prec >= 0 ? $"{spec.ToUpperInvariant()}{prec}" : "G";
                    formatted = dv.ToString(fspec, CultureInfo.InvariantCulture);
                    if (plusSign && dv >= 0) formatted = "+" + formatted;
                    break;
                case "x":
                case "X":
                    if (val is ulong uxv)
                    {
                        formatted = uxv.ToString(spec, CultureInfo.InvariantCulture);
                    }
                    else
                    {
                        long xv = Convert.ToInt64(val ?? 0, CultureInfo.InvariantCulture);
                        formatted = xv.ToString(spec, CultureInfo.InvariantCulture);
                    }
                    break;
                default:
                    formatted = val?.ToString() ?? "";
                    break;
            }
            if (width > formatted.Length)
            {
                if (leftAlign) formatted = formatted.PadRight(width, ' ');
                else if (zeroPad && (formatted.StartsWith("-") || formatted.StartsWith("+")))
                    formatted = formatted[0] + formatted.Substring(1).PadLeft(width - 1, '0');
                else formatted = formatted.PadLeft(width, zeroPad ? '0' : ' ');
            }
            return formatted;
        });
    }

    public static object VariantToObj(Variant v)
    {
        return v.VariantType switch
        {
            Variant.Type.Nil => null,
            Variant.Type.Bool => v.AsBool(),
            Variant.Type.Int => v.AsInt64(),
            Variant.Type.Float => v.AsDouble(),
            Variant.Type.String => v.AsString(),
            Variant.Type.StringName => v.AsStringName().ToString(),
            Variant.Type.Vector2 => v.AsVector2(),
            Variant.Type.Vector3 => v.AsVector3(),
            Variant.Type.Color => v.AsColor(),
            Variant.Type.Object => v.AsGodotObject(),
            _ => v.ToString(),
        };
    }

    // ── Truthiness helpers ──────────────────────────────────────────────────
    public static bool IsTruthy(bool b) => b;
    public static bool IsTruthy(int i) => i != 0;
    public static bool IsTruthy(long i) => i != 0;
    public static bool IsTruthy(float f) => !Mathf.IsZeroApprox(f);
    public static bool IsTruthy(double f) => Math.Abs(f) > 1e-9;
    public static bool IsTruthy(string s) => !string.IsNullOrEmpty(s);
    public static bool IsTruthy(StringName s) => s != null && !s.IsEmpty;
    public static bool IsTruthy(NodePath p) => p != null && !p.IsEmpty;
    public static bool IsTruthy(GodotObject o) => o != null && GodotObject.IsInstanceValid(o);
    public static bool IsTruthy(GArray a) => a != null && a.Count > 0;
    public static bool IsTruthy(GDict d) => d != null && d.Count > 0;
    public static bool IsTruthy(System.Collections.ICollection c) => c != null && c.Count > 0;
    public static bool IsTruthy(Variant v) => VBool(v);
    public static bool IsTruthy(object o)
    {
        if (o == null) return false;
        return o switch
        {
            bool b => b,
            int i => i != 0,
            long l => l != 0,
            float f => !Mathf.IsZeroApprox(f),
            double d => Math.Abs(d) > 1e-9,
            string s => !string.IsNullOrEmpty(s),
            GodotObject go => GodotObject.IsInstanceValid(go),
            GArray ga => ga.Count > 0,
            GDict gd => gd.Count > 0,
            System.Collections.ICollection c => c.Count > 0,
            Variant v => VBool(v),
            _ => true,
        };
    }

    // ── Safe Variant extractors ─────────────────────────────────────────────
    public static float VFloat(Variant v, float fallback = 0.0f)
    {
        return v.VariantType switch
        {
            Variant.Type.Float => (float)v.AsDouble(),
            Variant.Type.Int => (float)v.AsInt64(),
            Variant.Type.Bool => v.AsBool() ? 1.0f : 0.0f,
            Variant.Type.String => float.TryParse(v.AsString(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback,
            _ => fallback,
        };
    }

    public static int VInt(Variant v, int fallback = 0)
    {
        return v.VariantType switch
        {
            Variant.Type.Int => (int)v.AsInt64(),
            Variant.Type.Float => (int)v.AsDouble(),
            Variant.Type.Bool => v.AsBool() ? 1 : 0,
            Variant.Type.String => int.TryParse(v.AsString(), out var parsed) ? parsed : fallback,
            _ => fallback,
        };
    }

    public static long VLong(Variant v, long fallback = 0)
    {
        return v.VariantType switch
        {
            Variant.Type.Int => v.AsInt64(),
            Variant.Type.Float => (long)v.AsDouble(),
            Variant.Type.Bool => v.AsBool() ? 1L : 0L,
            _ => fallback,
        };
    }

    public static bool VBool(Variant v, bool fallback = false)
    {
        return v.VariantType switch
        {
            Variant.Type.Bool => v.AsBool(),
            Variant.Type.Int => v.AsInt64() != 0,
            Variant.Type.Float => !Mathf.IsZeroApprox((float)v.AsDouble()),
            Variant.Type.String => !string.IsNullOrEmpty(v.AsString()),
            Variant.Type.Array => v.AsGodotArray().Count > 0,
            Variant.Type.Dictionary => v.AsGodotDictionary().Count > 0,
            Variant.Type.Object => GodotObject.IsInstanceValid(v.AsGodotObject()),
            Variant.Type.Nil => false,
            _ => fallback,
        };
    }

    public static string VStr(Variant v, string fallback = "")
    {
        if (v.VariantType == Variant.Type.Nil) return fallback;
        return v.VariantType == Variant.Type.String ? v.AsString() : v.ToString();
    }

    public static Vector3 VVec3(Variant v, Vector3 fallback = default) =>
        v.VariantType == Variant.Type.Vector3 ? v.AsVector3() : fallback;

    public static Vector2 VVec2(Variant v, Vector2 fallback = default) =>
        v.VariantType == Variant.Type.Vector2 ? v.AsVector2() : fallback;

    public static Vector2I VVec2I(Variant v, Vector2I fallback = default) =>
        v.VariantType == Variant.Type.Vector2I ? v.AsVector2I() : fallback;

    public static Vector3I VVec3I(Variant v, Vector3I fallback = default) =>
        v.VariantType == Variant.Type.Vector3I ? v.AsVector3I() : fallback;

    public static Color VColor(Variant v, Color fallback = default) =>
        v.VariantType == Variant.Type.Color ? v.AsColor() : fallback;

    public static Basis VBasis(Variant v, Basis fallback = default) =>
        v.VariantType == Variant.Type.Basis ? v.AsBasis() : fallback;

    public static Transform3D VTransform3D(Variant v, Transform3D fallback = default) =>
        v.VariantType == Variant.Type.Transform3D ? v.AsTransform3D() : fallback;

    public static Aabb VAabb(Variant v, Aabb fallback = default) =>
        v.VariantType == Variant.Type.Aabb ? v.AsAabb() : fallback;

    public static Rect2 VRect2(Variant v, Rect2 fallback = default) =>
        v.VariantType == Variant.Type.Rect2 ? v.AsRect2() : fallback;

    public static GDict VDict(Variant v) =>
        v.VariantType == Variant.Type.Dictionary ? v.AsGodotDictionary() : new GDict();

    public static GArray VArr(Variant v)
    {
        switch (v.VariantType)
        {
            case Variant.Type.Array: return v.AsGodotArray();
            case Variant.Type.PackedVector3Array: return ToGArray(v.AsVector3Array());
            case Variant.Type.PackedVector2Array: return ToGArray(v.AsVector2Array());
            case Variant.Type.PackedColorArray: return ToGArray(v.AsColorArray());
            case Variant.Type.PackedFloat32Array: return ToGArray(v.AsFloat32Array());
            case Variant.Type.PackedFloat64Array: return ToGArray(v.AsFloat64Array());
            case Variant.Type.PackedInt32Array: return ToGArray(v.AsInt32Array());
            case Variant.Type.PackedInt64Array: return ToGArray(v.AsInt64Array());
            case Variant.Type.PackedStringArray: return ToGArray(v.AsStringArray());
            case Variant.Type.PackedByteArray:
            {
                var arr = new GArray();
                foreach (var b in v.AsByteArray()) arr.Add((int)b);
                return arr;
            }
            default: return new GArray();
        }
    }

    public static T VObj<T>(Variant v) where T : GodotObject =>
        v.VariantType == Variant.Type.Object ? v.AsGodotObject() as T : null;

    // ── Dictionary helpers ──────────────────────────────────────────────────
    public static Variant DGet(GDict d, Variant key, Variant fallback = default) =>
        d != null && d.ContainsKey(key) ? d[key] : fallback;

    public static float DFloat(GDict d, Variant key, float fallback = 0.0f) =>
        d != null && d.ContainsKey(key) ? VFloat(d[key], fallback) : fallback;

    public static int DInt(GDict d, Variant key, int fallback = 0) =>
        d != null && d.ContainsKey(key) ? VInt(d[key], fallback) : fallback;

    public static bool DBool(GDict d, Variant key, bool fallback = false) =>
        d != null && d.ContainsKey(key) ? VBool(d[key], fallback) : fallback;

    public static string DStr(GDict d, Variant key, string fallback = "") =>
        d != null && d.ContainsKey(key) ? VStr(d[key], fallback) : fallback;

    public static Vector3 DVec3(GDict d, Variant key, Vector3 fallback = default) =>
        d != null && d.ContainsKey(key) ? VVec3(d[key], fallback) : fallback;

    public static Vector2 DVec2(GDict d, Variant key, Vector2 fallback = default) =>
        d != null && d.ContainsKey(key) ? VVec2(d[key], fallback) : fallback;

    public static Color DColor(GDict d, Variant key, Color fallback = default) =>
        d != null && d.ContainsKey(key) ? VColor(d[key], fallback) : fallback;

    public static GDict DDict(GDict d, Variant key) =>
        d != null && d.ContainsKey(key) ? VDict(d[key]) : new GDict();

    public static GArray DArr(GDict d, Variant key) =>
        d != null && d.ContainsKey(key) ? VArr(d[key]) : new GArray();

    public static T DObj<T>(GDict d, Variant key) where T : GodotObject =>
        d != null && d.ContainsKey(key) ? VObj<T>(d[key]) : null;

    // ── Resource Loading ────────────────────────────────────────────────────
    public static T LoadRes<T>(string path) where T : Resource =>
        ResourceLoader.Load<T>(path);

    public static Resource LoadRes(string path) =>
        ResourceLoader.Load(path);

    // ── Dynamic Property / Method helpers ───────────────────────────────────
    public static bool HasMethod(GodotObject obj, string method) =>
        obj != null && GodotObject.IsInstanceValid(obj) && obj.HasMethod(method);

    public static Variant CallMethod(GodotObject obj, string method, params Variant[] args) =>
        obj != null && GodotObject.IsInstanceValid(obj) ? obj.Call(method, args) : default;

    // ── Collection helpers ──────────────────────────────────────────────────
    public static bool ContainsItem(GArray arr, Variant item) => arr != null && arr.Contains(item);
    public static bool ContainsItem(GDict dict, Variant key) => dict != null && dict.ContainsKey(key);
    public static bool ContainsItem(string str, string sub) => str != null && str.Contains(sub);
    public static bool ContainsItem<T>(List<T> list, T item) => list != null && list.Contains(item);
    public static bool ContainsItem<T>(T[] arr, T item) => arr != null && System.Array.IndexOf(arr, item) >= 0;
    public static bool ContainsItem<[MustBeVariant] T>(Godot.Collections.Array<T> arr, T item) where T : GodotObject => arr != null && arr.Contains(item);

    public static void ResizeList<T>(List<T> list, int newSize)
    {
        if (newSize < 0) newSize = 0;
        if (list.Count > newSize)
        {
            list.RemoveRange(newSize, list.Count - newSize);
        }
        else
        {
            while (list.Count < newSize) list.Add(default);
        }
    }

    public static void ResizeArray<T>(ref T[] arr, int newSize)
    {
        System.Array.Resize(ref arr, Math.Max(0, newSize));
    }

    public static T[] AppendArray<T>(T[] arr, T item)
    {
        int len = arr?.Length ?? 0;
        var res = new T[len + 1];
        if (arr != null && len > 0) System.Array.Copy(arr, res, len);
        res[len] = item;
        return res;
    }

    public static T[] AppendRange<T>(T[] arr, IEnumerable<T> more)
    {
        var list = arr != null ? new List<T>(arr) : new List<T>();
        if (more != null) list.AddRange(more);
        return list.ToArray();
    }

    public static void FillList<T>(List<T> list, T value)
    {
        if (list == null) return;
        for (int i = 0; i < list.Count; i++) list[i] = value;
    }

    public static void FillArray<T>(T[] arr, T value)
    {
        if (arr == null) return;
        System.Array.Fill(arr, value);
    }

    public static void AssignList<T>(List<T> dst, IEnumerable<T> src)
    {
        dst.Clear();
        if (src != null) dst.AddRange(src);
    }

    public static void AssignList<T>(List<T> dst, GArray src)
    {
        dst.Clear();
        if (src != null) dst.AddRange(GArrayToList<T>(src));
    }

    public static void AssignList<T>(List<T> dst, Variant src)
    {
        dst.Clear();
        if (src.VariantType == Variant.Type.Array)
            dst.AddRange(GArrayToList<T>(src.AsGodotArray()));
        else if (typeof(T) == typeof(Vector2) && src.VariantType == Variant.Type.PackedVector2Array)
            foreach (var x in src.AsVector2Array()) dst.Add((T)(object)x);
        else if (typeof(T) == typeof(Vector3) && src.VariantType == Variant.Type.PackedVector3Array)
            foreach (var x in src.AsVector3Array()) dst.Add((T)(object)x);
        else if (typeof(T) == typeof(float) && src.VariantType == Variant.Type.PackedFloat32Array)
            foreach (var x in src.AsFloat32Array()) dst.Add((T)(object)x);
        else if (typeof(T) == typeof(int) && src.VariantType == Variant.Type.PackedInt32Array)
            foreach (var x in src.AsInt32Array()) dst.Add((T)(object)x);
        else if (typeof(T) == typeof(byte) && src.VariantType == Variant.Type.PackedByteArray)
            foreach (var x in src.AsByteArray()) dst.Add((T)(object)x);
        else if (typeof(T) == typeof(Color) && src.VariantType == Variant.Type.PackedColorArray)
            foreach (var x in src.AsColorArray()) dst.Add((T)(object)x);
        else if (typeof(T) == typeof(string) && src.VariantType == Variant.Type.PackedStringArray)
            foreach (var x in src.AsStringArray()) dst.Add((T)(object)x);
    }

    public static void AssignGodotArray<[MustBeVariant] T>(Godot.Collections.Array<T> dst, IEnumerable<T> src)
    {
        dst.Clear();
        if (src != null)
            foreach (var x in src) dst.Add(x);
    }

    public static T PopBack<T>(List<T> list)
    {
        if (list == null || list.Count == 0) return default;
        int idx = list.Count - 1;
        T item = list[idx];
        list.RemoveAt(idx);
        return item;
    }

    public static Variant PopBack(GArray arr)
    {
        if (arr == null || arr.Count == 0) return default;
        int idx = arr.Count - 1;
        Variant item = arr[idx];
        arr.RemoveAt(idx);
        return item;
    }

    public static List<float> VFloatList(Variant v) =>
        v.VariantType == Variant.Type.PackedFloat32Array ? new List<float>(v.AsFloat32Array()) : new List<float>();
    public static List<int> VIntList(Variant v) =>
        v.VariantType == Variant.Type.PackedInt32Array ? new List<int>(v.AsInt32Array()) : new List<int>();
    public static List<byte> VByteList(Variant v) =>
        v.VariantType == Variant.Type.PackedByteArray ? new List<byte>(v.AsByteArray()) : new List<byte>();
    public static List<Vector3> VVec3List(Variant v) =>
        v.VariantType == Variant.Type.PackedVector3Array ? new List<Vector3>(v.AsVector3Array()) : new List<Vector3>();
    public static List<Vector2> VVec2List(Variant v) =>
        v.VariantType == Variant.Type.PackedVector2Array ? new List<Vector2>(v.AsVector2Array()) : new List<Vector2>();
    public static List<Color> VColorList(Variant v) =>
        v.VariantType == Variant.Type.PackedColorArray ? new List<Color>(v.AsColorArray()) : new List<Color>();
    public static List<string> VStrList(Variant v) =>
        v.VariantType == Variant.Type.PackedStringArray ? new List<string>(v.AsStringArray()) : new List<string>();

    public static List<T> GArrayToList<T>(GArray arr)
    {
        var list = new List<T>();
        if (arr == null) return list;
        foreach (var v in arr)
        {
            if (typeof(T) == typeof(Vector2)) list.Add((T)(object)VVec2(v));
            else if (typeof(T) == typeof(Vector3)) list.Add((T)(object)VVec3(v));
            else if (typeof(T) == typeof(Transform3D)) list.Add((T)(object)VTransform3D(v));
            else if (typeof(T) == typeof(Color)) list.Add((T)(object)VColor(v));
            else if (typeof(T) == typeof(float)) list.Add((T)(object)VFloat(v));
            else if (typeof(T) == typeof(int)) list.Add((T)(object)VInt(v));
            else if (typeof(T) == typeof(string)) list.Add((T)(object)VStr(v));
            else if (typeof(T) == typeof(GDict)) list.Add((T)(object)VDict(v));
            else if (typeof(T) == typeof(GArray)) list.Add((T)(object)VArr(v));
            else if (v.VariantType == Variant.Type.Object && v.AsGodotObject() is T obj) list.Add(obj);
        }
        return list;
    }

    public static Godot.Collections.Array<T> ToGodotTypedArray<[MustBeVariant] T>(IEnumerable<T> items)
    {
        var arr = new Godot.Collections.Array<T>();
        if (items != null)
            foreach (var it in items) arr.Add(it);
        return arr;
    }

    public static GArray ToGArray<T>(IEnumerable<T> items)
    {
        var arr = new GArray();
        if (items == null) return arr;
        foreach (var it in items)
        {
            if (it is Variant v) arr.Add(v);
            else if (it is GodotObject go) arr.Add(go);
            else if (it is float f) arr.Add(f);
            else if (it is double d) arr.Add(d);
            else if (it is int i) arr.Add(i);
            else if (it is long l) arr.Add(l);
            else if (it is bool b) arr.Add(b);
            else if (it is string s) arr.Add(s);
            else if (it is Vector2 v2) arr.Add(v2);
            else if (it is Vector3 v3) arr.Add(v3);
            else if (it is Vector2I v2i) arr.Add(v2i);
            else if (it is Vector3I v3i) arr.Add(v3i);
            else if (it is Color c) arr.Add(c);
            else if (it is Transform3D t3) arr.Add(t3);
            else if (it is Basis bs) arr.Add(bs);
            else if (it is GDict gd) arr.Add(gd);
            else if (it is GArray ga) arr.Add(ga);
            else if (it is Enum en) arr.Add(Convert.ToInt32(en));
        }
        return arr;
    }

    public static int Len(string s) => s?.Length ?? 0;
    public static int Len(GArray a) => a?.Count ?? 0;
    public static int Len(GDict d) => d?.Count ?? 0;
    public static int Len<T>(List<T> l) => l?.Count ?? 0;
    public static int Len<T>(T[] a) => a?.Length ?? 0;
    public static int Len(System.Collections.ICollection c) => c?.Count ?? 0;

    // ── Extension helpers for GDScript method parity ────────────────────────
    public static float GetFloat(this GDict d, Variant key, float fallback = 0.0f) => DFloat(d, key, fallback);
    public static int GetInt(this GDict d, Variant key, int fallback = 0) => DInt(d, key, fallback);
    public static bool GetBool(this GDict d, Variant key, bool fallback = false) => DBool(d, key, fallback);
    public static string GetStr(this GDict d, Variant key, string fallback = "") => DStr(d, key, fallback);
    public static Vector3 GetVec3(this GDict d, Variant key, Vector3 fallback = default) => DVec3(d, key, fallback);
    public static Vector2 GetVec2(this GDict d, Variant key, Vector2 fallback = default) => DVec2(d, key, fallback);
    public static Color GetColor(this GDict d, Variant key, Color fallback = default) => DColor(d, key, fallback);
    public static GDict GetDict(this GDict d, Variant key) => DDict(d, key);
    public static GArray GetArr(this GDict d, Variant key) => DArr(d, key);

    public static string get_slice(this string s, string delimiter, int slice)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var parts = s.Split(delimiter);
        if (slice < 0) slice += parts.Length;
        return (slice >= 0 && slice < parts.Length) ? parts[slice] : "";
    }

    public static bool is_valid_int(this string s) =>
        !string.IsNullOrWhiteSpace(s) && long.TryParse(s.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _);

    public static bool is_valid(this Rid rid) => rid.IsValid;

    public static Vector3 get_scale(this Basis b) => b.Scale;

    public static string hex_encode(this byte[] data) => data != null ? data.HexEncode() : "";

    public static GArray slice(this GArray arr, int begin, int end = int.MaxValue, int step = 1, bool deep = false)
    {
        var result = new GArray();
        if (arr == null || step == 0) return result;
        int n = arr.Count;
        if (begin < 0) begin = Math.Max(0, n + begin);
        if (end == int.MaxValue) end = n;
        else if (end < 0) end = Math.Max(0, n + end);
        end = Math.Min(end, n);
        for (int i = begin; step > 0 ? i < end : i > end; i += step)
        {
            if (i >= 0 && i < n)
                result.Add(deep ? arr[i] : arr[i]);
        }
        return result;
    }

    public static bool any(this GArray arr, Func<Variant, bool> predicate)
    {
        if (arr == null || predicate == null) return false;
        foreach (var item in arr)
            if (predicate(item)) return true;
        return false;
    }

    public static bool any(this GArray arr, Callable predicate)
    {
        if (arr == null) return false;
        foreach (var item in arr)
            if (VBool(predicate.Call(item))) return true;
        return false;
    }

    public static T pop_front<T>(this List<T> list)
    {
        if (list == null || list.Count == 0) return default;
        T item = list[0];
        list.RemoveAt(0);
        return item;
    }

    public static Variant pop_front(this GArray arr)
    {
        if (arr == null || arr.Count == 0) return default;
        Variant item = arr[0];
        arr.RemoveAt(0);
        return item;
    }

    public static void sort_custom<T>(this List<T> list, Func<T, T, bool> cmp)
    {
        if (list == null || cmp == null || list.Count <= 1) return;
        list.Sort((a, b) => cmp(a, b) ? -1 : (cmp(b, a) ? 1 : 0));
    }

    public static void sort_custom(this GArray arr, Func<Variant, Variant, bool> cmp)
    {
        if (arr == null || cmp == null || arr.Count <= 1) return;
        var tmp = new List<Variant>(arr.Count);
        foreach (var v in arr) tmp.Add(v);
        tmp.Sort((a, b) => cmp(a, b) ? -1 : (cmp(b, a) ? 1 : 0));
        arr.Clear();
        foreach (var v in tmp) arr.Add(v);
    }

    public static bool VariantEquals(Variant a, Variant b)
    {
        if (a.VariantType == Variant.Type.Nil && b.VariantType == Variant.Type.Nil) return true;
        if (a.VariantType == Variant.Type.Nil || b.VariantType == Variant.Type.Nil) return false;
        if (a.VariantType == Variant.Type.Object && b.VariantType == Variant.Type.Object)
            return ReferenceEquals(a.AsGodotObject(), b.AsGodotObject());
        return Equals(a.Obj, b.Obj);
    }
}
