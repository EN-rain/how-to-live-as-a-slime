using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

public partial class VillageNavGraph
{
    // Outside the square we keep the portals, roads and pier graph. Its
    // long chords cut right through the new rows of stalls in the square.
    // Refine only that last block, against the *baked* physical footprints.
    private const int Half = 60, Size = 2 * Half + 1;
    private const float Cell = .4f;
    private readonly byte[] _market = new byte[Size * Size];
    private AStarGrid2D _lanes;
    private Vector2 SouthWest => _center_xz - new Vector2(Half * Cell, Half * Cell);
    internal bool InMarket(Vector2 p) => _lanes != null &&
        Mathf.Abs(p.X - _center_xz.X) <= Half * Cell && Mathf.Abs(p.Y - _center_xz.Y) <= Half * Cell;
    private static int Index(int i, int j) => i + j * Size;
    private static bool Within(int i, int j) => (uint)i < Size && (uint)j < Size;
    private Vector2I CellAt(Vector2 pos)
    {
        var uv = (pos - SouthWest) / Cell;
        return new Vector2I(Mathf.RoundToInt(uv.X), Mathf.RoundToInt(uv.Y));
    }

    private void BuildMarketLanes(Node village)
    {
        _lanes?.Dispose();
        _lanes = null;
        System.Array.Clear(_market);
        var solids = village?.GetNodeOrNull<StaticBody3D>("VillageColliders");
        if (solids == null) return;
        _lanes = new AStarGrid2D
        {
            Region = new Rect2I(0,0,Size,Size),
            CellSize = Vector2.One * Cell,
            Offset = SouthWest,
            DiagonalMode = AStarGrid2D.DiagonalModeEnum.OnlyIfNoObstacles
        };
        _lanes.Update();
        foreach (Node child in solids.GetChildren())
        {
            if (child is not CollisionShape3D shape || shape.Disabled) continue;
            var tx = shape.GlobalTransform;
            Vector2 center = new(tx.Origin.X, tx.Origin.Z);
            if (Mathf.Abs(center.X - _center_xz.X) > 22f || Mathf.Abs(center.Y - _center_xz.Y) > 22f)
                continue;
            Vector2 extents;
            float height;
            var outline = shape.Shape;
            if (outline is BoxShape3D box)
            {
                extents = new Vector2(box.Size.X,box.Size.Z)*.5f;
                height = box.Size.Y;
            }
            else if (outline is CylinderShape3D drum)
            {
                extents = new Vector2(drum.Radius,drum.Radius);
                height = drum.Height;
            }
            else continue;
            float y = tx.Origin.Y - VillageBuilder.VILLAGE_CENTER.Y;
            if (y + height*.5f < .5f || y - height*.5f > 2f) continue;
            var u = new Vector2(tx.Basis.X.X, tx.Basis.X.Z).Normalized();
            var v = u.Orthogonal();
            int cells = Mathf.CeilToInt((extents.Length()+1f) / Cell);
            Vector2I pivot = CellAt(center);
            for (int i = pivot.X - cells; i <= pivot.X + cells; i++)
            for (int j = pivot.Y - cells; j <= pivot.Y + cells; j++)
            {
                if (!Within(i,j)) continue;
                var delta = SouthWest + new Vector2(i,j)*Cell - center;
                var distance = outline is CylinderShape3D
                    ? delta.Length() - extents.X
                    : (new Vector2(Mathf.Abs(u.Dot(delta)),Mathf.Abs(v.Dot(delta))) - extents)
                        .Max(Vector2.Zero).Length();
                if (distance > .96f) continue;
                // The wider navigation margin gives priority to passing trade.
                // The narrower one still applies during separation and knockback.
                int index = Index(i,j);
                if (distance < .68f) _market[index] = 2;
                else if (_market[index] == 0) _market[index] = 1;
                _lanes.SetPointSolid(new(i,j));
            }
        }
    }

    private bool Blocked(Vector2 p, byte threshold)
    {
        var cell = CellAt(p);
        return Within(cell.X,cell.Y) && _market[Index(cell.X, cell.Y)] >= threshold;
    }

    private bool Clear(Vector2 from, Vector2 to, byte threshold)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(from.DistanceTo(to) / (Cell * .48f)));
        for (int i=1;i<=n;i++)
            if (Blocked(from.Lerp(to, i/(float)n), threshold)) return false;
        return true;
    }

    internal Vector2 MarketFooting(Vector2 p)
    {
        if (!InMarket(p) || !Blocked(p,1)) return p;
        var cell = CellAt(p);
        var best = p; float distance = float.PositiveInfinity;
        for(int i=cell.X-10;i<=cell.X+10;i++)
        for(int j=cell.Y-10;j<=cell.Y+10;j++)
        {
            if (!Within(i,j) || _market[Index(i,j)]!=0) continue;
            var candidate = SouthWest + new Vector2(i,j)*Cell;
            var d = candidate.DistanceSquaredTo(p);
            if (d < distance) { best = candidate; distance = d; }
        }
        return best;
    }

    internal Vector2 MarketStep(Vector2 from, Vector2 next)
    {
        if (!InMarket(from) || Clear(from,next,2)) return next;
        var x = new Vector2(next.X, from.Y);
        var z = new Vector2(from.X, next.Y);
        if (Clear(from,x,2) && x != from) return x;
        return Clear(from,z,2) ? z : from;
    }

    private void AcrossMarket(List<Vector2> result, Vector2 from, Vector2 to)
    {
        if (!InMarket(from) || !InMarket(to)) { result.Add(to); return; }
        var start = MarketFooting(from); var end = MarketFooting(to);
        if (Clear(start,end,1)) { result.Add(end); return; }
        var path = _lanes.GetPointPath(CellAt(start),CellAt(end),true);
        if (path.Length == 0) { result.Add(start); return; }
        // Pull straight lines across clear cobbles rather than following
        // each cell with a sequence of little 45-degree body turns.
        for(int i=1;i<path.Length;i++)
        {
            if (Clear(start,path[i],1)) continue;
            start = path[i-1];
            result.Add(start);
        }
        result.Add(Clear(start,end,1) ? end : path[^1]);
    }
}
