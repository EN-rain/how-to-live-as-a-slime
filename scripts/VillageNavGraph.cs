using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class VillageNavGraph : RefCounted
{
    public AStar2D astar = new AStar2D();
    public Vector2 _center_xz = new Vector2(590.0f, 2200.0f);
    public List<int> _gate_out_ids = new List<int>();
    public List<int> _gate_in_ids = new List<int>();
    public List<int> _plaza_ids = new List<int>();
    public List<int> _ring_ids = new List<int>();
    public List<GDict> _stall_spots = new List<GDict>();
    public List<GDict> _social_spots = new List<GDict>();
    public List<Vector2> _guard_posts = new List<Vector2>();
    public List<Vector2> _shelter_spots = new List<Vector2>();
    public List<Vector2> _fisherman_route = new List<Vector2>();
    public List<Vector2> _paddock_spots = new List<Vector2>();
    public int _next_id = 1;

    public void build(Node village_root)
    {
        astar.Clear();
        BuildMarketLanes(village_root);
        _next_id = 1;
        _gate_out_ids.Clear();
        _gate_in_ids.Clear();
        _plaza_ids.Clear();
        _ring_ids.Clear();
        _stall_spots.Clear();
        _social_spots.Clear();
        _guard_posts.Clear();
        _shelter_spots.Clear();
        _fisherman_route.Clear();
        _paddock_spots.Clear();
        int p_n = _add_pt(_off(0.0f, -7.0f));
        int p_s = _add_pt(_off(0.0f, 7.0f));
        int p_w = _add_pt(_off(-7.0f, 0.0f));
        int p_e = _add_pt(_off(7.0f, 0.0f));
        int p_nw = _add_pt(_off(-15.5f, -15.5f));
        int p_ne = _add_pt(_off(15.5f, -15.5f));
        int p_sw = _add_pt(_off(-15.5f, 15.5f));
        int p_se = _add_pt(_off(15.5f, 15.5f));
        _plaza_ids = new List<int> { p_n, p_s, p_w, p_e, p_nw, p_ne, p_sw, p_se };
        _connect_chain(new List<int> { p_n, p_ne, p_e, p_se, p_s, p_sw, p_w, p_nw }, true);
        _connect(p_n, p_nw);
        _connect(p_e, p_ne);
        _connect(p_s, p_se);
        _connect(p_w, p_sw);
        int r_n = _add_pt(_off(0.0f, -32.0f));
        int r_s = _add_pt(_off(0.0f, 32.0f));
        int r_w = _add_pt(_off(-36.0f, 0.0f));
        int r_e = _add_pt(_off(36.0f, 0.0f));
        int r_nw = _add_pt(_off(-36.0f, -32.0f));
        int r_ne = _add_pt(_off(36.0f, -32.0f));
        int r_sw = _add_pt(_off(-36.0f, 32.0f));
        int r_se = _add_pt(_off(36.0f, 32.0f));
        _ring_ids = new List<int> { r_n, r_ne, r_e, r_se, r_s, r_sw, r_w, r_nw };
        _connect_chain(_ring_ids, true);
        _connect(p_n, r_n);
        _connect(p_s, r_s);
        _connect(p_w, r_w);
        _connect(p_e, r_e);
        _connect(p_nw, r_nw);
        _connect(p_ne, r_ne);
        _connect(p_sw, r_sw);
        _connect(p_se, r_se);
        GArray gates = new GArray { new GDict { { "in", new Vector2(0.0f, -45.0f) }, { "gate", new Vector2(0.0f, -52.5f) }, { "out", new Vector2(0.0f, -70.0f) }, { "ring", r_n } }, new GDict { { "in", new Vector2(0.0f, 45.0f) }, { "gate", new Vector2(0.0f, 52.5f) }, { "out", new Vector2(0.0f, 68.0f) }, { "ring", r_s } }, new GDict { { "in", new Vector2(-49.0f, 0.0f) }, { "gate", new Vector2(-58.5f, 0.0f) }, { "out", new Vector2(-76.0f, 0.0f) }, { "ring", r_w } }, new GDict { { "in", new Vector2(49.0f, 0.0f) }, { "gate", new Vector2(58.5f, 0.0f) }, { "out", new Vector2(76.0f, 0.0f) }, { "ring", r_e } } };
        foreach (Variant g in gates)
        {
            int gin = _add_pt(_off_v(VVec2(VDict(g)["in"])));
            int gmid = _add_pt(_off_v(VVec2(VDict(g)["gate"])));
            int gout = _add_pt(_off_v(VVec2(VDict(g)["out"])));
            _connect(VInt(VDict(g)["ring"]), gin);
            _connect(gin, gmid);
            _connect(gmid, gout);
            _gate_in_ids.Add(gin);
            _gate_out_ids.Add(gout);
            _guard_posts.Add(_off_v(VVec2(VDict(g)["gate"])));
            _shelter_spots.Add(_off_v(VVec2(VDict(g)["gate"])));
        }
        int out_nw = _add_pt(_off(-74.0f, -64.0f));
        int out_ne = _add_pt(_off(74.0f, -64.0f));
        int out_sw = _add_pt(_off(-74.0f, 66.0f));
        int out_se = _add_pt(_off(74.0f, 66.0f));
        _connect_chain(new List<int> { _gate_out_ids[0], out_ne, _gate_out_ids[3], out_se, _gate_out_ids[1], out_sw, _gate_out_ids[2], out_nw }, true);
        _guard_posts.AddRange(new Vector2[] { _off(0.0f, -14.0f), _off(0.0f, 14.0f), _off(-36.0f, 0.0f), _off(36.0f, 0.0f), _off(-36.0f, -32.0f), _off(36.0f, 32.0f) });
        _paddock_spots = new List<Vector2> { _off(-44.0f, 68.0f), _off(44.0f, 68.0f), _off(-78.0f, -28.0f), _off(78.0f, -28.0f), _off(-32.0f, -72.0f), _off(32.0f, -72.0f) };
        GArray stalls = new GArray { new GDict { { "pos", _off(-10.4f, -8.6f) }, { "yaw", (PI * 0.5f) } }, new GDict { { "pos", _off(-10.4f, -4.6f) }, { "yaw", (PI * 0.5f) } }, new GDict { { "pos", _off(-10.4f, 4.6f) }, { "yaw", (PI * 0.5f) } }, new GDict { { "pos", _off(10.4f, -4.6f) }, { "yaw", (-PI * 0.5f) } }, new GDict { { "pos", _off(10.4f, 4.6f) }, { "yaw", (-PI * 0.5f) } }, new GDict { { "pos", _off(10.4f, -8.6f) }, { "yaw", (-PI * 0.5f) } } };
        foreach (Variant st in stalls)
        {
            _stall_spots.Add(VDict(st));
            _shelter_spots.Add(VVec2(VDict(st)["pos"]));
        }
        _social_spots = new List<GDict> { new GDict { { "pos", _off(-6.3f, -8.6f) }, { "yaw", (-PI * 0.5f) }, { "anim", "Interact" } }, new GDict { { "pos", _off(-6.3f, -4.6f) }, { "yaw", (-PI * 0.5f) }, { "anim", "Cheer" } }, new GDict { { "pos", _off(-6.3f, 4.6f) }, { "yaw", (-PI * 0.5f) }, { "anim", "PickUp" } }, new GDict { { "pos", _off(6.3f, -8.6f) }, { "yaw", (PI * 0.5f) }, { "anim", "Interact" } }, new GDict { { "pos", _off(6.3f, -4.6f) }, { "yaw", (PI * 0.5f) }, { "anim", "Use_Item" } }, new GDict { { "pos", _off(6.3f, 4.6f) }, { "yaw", (PI * 0.5f) }, { "anim", "Cheer" } }, new GDict { { "pos", _off(-2.8f, 2.8f) }, { "yaw", -0.8f }, { "anim", "Cheer" } }, new GDict { { "pos", _off(2.8f, -2.8f) }, { "yaw", 2.3f }, { "anim", "Interact" } }, new GDict { { "pos", _off(0.0f, 3.2f) }, { "yaw", 0.1f }, { "anim", "PickUp" } }, new GDict { { "pos", _off(-13.1f, -9.8f) }, { "yaw", (-PI * 0.5f) }, { "anim", "Sit_Chair_Idle" } }, new GDict { { "pos", _off(-13.1f, -5.8f) }, { "yaw", (-PI * 0.5f) }, { "anim", "Use_Item" } }, new GDict { { "pos", _off(-13.1f, 6.2f) }, { "yaw", (-PI * 0.5f) }, { "anim", "Sit_Chair_Idle" } }, new GDict { { "pos", _off(-5.2f, -13.8f) }, { "yaw", 0.2f }, { "anim", "Use_Item" } }, new GDict { { "pos", _off(7.5f, 14.2f) }, { "yaw", -0.6f }, { "anim", "Interact" } } };
        _shelter_spots.AddRange(new Vector2[] { _off(-14.0f, -21.0f), _off(16.0f, -22.0f), _off(25.0f, 12.0f), _off(-25.0f, 12.0f) });
        Vector2 shore_xy = (_center_xz + new Vector2(240.0f, 210.0f));
        Vector2 cottage_xy = (_center_xz + new Vector2(200.0f, 180.0f));
        float dock_yaw = 0.72f;
        if (((village_root != null) && village_root.HasMeta("dock_shore_xy")))
        {
            shore_xy = VVec2(village_root.GetMeta("dock_shore_xy"));
            cottage_xy = VVec2(village_root.GetMeta("dock_cottage_xy"));
            dock_yaw = VFloat(village_root.GetMeta("dock_yaw", 0.72f));
        }
        Vector2 fwd_dock = new Vector2(sin(dock_yaw), cos(dock_yaw)).Normalized();
        Vector2 gate_s_xz = _off(0.0f, 55.0f);
        Vector2 entry_xz = (shore_xy - (fwd_dock * 10.35f));
        Vector2 ctrl_xz = (entry_xz - (fwd_dock * 64.0f));
        int prev_pier_id = _gate_out_ids[1];
        foreach (Variant _it1 in new GArray { 0.25f, 0.50f, 0.75f, 1.0f })
        {
            float t_step = VFloat(_it1);
            float omt = (1.0f - t_step);
            Vector2 pt = ((((omt * omt) * gate_s_xz) + (((2.0f * omt) * t_step) * ctrl_xz)) + ((t_step * t_step) * entry_xz));
            int pid = _add_pt(pt);
            _connect(prev_pier_id, pid);
            _fisherman_route.Add(pt);
            prev_pier_id = pid;
        }
        Vector2 wharf_pt = (shore_xy - (fwd_dock * 6.0f));
        Vector2 pier_end_pt = (shore_xy + (fwd_dock * 18.8f));
        Vector2 cottage_pt = (cottage_xy - (new Vector2(-fwd_dock.Y, fwd_dock.X) * 3.8f));
        int wid = _add_pt(wharf_pt);
        int peid = _add_pt(pier_end_pt);
        int cid = _add_pt(cottage_pt);
        _connect(prev_pier_id, wid);
        _connect(wid, peid);
        _connect(prev_pier_id, cid);
        _fisherman_route.AddRange(new Vector2[] { wharf_pt, pier_end_pt, wharf_pt, cottage_pt });
        Vector2 pier_shelter = (pier_end_pt - (new Vector2(-fwd_dock.Y, fwd_dock.X) * 2.5f));
        _shelter_spots.Add(pier_shelter);
        _shelter_spots.Add(cottage_pt);
    }

    public Vector2 _off(float dx, float dz)
    {
        return (_center_xz + (new Vector2(dx, dz) * VillageBuilder.V_SCALE));
    }

    public Vector2 _off_v(Vector2 v)
    {
        return (_center_xz + (v * VillageBuilder.V_SCALE));
    }

    public int _add_pt(Vector2 pos)
    {
        int id = _next_id;
        _next_id += 1;
        astar.AddPoint(id, pos);
        return id;
    }

    public void _connect(int a, int b)
    {
        if ((((a > 0) && (b > 0)) && (a != b)))
        {
            astar.ConnectPoints(a, b, true);
        }
    }

    public void _connect_chain(List<int> ids, bool closed)
    {
        for (int i = 0; i < (ids.Count - 1); i++)
        {
            _connect(ids[i], ids[(i + 1)]);
        }
        if ((closed && (ids.Count > 2)))
        {
            _connect(ids[(ids.Count - 1)], ids[0]);
        }
    }

    public bool is_inside_village(Vector2 pos_xz)
    {
        Vector2 rel = (pos_xz - _center_xz);
        return ((absf(rel.X) < 88.0f) && (absf(rel.Y) < 79.0f));
    }

    public Vector2[] compute_path_2d(Vector2 from_xz, Vector2 to_xz)
    {
        if ((!(is_inside_village(from_xz)) && !(is_inside_village(to_xz))))
        {
            Vector2 direct = from_xz.Lerp(to_xz, 0.5f);
            if (!(is_inside_village(direct)))
            {
                return new Vector2[] { to_xz };
            }
        }
        if (InMarket(from_xz) && InMarket(to_xz))
        {
            var local = new List<Vector2>(5);
            AcrossMarket(local, from_xz, to_xz);
            return local.ToArray();
        }
        long id_a = astar.GetClosestPoint(from_xz);
        long id_b = astar.GetClosestPoint(to_xz);
        if (((id_a == -1) || (id_b == -1)))
        {
            return new Vector2[] { to_xz };
        }
        Vector2[] pts = astar.GetPointPath(id_a, id_b);
        if ((pts == null || pts.Length == 0))
        {
            return new Vector2[] { to_xz };
        }
        if (_lanes == null) return AppendArray(pts, to_xz);
        var walk = new List<Vector2>(pts.Length + 3);
        var last = from_xz;
        foreach (Vector2 point in pts)
        {
            AcrossMarket(walk, last, point);
            last = walk[^1];
        }
        AcrossMarket(walk, last, to_xz);
        return walk.ToArray();
    }

    public Vector2 get_nearest_shelter(Vector2 from_xz)
    {
        Vector2 best = _center_xz;
        float best_d = INF;
        foreach (Vector2 s in _shelter_spots)
        {
            float d = from_xz.DistanceSquaredTo(s);
            if ((d < best_d))
            {
                best_d = d;
                best = s;
            }
        }
        return best;
    }

    public List<Vector2> get_guard_posts()
    {
        return _guard_posts;
    }

    public List<GDict> get_stall_spots()
    {
        return _stall_spots;
    }

    public List<GDict> get_social_spots()
    {
        return _social_spots;
    }

    public List<Vector2> get_fisherman_route()
    {
        return _fisherman_route;
    }

    public List<Vector2> get_paddock_spots()
    {
        return _paddock_spots;
    }

    public List<Vector2> get_gate_approaches()
    {
        List<Vector2> @out = new List<Vector2>();
        foreach (int gid in _gate_out_ids)
        {
            @out.Add(astar.GetPointPosition(gid));
        }
        return @out;
    }
}
