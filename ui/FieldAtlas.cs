using System;
using System.Collections.Generic;
using Godot;
using Layer = HowToLiveAsASlime.ExplorationJournal.Layer;

namespace HowToLiveAsASlime;

// The paper and map keys are independent of the Dev destination list. Only
// locations recorded while playing can supply ink for the topographic sheet.
internal partial class FieldAtlas : Control
{
    internal bool Inset { get; init; }
    private ExplorationJournal _notes;
    private TerrainScene _terrain;
    private TextureRect _paper;
    private Control _ink;
    private ShaderMaterial _wash;
    private Vector2 _centre;
    private float _zoom;
    private bool _panning;
    private string _place = "";
    private Layer _layer;
    private int _revision = -1;
    private bool _showSurface;
    private bool Below => _layer != Layer.Surface && !_showSurface;
    internal Button LayerSwitch { get; set; }
    private CaveFloorPlan _plan;
    internal void ToggleFloor()
    {
        if (_layer==Layer.Surface || Inset) return;
        _showSurface = !_showSurface;
        _namedRevision = -1;
        _panning = false;
        RedrawSheet();
    }
    private Vector2 Origin => _paper.Size * .5f;
    private Vector2 Project(Vector2 xz) => (xz - _centre) * _zoom + Origin;
    private readonly Dictionary<Vector2I,byte> _relief = new();

    public override void _Ready()
    {
        _wash = new ShaderMaterial { Shader = GD.Load<Shader>("res://ui/atlas_paper.gdshader") };
        _paper = new TextureRect
        {
            Name = "SurveySheet", Material = _wash, ClipContents = true,
            MouseFilter = Inset ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.Drag,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            TextureFilter = TextureFilterEnum.Linear
        };
        AddChild(_paper);
        _ink = new Control { Name = "MapInk", MouseFilter = MouseFilterEnum.Ignore };
        _paper.AddChild(_ink);
        _ink.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _ink.Draw += MarkSheet;
        if (!Inset) _paper.GuiInput += HandlePaper;
        Resized += Layout;
        VisibilityChanged += () => { _panning = false; if (IsVisibleInTree()) Layout(); };
        Layout();
    }

    private void Layout()
    {
        _paper.Size = Size.Max(Vector2.One);
        RedrawSheet();
    }

    internal void ShowSurvey(ExplorationJournal book, TerrainScene terrain, string place, bool resetView)
    {
        if (book == null || !book.HasPosition || !IsVisibleInTree()) return;
        if (!resetView && _notes == book && book.Revision == _revision && place == _place) return;
        bool reset = resetView || _notes != book || _layer != book.Current;
        // The pocket chart follows in short survey steps, not render ticks.
        if (Inset && !reset && _centre.DistanceSquaredTo(book.Pin) < 2.25f &&
            _surveyCount == book.Surface.Count) return;
        if (_terrain != terrain) _relief.Clear();
        _terrain = terrain;
        _notes = book;
        _place = place;
        _layer = book.Current;
        _revision = book.Revision;
        if (reset) { _showSurface=false; _namedRevision = -1; }
        if (reset || Inset) Recenter();
        else RedrawSheet();
    }

    internal void Recenter()
    {
        if (_notes == null) return;
        _centre = _notes.Pin;
        _zoom = Inset ? (Below ? 2.15f : .97f) : (Below ? 8.0f : 3.7f);
        RedrawSheet();
    }

    private void ZoomAt(Vector2 cursor, float amount)
    {
        if (_notes == null) return;
        float previous = _zoom;
        _zoom = Mathf.Clamp(previous * amount, .085f, 17f);
        _centre += (cursor - Origin) * (1/previous - 1/_zoom);
        RedrawSheet();
    }

    internal void ZoomBy(float amount) => ZoomAt(Origin, amount);

    private void HandlePaper(InputEvent input)
    {
        if (_notes == null) return;
        if (input is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Left)
            {
                _panning = b.Pressed && !b.DoubleClick;
                if (b.DoubleClick) Recenter();
            }
            else if (b.Pressed && b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                ZoomAt(b.Position, b.ButtonIndex == MouseButton.WheelUp ? 1.32f : 1/1.32f);
            _paper.AcceptEvent();
        }
        else if (_panning && input is InputEventMouseMotion m)
        {
            // Ignore stale drag events if the mouse was released outside the window.
            _panning = m.ButtonMask.HasFlag(MouseButtonMask.Left);
            if (_panning)
            {
                _centre -= m.Relative / _zoom;
                RedrawSheet();
            }
            _paper.AcceptEvent();
        }
    }

    private void RedrawSheet()
    {
        if (_notes == null || !IsVisibleInTree() || _paper.Size.X < 2 || _paper.Size.Y < 2) return;
        float radius = _terrain.terrain_size * .5f;
        _centre = _centre.Clamp(new Vector2(-radius, -radius), new Vector2(radius, radius));
        PaintSurvey();
        if (LayerSwitch!=null)
        {
            LayerSwitch.Visible = _layer!=Layer.Surface;
            LayerSwitch.Text = Below ? "Surface" : "Cave";
        }
        _plan = Below ? _notes.Chart() : null;
        _wash.SetShaderParameter("has_plan",_plan!=null);
        _plan?.Bind(_wash,_centre-Origin/_zoom,_paper.Size/_zoom,_notes.Player.Y);
        if (!Inset) PlaceNames();
        _ink.QueueRedraw();
    }

    private Vector2 _corner;
    private Vector2I _grid;
    private int _step;
    private int _surveyCount = -1;

    // Rebuild only on demand. The map grid has a margin so a drag generally
    // changes just a UV, not terrain work. No sampling or drawing during play.
    private void PaintSurvey()
    {
        Vector2 size = _paper.Size;
        Vector2 min = _centre - Origin/_zoom;
        Vector2 max = _centre + Origin/_zoom;
        int step = Inset ? 12 : Math.Clamp(Mathf.CeilToInt(9f / _zoom), 3, 26);
        var limit = _corner + (Vector2)(_grid - Vector2I.One * 2) * step;
        if (_surveyCount != _notes.Surface.Count || _step != step ||
            min.X < _corner.X+step || min.Y < _corner.Y+step || max.X > limit.X || max.Y > limit.Y)
        {
            _step = step;
            _corner = ((min / step).Floor() - new Vector2(6,6)) * step;
            _grid = (Vector2I)((max - _corner) / step).Ceil() + new Vector2I(7,7);
            _surveyCount = _notes.Surface.Count;
            BuildRelief();
        }
        Vector2 texel = Vector2.One / (Vector2)_grid;
        _wash.SetShaderParameter("grid_offset", ((min-_corner)/step + Vector2.One*.5f)*texel);
        _wash.SetShaderParameter("grid_span", size*texel/(_zoom*step));
        _wash.SetShaderParameter("grid_step", texel);
        _wash.SetShaderParameter("sheet_size", size);
        _wash.SetShaderParameter("sea_level", _terrain.sea_level);
        _wash.SetShaderParameter("interval", _zoom > 2 ? 2.5f : _zoom > .55f ? 5f : 12f);
        _wash.SetShaderParameter("below", Below);
    }

    private IEnumerable<Vector2I> NearbySurvey()
    {
        // Bound the inset's cost even for an almost fully explored continent.
        if (!Inset || _notes.Surface.Count < 2048) return _notes.Surface;
        return NearbyCells();
    }

    private IEnumerable<Vector2I> NearbyCells()
    {
        const int d = ExplorationJournal.SurfaceStep;
        var min = (Vector2I)((_corner - Vector2.One*56) / d).Floor();
        var max = (Vector2I)((_corner + (Vector2)_grid*_step + Vector2.One*56) / d).Ceil();
        for (int y = min.Y; y <= max.Y; y++)
        for (int x = min.X; x <= max.X; x++)
        {
            Vector2I cell = new(x*d,y*d);
            if (_notes.Surface.Contains(cell)) yield return cell;
        }
    }

    private void BuildRelief()
    {
        int w = _grid.X, h = _grid.Y;
        const float r = ExplorationJournal.Sight;
        float reach = r*1.4f / _step;
        byte[] pixels = new byte[w*h*4];
        foreach (var p in NearbySurvey())
        {
            var v = ((Vector2)p - _corner) / _step;
            if (v.X < -reach || v.Y < -reach || v.X >= w+reach || v.Y >= h+reach) continue;
            int left = Math.Max(0, (int)(v.X-reach)), right = Math.Min(w-1, (int)(v.X+reach));
            int top = Math.Max(0, (int)(v.Y-reach)), bottom = Math.Min(h-1, (int)(v.Y+reach));
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                float d2 = (x-v.X)*(x-v.X) + (y-v.Y)*(y-v.Y);
                int cover = (int)(255f - d2 * (_step*_step*127f/(r*r)));
                int index = (y*w+x)*4 + 1;
                if (cover > pixels[index]) pixels[index] = (byte)cover;
            }
        }

        if (_relief.Count > 49000) _relief.Clear();
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int i = (y*w+x)*4;
            pixels[i+3] = 255;
            if (pixels[i+1] == 0) continue;
            Vector2I at = (Vector2I)_corner + new Vector2I(x*_step, y*_step);
            if (!_relief.TryGetValue(at, out var sample))
            {
                float height = _terrain.sample_height(at.X,at.Y);
                sample = (byte)Math.Clamp(Mathf.RoundToInt(height+30),0,255);
                _relief.Add(at, sample);
            }
            pixels[i] = sample;
        }
        using var image = Image.CreateFromData(w,h,false,Image.Format.Rgba8,pixels);
        var old = _paper.Texture;
        _paper.Texture = ImageTexture.CreateFromImage(image);
        old?.Dispose();
    }
}
