using Godot;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

/// <summary>
/// Interactive 2D vector schematic demonstrating the Core-Sphere traversal rule.
/// Used inside the Slime Guide tab so players can visually see how outer jelly
/// molds around narrow gates automatically as long as the inner Core Sphere fits.
/// </summary>
[GlobalClass]
public partial class CoreRuleDiagram2D : Control
{
    private float _gate_width_m = 1.40f;
    private float _core_diameter_m = 0.72f;
    private float _outer_diameter_m = 2.00f;

    private Color _bg_color = new(0.14f, 0.09f, 0.05f, 0.88f);
    private Color _border_color = new(0.92f, 0.74f, 0.34f, 0.65f);
    private Color _grid_color = new(0.92f, 0.76f, 0.42f, 0.08f);
    private Color _pass_jelly_fill = new(0.32f, 0.78f, 0.98f, 0.48f);
    private Color _block_jelly_fill = new(0.95f, 0.46f, 0.44f, 0.42f);
    private Color _pillar_color = new(0.36f, 0.25f, 0.16f, 0.96f);
    private Color _pillar_border_color = new(0.96f, 0.80f, 0.38f, 0.92f);

    [ExportGroup("Gate Simulation")]
    [Export(PropertyHint.Range, "0.48,2.40,0.02")]
    public float gate_width_m
    {
        get => _gate_width_m;
        set { _gate_width_m = clampf(value, 0.48f, 2.40f); QueueRedraw(); }
    }

    [Export]
    public float core_diameter_m
    {
        get => _core_diameter_m;
        set { _core_diameter_m = maxf(value, 0.1f); QueueRedraw(); }
    }

    [Export]
    public float outer_diameter_m
    {
        get => _outer_diameter_m;
        set { _outer_diameter_m = maxf(value, 0.2f); QueueRedraw(); }
    }

    [ExportGroup("Schematic Colors")]
    [Export] public Color bg_color { get => _bg_color; set { _bg_color = value; QueueRedraw(); } }
    [Export] public Color border_color { get => _border_color; set { _border_color = value; QueueRedraw(); } }
    [Export] public Color grid_color { get => _grid_color; set { _grid_color = value; QueueRedraw(); } }
    [Export] public Color pass_jelly_fill { get => _pass_jelly_fill; set { _pass_jelly_fill = value; QueueRedraw(); } }
    [Export] public Color block_jelly_fill { get => _block_jelly_fill; set { _block_jelly_fill = value; QueueRedraw(); } }
    [Export] public Color pillar_color { get => _pillar_color; set { _pillar_color = value; QueueRedraw(); } }
    [Export] public Color pillar_border_color { get => _pillar_border_color; set { _pillar_border_color = value; QueueRedraw(); } }

    private float _time = 0.0f;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(0.0f, 210.0f);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
            return;
        _time += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var sz = Size;
        if (sz.X <= 20.0f || sz.Y <= 20.0f)
            return;

        DrawRect(new Rect2(Vector2.Zero, sz), bg_color, true);
        DrawRect(new Rect2(Vector2.One, sz - new Vector2(2f, 2f)), border_color, false, 2.0f);

        float cx = sz.X * 0.5f;
        float cy = sz.Y * 0.54f;
        float px_per_m = minf(sz.X * 0.16f, sz.Y * 0.36f);

        bool can_pass = gate_width_m >= core_diameter_m;
        float outer_r = (outer_diameter_m * 0.5f) * px_per_m;
        float core_r = (core_diameter_m * 0.5f) * px_per_m;
        float half_gap = (gate_width_m * 0.5f) * px_per_m;

        for (int gx = -5; gx < 6; gx++)
        {
            float x = cx + gx * px_per_m * 0.5f;
            DrawLine(new Vector2(x, 12.0f), new Vector2(x, sz.Y - 12.0f), grid_color, 1.0f);
        }
        for (int gy = -2; gy < 3; gy++)
        {
            float y = cy + gy * px_per_m * 0.5f;
            DrawLine(new Vector2(16.0f, y), new Vector2(sz.X - 16.0f, y), grid_color, 1.0f);
        }

        float cycle = fmod(_time * 0.52f, 1.0f);
        float travel_x;
        if (can_pass)
        {
            travel_x = lerpf(cx - px_per_m * 1.85f, cx + px_per_m * 1.85f, smoothstep(0.05f, 0.95f, cycle));
        }
        else
        {
            float approach = sin(cycle * PI);
            float stop_x = cx - core_r - px_per_m * 0.28f;
            travel_x = lerpf(cx - px_per_m * 1.75f, stop_x, approach);
        }

        float dist_to_gate = absf(travel_x - cx);
        float in_gate = clampf(1.0f - dist_to_gate / (outer_r * 1.25f), 0.0f, 1.0f);
        float squeezed_half_w = lerpf(outer_r, minf(outer_r, maxf(half_gap - 3.0f, core_r)), in_gate);
        float stretch_x = outer_r * (1.0f + (1.0f - squeezed_half_w / maxf(outer_r, 1.0f)) * 0.38f);

        const int SEG = 48;
        var poly = new Vector2[SEG];
        for (int i = 0; i < SEG; i++)
        {
            float a = TAU * i / SEG;
            float lx = cos(a) * stretch_x;
            float ly = sin(a) * outer_r;
            float wx = travel_x + lx;
            float gate_overlap = clampf(1.0f - absf(wx - cx) / (px_per_m * 0.48f), 0.0f, 1.0f);
            float max_allowed_y = lerpf(outer_r * 1.2f, maxf(half_gap - 3.0f, core_r * 1.02f), gate_overlap);
            if (absf(ly) > max_allowed_y)
                ly = signf(ly) * max_allowed_y;
            poly[i] = new Vector2(wx, cy + ly);
        }

        var jelly_fill = can_pass ? pass_jelly_fill : block_jelly_fill;
        var jelly_rim = can_pass ? new Color(0.68f, 0.96f, 1.0f, 0.90f) : new Color(0.98f, 0.62f, 0.58f, 0.90f);
        DrawColoredPolygon(poly, jelly_fill);
        var closed = new Vector2[SEG + 1];
        System.Array.Copy(poly, closed, SEG);
        closed[SEG] = poly[0];
        DrawPolyline(closed, jelly_rim, 2.2f, true);

        var core_pos = new Vector2(travel_x, cy);
        DrawCircle(core_pos, core_r * 1.35f, new Color(0.28f, 0.95f, 0.88f, 0.25f));
        DrawCircle(core_pos, core_r, new Color(0.18f, 0.72f, 0.98f, 0.92f));
        DrawArc(core_pos, core_r, 0.0f, TAU, 28, new Color(0.85f, 0.99f, 1.0f, 0.95f), 1.8f, true);

        float pillar_w = px_per_m * 0.65f;
        float pillar_h = maxf(16.0f, sz.Y * 0.5f - half_gap - 10.0f);
        var top_rect = new Rect2(new Vector2(cx - pillar_w * 0.5f, 10.0f), new Vector2(pillar_w, pillar_h));
        var bot_rect = new Rect2(new Vector2(cx - pillar_w * 0.5f, cy + half_gap), new Vector2(pillar_w, sz.Y - (cy + half_gap) - 10.0f));
        DrawRect(top_rect, pillar_color, true);
        DrawRect(top_rect, pillar_border_color, false, 2.0f);
        DrawRect(bot_rect, pillar_color, true);
        DrawRect(bot_rect, pillar_border_color, false, 2.0f);

        Font font = SlimeUITheme.get_bold_font() ?? ThemeDB.FallbackFont;
        string status_txt = can_pass
            ? FormatArgs("⚜ GATE %.2fm  >=  CORE %.2fm  →  LIQUID PASSAGE GRANTED", gate_width_m, core_diameter_m)
            : FormatArgs("✕ GATE %.2fm  <  CORE %.2fm  →  BLOCKED BY CORE SPHERE", gate_width_m, core_diameter_m);
        var status_col = can_pass ? new Color(0.98f, 0.86f, 0.42f, 0.98f) : new Color(0.98f, 0.52f, 0.44f, 0.98f);
        DrawString(font, new Vector2(16.0f, 26.0f), status_txt, HorizontalAlignment.Left, -1, 14, status_col);
    }
}
