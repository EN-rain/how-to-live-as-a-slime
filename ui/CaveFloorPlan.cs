using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Layer = HowToLiveAsASlime.ExplorationJournal.Layer;

namespace HowToLiveAsASlime;

// Horizontal plan of the actual cave floor, in world coordinates. Two independent
// samples per column retain the ledge above the cave floor. A wall is the absence
// of a traversable face, never a thickened walk or an assumed tunnel between dots.
internal sealed class CaveFloorPlan
{
    private const float Cell = .5f;
    private const int Units = 16;
    private const int Bias = 512;
    private const int Step = 13; // 0.81 m rise across a half-metre cell
    private const int Haze = 168; // 28 m of connected floor, including 6 m of fog
    private const int Fringe = 36;
    private readonly Vector2 _base;
    private readonly int _w, _h, _plane;
    private readonly short[] _floor;
    private readonly byte[] _room;
    private readonly bool[] _entered = new bool[256];
    private readonly Layer _type;
    private readonly byte[] _distance;
    private readonly byte[] _pixels;
    private readonly List<int>[] _wave = new List<int>[Haze+1];
    private readonly List<int> _exposed = new();
    private readonly HashSet<int> _origins = new();
    private readonly HashSet<(int Cell, byte Room)> _frontiers = new();
    private readonly HashSet<Vector3I> _sampled = new();
    private bool _dirty;
    private int _slice = int.MinValue;
    private ImageTexture _texture;
    private static Task<CaveFloorPlan> _crystalBake, _warrenBake;
    private static readonly Vector2[] Steps =
    {
        Vector2.Up, Vector2.Down, Vector2.Left, Vector2.Right,
        new(-1,-1), new(1,-1), new(1,1), new(-1,1)
    };

    private CaveFloorPlan(Layer type, Vector2 minimum, Vector2 maximum)
    {
        _type = type;
        _base = minimum.Floor() - new Vector2(2,2);
        var grid = ((maximum.Ceil() + new Vector2(2,2) - _base) / Cell).Ceil();
        _w = (int)grid.X;
        _h = (int)grid.Y;
        _plane = _w*_h;
        _floor = new short[_plane*2];
        _room = new byte[_plane*2];
        // Fixed layouts cache only their shared geometry; journal instances
        // allocate their own reveal state in the copy constructor.
        if (type != Layer.Catacombs) return;
        _distance = new byte[_plane*2];
        Array.Fill(_distance, byte.MaxValue);
        _pixels = new byte[_plane*4];
        for (int i=0; i<_wave.Length; i++) _wave[i] = new();
    }

    private readonly record struct Chamber(Vector3 Center, Vector2 Radius, float Height);

    // Copy collision faces on the main thread while the loading screen is up.
    // Only value types and managed arrays enter the worker, never a Godot object.
    internal static void Prewarm()
    {
        if (_crystalBake != null) return;
        var rooms = new List<Chamber>();
        foreach (var item in CaveLayout.CHAMBERS)
        {
            var shape = item.Value.AsGodotDictionary();
            rooms.Add(new(shape["c"].AsVector3(),new(shape["rx"].AsSingle(),shape["rz"].AsSingle()),
                shape["h"].AsSingle()));
        }
        var crystal = Read(CaveSystem.CAVE_FLOOR_SHAPE_PATH);
        var warren = Read("res://assets/dungeon/rat_warren_floor_shape.res");
        var delta = WorldLandmarks.RAT_WARREN_OFFSET;
        _crystalBake = Task.Run(() => Bake(Layer.Crystal,crystal,Vector2.Zero,rooms));
        _warrenBake = Task.Run(() => Bake(Layer.Warren,warren,delta,rooms));

        static Vector3[] Read(string path)
        {
            var mesh = GD.Load<ConcavePolygonShape3D>(path);
            if (mesh != null) return mesh.GetFaces();
            GD.PushWarning("No floor collision available for the chart: " + path);
            return Array.Empty<Vector3>();
        }
    }

    internal static CaveFloorPlan Create(Layer type)
    {
        if (type == Layer.Catacombs) return Crypt();
        Prewarm();
        var source = type == Layer.Crystal ? _crystalBake : _warrenBake;
        var baked = source.GetAwaiter().GetResult();
        if (baked == null) return null;
        // Reuse only immutable geometry across returns to the title. Visibility,
        // texture and fog belong to one journal, never another world or profile.
        return new CaveFloorPlan(baked);
    }

    private CaveFloorPlan(CaveFloorPlan basis)
    {
        _base = basis._base;
        _type = basis._type;
        _w = basis._w;
        _h = basis._h;
        _plane = basis._plane;
        _floor = basis._floor;
        _room = basis._room;
        _distance = new byte[_plane*2];
        Array.Fill(_distance,byte.MaxValue);
        _pixels = new byte[_plane*4];
        for (int i=0;i<_wave.Length;i++) _wave[i] = new();
    }

    private static CaveFloorPlan Bake(Layer type, Vector3[] faces, Vector2 shift, List<Chamber> rooms)
    {
        if (faces.Length == 0) return null;
        var lo = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
        var hi = -lo;
        foreach (var p in faces)
        {
            var at = new Vector2(p.X,p.Z);
            lo = lo.Min(at);
            hi = hi.Max(at);
        }
        var map = new CaveFloorPlan(type,lo+shift,hi+shift);
        for (int i = 0; i+2 < faces.Length; i+=3)
        {
            var a=faces[i]; var b=faces[i+1]; var c=faces[i+2];
            // Some ceiling undersides are physics colliders. Do not chart them.
            var normal = (c-a).Cross(b-a);
            if (normal.Y <= 1e-7f || normal.Y*normal.Y < normal.LengthSquared()*.14f) continue;
            Vector3 mid = (a+b+c)/3f;
            if (type == Layer.Crystal)
            {
                if (mid.Y > CaveLayout.ORIGIN.Y+1.5f || CaveLayout.to_local(mid).Z < 0) continue;
            }
            else if (mid.Y > WorldLandmarks.RAT_FORECOURT_Y+1f || mid.Z > WorldLandmarks.RAT_WARREN_BAKED.Y) continue;
            map.Triangle(a,b,c,shift);
        }

        for (int index=0;index<map._floor.Length;index++)
        {
            if (map._floor[index] == 0) continue;
            var at = map.Position(index);
            if (type == Layer.Crystal)
            {
                var local = CaveLayout.to_local(new Vector3(at.X,(map._floor[index]-Bias)/(float)Units,at.Y));
                for (int r=0; r<rooms.Count; r++)
                {
                    var room = rooms[r];
                    var d = local - room.Center;
                    if (d.Y < -3 || d.Y > room.Height*.65f) continue;
                    if ((new Vector2(d.X,d.Z) / room.Radius).LengthSquared() > .78f) continue;
                    map._room[index]=(byte)(r+1);
                    break;
                }
            }
            else
            {
                // Same subregion boundaries as WorldLandmarks.describe_zone.
                var local = at-shift;
                map._room[index] = (byte)(local.Y<215 ? 1 : local.X < -256 ? 2 : local.X > -224 ? 3 : 0);
            }
        }
        return map;
    }

    private Vector2 Position(int i) => _base + new Vector2(i%_w,(i%_plane)/_w)*Cell;

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector2 shift)
    {
        Vector2 origin = (new Vector2(a.X,a.Z)+shift-_base)/Cell;
        Vector2 u = new Vector2(b.X-a.X,b.Z-a.Z)/Cell;
        Vector2 v = new Vector2(c.X-a.X,c.Z-a.Z)/Cell;
        var min = (origin + u.Min(v).Min(Vector2.Zero)).Ceil();
        var max = (origin + u.Max(v).Max(Vector2.Zero)).Floor();
        float det = 1f/u.Cross(v);
        for (int z=(int)min.Y;z<=max.Y;z++)
        for (int x=(int)min.X;x<=max.X;x++)
        {
            var d = new Vector2(x,z)-origin;
            float s = d.Cross(v)*det, t = u.Cross(d)*det;
            if (s<-.0001f || t<-.0001f || s+t>1.0001f) continue;
            Store(z*_w+x,a.Y+s*(b.Y-a.Y)+t*(c.Y-a.Y),0);
        }
    }

    private void Store(int idx, float y, byte room)
    {
        short h = (short)(Mathf.RoundToInt(y*Units)+Bias);
        // The constructed ramp overlaps the flat vestibule for its first metres.
        // Use the upper of the two close floor faces, retaining the room ID.
        if (_type==Layer.Catacombs && room==0 && _floor[idx]!=0 && Math.Abs(_floor[idx]-h)<=2*Units)
        {
            _floor[idx]=Math.Max(_floor[idx],h);
            return;
        }
        if (_floor[idx]!=0 && Math.Abs(_floor[idx]-h)>Step) idx += _plane;
        if (_floor[idx]!=0) return;
        _floor[idx] = h;
        _room[idx] = room;
    }

    // The crypt is generated every session. Consume its actual layout instead
    // of the obsolete, fixed skel_cave_floor_shape.res.
    private static CaveFloorPlan Crypt()
    {
        var rooms = WorldLandmarks.skel_dungeon_rooms;
        if (rooms.Count == 0) return null;
        var map = new CaveFloorPlan(Layer.Catacombs,WorldLandmarks.skel_dungeon_bounds_min,
            WorldLandmarks.skel_dungeon_bounds_max);
        void Fill(Vector2 center, Vector2 axis, float half, float width, float a, float b, byte room)
        {
            var across = axis.Orthogonal();
            var extent = axis.Abs()*half+across.Abs()*width;
            Vector2 low = ((center-extent-map._base)/Cell).Ceil().Max(Vector2.One);
            Vector2 high = ((center+extent-map._base)/Cell).Floor().Min(new Vector2(map._w-2,map._h-2));
            for (int z=(int)low.Y;z<=high.Y;z++)
            for (int x=(int)low.X;x<=high.X;x++)
            {
                int i=z*map._w+x;
                var relative=map.Position(i)-center;
                float along=relative.Dot(axis);
                if (MathF.Abs(along)>half+.001f || MathF.Abs(relative.Dot(across))>width+.001f) continue;
                map.Store(i,Mathf.Lerp(a,b,(along/half+1)*.5f),room);
            }
        }
        byte id=0;
        foreach (var room in rooms)
        {
            var half = room["half"].AsVector2();
            float y = room["floor_y"].AsSingle();
            Fill(room["center"].AsVector2(),Vector2.Right,half.X,half.Y,y,y,++id);
        }
        foreach (var segment in WorldLandmarks.skel_dungeon_corridors)
        {
            var a=segment["a"].AsVector2(); var b=segment["b"].AsVector2();
            Fill((a+b)*.5f,(b-a).Normalized(),a.DistanceTo(b)*.5f,segment["half_w"].AsSingle(),
                segment["y_a"].AsSingle(),segment["y_b"].AsSingle(),0);
        }
        // DungeonCaveBuilder._build_barrow_hillside_portal adds this ramp
        // outside the list of interior corridors.
        Vector2 mouth = WorldLandmarks.SKEL_CAVE_MOUTH;
        const float length = 37;
        Fill(mouth+Vector2.Up*(length*.5f),Vector2.Up,length*.5f,4.9f,
            WorldLandmarks.SKEL_FORECOURT_Y,WorldLandmarks.SKEL_UPPER_Y,0);
        return map;
    }

    // Traversal samples unlock a bounded patch of *connected* floor. Both
    // endpoints of legacy notes are seeds only. No segment is ever rendered.
    internal void Discover(Vector3I p)
    {
        Vector2 at = (new Vector2(p.X,p.Z)-_base)/Cell;
        int x=Mathf.RoundToInt(at.X), z=Mathf.RoundToInt(at.Y);
        if (x<1||x>=_w-1||z<1||z>=_h-1) return;
        int height=p.Y*Units+Bias;
        int start=-1;
        float score=float.PositiveInfinity;
        // A rounded foot sample may be just outside the last walkable triangle.
        for (int iz=Math.Max(z-2,1);iz<=Math.Min(z+2,_h-2);iz++)
        for (int ix=Math.Max(x-2,1);ix<=Math.Min(x+2,_w-2);ix++)
        for (int i=iz*_w+ix;i<_floor.Length;i+=_plane)
        {
            if (_floor[i]==0 || Math.Abs(_floor[i]-height)>3*Units) continue;
            float diff=(_floor[i]-height)/(float)Units;
            float rank=(ix-x)*(ix-x)+(iz-z)*(iz-z)+3f*diff*diff;
            if (rank>=score) continue;
            start=i; score=rank;
        }
        if (start<0) return;
        byte chamber = _room[start];
        bool first = !_entered[chamber];
        _entered[chamber] = true;
        if (!_sampled.Add(new(p.X>>2,p.Y>>1,p.Z>>2)) && !first) return;
        if (!_origins.Add(start)) return;
        if (_distance[start]==255) _exposed.Add(start);
        _distance[start]=0;
        _wave[0].Add(start);
        _dirty=true;
    }

    private int Neighbor(int node, int delta)
    {
        int i=node%_plane+delta;
        int y=_floor[node];
        if (Math.Abs(y-_floor[i])<=Step) return i;
        i+=_plane;
        if (Math.Abs(y-_floor[i])<=Step) return i;
        return -1;
    }

    // Integer chamfer distances propagate through doorways and bends, not
    // across parallel tunnels, diagonal wall corners, or ceilings.
    private void Reveal()
    {
        if (_wave[0].Count==0) return;
        for (int d=0;d<=Haze;d++)
        {
            var wave=_wave[d];
            foreach (int node in wave)
            {
                if (_distance[node]!=d) continue;
                for (int k=0;k<8;k++)
                {
                    int next=d+(k<4 ? 3 : 4);
                    if (next>Haze) break;
                    int a=(int)Steps[k].X, b=(int)Steps[k].Y*_w;
                    int candidate=Neighbor(node,a+b);
                    if (candidate<0 || next>=_distance[candidate]) continue;
                    if (_room[candidate]!=0 && !_entered[_room[candidate]])
                    {
                        _frontiers.Add((node,_room[candidate]));
                        continue;
                    }
                    if (k>=4 && (Neighbor(node,a)<0 || Neighbor(node,b)<0)) continue;
                    if (_distance[candidate]==255) _exposed.Add(candidate);
                    _distance[candidate]=(byte)next;
                    _wave[next].Add(candidate);
                }
            }
            wave.Clear();
        }
    }

    private float RadiusY => _type switch { Layer.Catacombs => 3.6f, Layer.Warren => 4.1f, _ => 7f };

    private static readonly Lazy<(Vector3 center, Vector2 extent, float y)[]> Pools = new(() =>
    {
        var result = new (Vector3,Vector2,float)[2];
        int i=0;
        foreach (var lake in new[]{CaveLayout.POOL,CaveLayout.UNDERGROUND_LAKE})
            result[i++] = (lake["c"].AsVector3(),
                new Vector2(lake["rx"].AsSingle(),lake["rz"].AsSingle()),lake["water_y"].AsSingle());
        return result;
    });

    private bool Water(Vector2 xz, float y)
    {
        if (_type==Layer.Warren)
        {
            // Same water planes as TerritoryBuilder: vault, west pool and moat.
            var p=xz-WorldLandmarks.RAT_WARREN_OFFSET;
            return (y<13.35f && ((MathF.Abs(p.X+240)<=18f && MathF.Abs(p.Y-244)<=14f) ||
                                (MathF.Abs(p.X+276)<=15f && MathF.Abs(p.Y-243.5f)<=16f))) ||
                   (y<9.2f && MathF.Abs(p.X+258.5f)<=5.75f && MathF.Abs(p.Y-193.5f)<=14f);
        }
        if (_type!=Layer.Crystal) return false;
        Vector3 local = CaveLayout.to_local(new(xz.X,y,xz.Y));
        foreach (var basin in Pools.Value)
        {
            if (y>=basin.y) continue;
            var site=new Vector2(local.X-basin.center.X,local.Z-basin.center.Z)/basin.extent;
            float radius=site.Length();
            if (basin.y<10 && radius<1.45f) radius/=CaveLayout.lake_shore_radius_scale(site.Angle());
            if (radius<=1) return true;
        }
        return false;
    }

    internal bool SameLevel(Vector3 p) => MathF.Abs(p.Y-_slice) <= RadiusY;

    private void Upload(float currentY)
    {
        int slice = Mathf.RoundToInt(currentY);
        if (!_dirty && _slice==slice) return;
        _slice=slice;
        _dirty=false;
        Reveal();
        Array.Clear(_pixels);
        foreach(int node in _exposed)
        {
            float y = (_floor[node]-Bias)/(float)Units;
            int offset = (node%_plane)*4;
            float dy = MathF.Abs(slice-y);
            if (dy>RadiusY) continue;
            if (_pixels[offset]>0 && MathF.Abs(_pixels[offset+1]/5f-slice)<=dy) continue;
            _pixels[offset]=255;
            _pixels[offset+1]=(byte)Math.Clamp(Mathf.RoundToInt(y*5),0,255);
            _pixels[offset+2]=(byte)(Water(Position(node),y)?255:0);
            float fog = Mathf.Clamp((Haze-_distance[node])/(float)Fringe,0,1);
            _pixels[offset+3]=(byte)(255f*fog*Mathf.Clamp(RadiusY-dy+.1f,0,1));
        }
        // Fade at entrances into unexplored chambers. A discovery limit is
        // not a rock wall. Do not paint over a different floor at the same XZ.
        _frontiers.RemoveWhere(edge=>_entered[edge.Room]);
        const int reach = 9;
        foreach (var edge in _frontiers)
        {
            int here=edge.Cell;
            if (MathF.Abs((_floor[here]-Bias)/(float)Units-slice)>RadiusY) continue;
            int cx=here%_w, cz=(here%_plane)/_w;
            for (int z=Math.Max(0,cz-reach);z<=Math.Min(cz+reach,_h-1);z++)
            for (int x=Math.Max(0,cx-reach);x<=Math.Min(cx+reach,_w-1);x++)
            {
                int d2=(x-cx)*(x-cx)+(z-cz)*(z-cz);
                if (d2>=reach*reach) continue;
                int offset=(z*_w+x)*4;
                if (_pixels[offset+3]==0 || MathF.Abs(_pixels[offset+1]/5f-(_floor[here]-Bias)/(float)Units)>2.5f) continue;
                _pixels[offset+3]=(byte)Math.Min(_pixels[offset+3],255*d2/(reach*reach));
            }
        }
        using var image=Image.CreateFromData(_w,_h,false,Image.Format.Rgba8,_pixels);
        if (_texture==null) _texture=ImageTexture.CreateFromImage(image);
        else _texture.Update(image);
    }

    internal void Bind(ShaderMaterial paper, Vector2 min, Vector2 span, float y)
    {
        Upload(y);
        var step=Vector2.One/new Vector2(_w,_h);
        paper.SetShaderParameter("floor_plan",_texture);
        paper.SetShaderParameter("floor_offset",((min-_base)/Cell+Vector2.One*.5f)*step);
        paper.SetShaderParameter("floor_span",span/Cell*step);
        paper.SetShaderParameter("floor_step",step);
    }
}
