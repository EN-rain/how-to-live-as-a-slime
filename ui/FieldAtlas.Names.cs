using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Layer = HowToLiveAsASlime.ExplorationJournal.Layer;

namespace HowToLiveAsASlime;

internal partial class FieldAtlas
{
    // Name the ink the player actually laid down, never a list of destinations.
    // Each name keeps its own surveyed anchors so it cannot follow the camera
    // into unexplored paper, or jump between disconnected parts of a cave.
    private sealed class Area
    {
        public readonly string Name;
        public readonly bool Minor;
        public readonly List<Vector2> Marks = new();
        public Vector2 Sum;
        public Area(string name, bool minor) { Name = name; Minor = minor; }
        public void Add(Vector2 mark) { Sum += mark; Marks.Add(mark); }
    }

    private readonly Dictionary<string, Area> _areas = new();
    private readonly List<Label> _words = new();
    private readonly List<Rect2> _reserved = new();
    private int _namedRevision = -1;
    private ExplorationJournal _namedBook;
    private static Font _lettering;
    private static Font Lettering => _lettering ??= new SystemFont
    {
        FontNames = new[] { "Palatino Linotype", "Book Antiqua", "Georgia", "Liberation Serif", "serif" },
        FontWeight = 600, FontItalic = true
    };

    private readonly record struct Chamber(string Name, Vector3 Center, Vector2 Radius, float Height);
    private static readonly Lazy<List<Chamber>> CrystalRooms = new(() =>
    {
        var rooms = new List<Chamber>();
        foreach (var pair in CaveLayout.CHAMBERS)
        {
            var data = pair.Value.AsGodotDictionary();
            string title = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(pair.Key.AsString().Replace('_',' '));
            rooms.Add(new(title, data["c"].AsVector3(),
                new(data["rx"].AsSingle(), data["rz"].AsSingle()), data["h"].AsSingle()));
        }
        return rooms;
    });

    private void GatherNames()
    {
        if (_namedBook == _notes && _namedRevision == _revision) return;
        _namedBook = _notes;
        _namedRevision = _revision;
        _areas.Clear();
        var forest = _terrain.get_webwood_center();

        void Mark(string name, Vector2 at, bool minor = false)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            if (!_areas.TryGetValue(name, out var area)) _areas[name] = area = new(name, minor);
            area.Add(at);
        }

        if (!Below)
        {
            // Only the centre of a visited cell may name a region. The 40 m
            // wash around it is visual context, not proof of a second visit.
            foreach (var cell in _notes.Surface)
            {
                var point = new Vector3(cell.X, 0, cell.Y);
                point.Y = _terrain.sample_height(cell.X,cell.Y);
                string zone = WorldLandmarks.describe_zone(point, point.Y, forest);
                // The crypt forecourt can also identify itself as the descent.
                // Do not leak its underground room name to a surface visitor.
                if (zone.StartsWith("Skeleton Catacombs",StringComparison.Ordinal)) continue;
                Mark(zone.Split('·')[0].Trim(), cell);
            }
            return;
        }

        foreach (var part in _notes.Walked)
        {
            Vector3 foot = ((Vector3)part.From + (Vector3)part.To) * .5f;
            if (_plan==null || !_plan.SameLevel(foot)) continue;
            Vector2 at = new(foot.X,foot.Z);
            if (_layer == Layer.Crystal)
            {
                Mark("Crystal Cave", at);
                var local = CaveLayout.to_local(foot);
                foreach (var chamber in CrystalRooms.Value)
                {
                    var delta = local - chamber.Center;
                    var normal = new Vector2(delta.X,delta.Z) / chamber.Radius;
                    // A tunnel on another level, or passing near the perimeter,
                    // doesn't discover the chamber.
                    if (normal.LengthSquared() > .78f || delta.Y < -3 || delta.Y > chamber.Height*.65f) continue;
                    Mark(chamber.Name, at, true);
                    break;
                }
            }
            else
            {
                string cave = _layer == Layer.Warren ? "Rat Warren" : "Skeleton Catacombs";
                Mark(cave,at);
                string zone = WorldLandmarks.describe_zone(foot,_terrain.sample_height(at.X,at.Y),forest);
                if (zone.StartsWith(cave + " · ",StringComparison.Ordinal))
                    Mark(zone[(cave.Length + 3)..],at,true);
            }
        }
    }

    private void PlaceNames()
    {
        foreach (var word in _words) word.Visible = false;
        Vector2 size = _paper.Size;
        if (size.X < 210 || size.Y < 164) return;
        GatherNames();
        Vector2 player = Project(_notes.Pin);
        Vector2 edgePin = player.Clamp(Vector2.One*24,size-Vector2.One*24);
        var bounds = new Rect2(Vector2.One*14,size-Vector2.One*28);
        _reserved.Clear();
        _reserved.Add(new Rect2(edgePin-Vector2.One*24,Vector2.One*48)); // slime / arrow
        _reserved.Add(new Rect2(0,0,109,115));                         // compass
        _reserved.Add(new Rect2(size.X-246,0,246,68));                 // layer and close
        _reserved.Add(new Rect2(0,size.Y-58,196,58));                  // scale
        _reserved.Add(new Rect2(size.X-245,size.Y-70,245,70));         // navigation

        var candidates = new List<(Area area, Vector2 anchor, float rank)>();
        foreach (var area in _areas.Values)
        {
            if (area.Minor && _zoom < 2f) continue;
            // A centroid could be outside an L-shaped walk. Snap it to a real
            // visible survey mark, not the centre of the bounding box.
            Vector2 mean = area.Sum / area.Marks.Count;
            Vector2 anchor = default;
            float best = float.PositiveInfinity;
            foreach (var mark in area.Marks)
            {
                float distance = mark.DistanceSquaredTo(mean);
                if (distance >= best) continue;
                var projected = Project(mark);
                if (!bounds.HasPoint(projected)) continue;
                anchor = projected;
                best = distance;
            }
            if (float.IsInfinity(best)) continue;
            candidates.Add((area, anchor, (area.Minor ? 10000f : 0) + anchor.DistanceTo(player)));
        }
        candidates.Sort((a,b) => a.rank.CompareTo(b.rank));
        int used = 0;
        foreach (var (area,anchor,_) in candidates)
        {
            int em = area.Minor ? 18 : Below ? 26 : 23;
            if (_zoom < 1 || size.Y < 360) em -= 3;
            float maxWidth = Mathf.Min(298f,size.X*.50f);
            while (em > 14 && Lettering.GetStringSize(area.Name,fontSize:em).X > maxWidth) em--;
            var box = Lettering.GetStringSize(area.Name,fontSize:em).Ceil() + new Vector2(14,10);
            if (!FindSpace(anchor,box,bounds,area.Minor,out var rect)) continue;
            _reserved.Add(rect.Grow(8));
            if (used == _words.Count)
            {
                var next = new Label
                {
                    Name = $"AreaName{used}", MouseFilter = MouseFilterEnum.Ignore,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
                };
                next.AddThemeFontOverride("font",Lettering);
                _ink.AddChild(next);
                _words.Add(next);
            }
            var word = _words[used++];
            word.Text = area.Name;
            word.AddThemeFontSizeOverride("font_size",em);
            word.AddThemeConstantOverride("outline_size",4);
            word.AddThemeColorOverride("font_outline_color",Below ? new Color("10282c") : new Color("f3e4bddb"));
            word.AddThemeColorOverride("font_color", Below ? (area.Minor ? new Color("adf8e7") : Ivory) : new Color("273f32"));
            word.Position = rect.Position.Round();
            word.Size = box;
            word.Visible = true;
        }
    }

    private bool FindSpace(Vector2 at, Vector2 box, Rect2 bounds, bool minor, out Rect2 rect)
    {
        // Set names over their area without obscuring the player or map controls.
        float x = (box.X*.5f+30) * (minor ? -1 : 1);
        float y = box.Y*.5f+28;
        Span<Vector2> offsets = stackalloc Vector2[] {
            new(0,-y), new(0,y), new(x,0), new(-x,0),
            new(x,-y), new(-x,y), new(x,y), new(-x,-y),
            new(0,-2*y), new(0,2*y), new(x,2*y), new(-x,-2*y)
        };
        // Centre cave names on the surveyed floor first, with the room
        // and cave on different sides of the pin when it is in the way.
        for (int i=Below ? -1 : 0;i<offsets.Length;i++)
        {
            int index = Below && minor && i is 0 or 1 ? 1-i : i;
            var centre = index < 0 ? at : at+offsets[index];
            rect = new Rect2(centre-box*.5f,box);
            if (!bounds.Encloses(rect)) continue;
            bool busy = false;
            foreach (var taken in _reserved)
                if (taken.Intersects(rect)) { busy=true; break; }
            if (!busy) return true;
        }
        rect = default;
        return false;
    }
}
