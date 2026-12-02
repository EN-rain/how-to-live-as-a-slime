using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

public partial class BakeCave : SceneTree
{
    public const float VOXEL = 0.80f;
    public const int BRICK = 4;
    public const float U_MIN = -220.0f;
    public const float U_MAX = 74.0f;
    public const float Y_MIN = -1.0f;
    public const float Y_MAX = 66.0f;
    public const float S_MIN = -34.0f;
    public const float S_MAX = 240.0f;
    public const string BAKE_CACHE_PATH = "res://.godot/cave_bake_cache.bin";

    public BakeCave()
    {
        print("=== Starting Offline SDF + Surface-Nets Cave Bake ===");
        ulong t0 = Time.GetTicksMsec();
        DirAccess.MakeDirRecursiveAbsolute("res://terrain/cave");
        DirAccess.MakeDirRecursiveAbsolute("res://.godot");
        bool force_full = false;
        bool has_region = false;
        float reg_u0 = U_MIN;
        float reg_s0 = S_MIN;
        float reg_u1 = U_MAX;
        float reg_s1 = S_MAX;
        string[] all_args = OS.GetCmdlineArgs();
        all_args = AppendRange<string>(all_args, OS.GetCmdlineUserArgs());
        foreach (string arg in all_args)
        {
            if ((arg == "--full"))
            {
                force_full = true;
            }
            else if ((arg == "--region=lake"))
            {
                has_region = true;
                reg_u0 = -76.0f;
                reg_s0 = 122.0f;
                reg_u1 = 74.0f;
                reg_s1 = 240.0f;
            }
            else if (arg.StartsWith("--region="))
            {
                string[] parts = arg.Substring(9).Split(",");
                if ((parts.Length == 4))
                {
                    has_region = true;
                    reg_u0 = float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
                    reg_s0 = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
                    reg_u1 = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                    reg_s1 = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                }
            }
        }
        CaveBakeConfig bake_cfg = null;
        if (ResourceLoader.Exists("res://terrain/cave/default_bake_config.tres"))
        {
            bake_cfg = (ResourceLoader.Load("res://terrain/cave/default_bake_config.tres") as CaveBakeConfig);
        }
        if ((bake_cfg == null))
        {
            bake_cfg = new CaveBakeConfig();
        }
        CaveLayoutData layout_data = CaveLayout.load_active_layout();
        CaveSDF sdf = new CaveSDF(bake_cfg.seed_val, bake_cfg, layout_data);
        int nx = (int)(ceil((((U_MAX - U_MIN)) / VOXEL)));
        int ny = (int)(ceil((((Y_MAX - Y_MIN)) / VOXEL)));
        int nz = (int)(ceil((((S_MAX - S_MIN)) / VOXEL)));
        int gx = (nx + 1);
        int gy = (ny + 1);
        int gz = (nz + 1);
        int bx_cnt = (int)(ceil(((float)(nx) / (float)(BRICK))));
        int by_cnt = (int)(ceil(((float)(ny) / (float)(BRICK))));
        int bz_cnt = (int)(ceil(((float)(nz) / (float)(BRICK))));
        int total_corners = ((gx * gy) * gz);
        GArray grid_sig = new GArray { U_MIN, U_MAX, Y_MIN, Y_MAX, S_MIN, S_MAX, VOXEL, BRICK, gx, gy, gz };
        print(FormatArgs("Grid dimensions: %d x %d x %d corners (%.2f m voxel)", gx, gy, gz, VOXEL));
        var karst_2d = new List<float>();
        var patch_2d = new List<float>();
        var field = new List<float>();
        var computed_corner = new List<byte>();
        List<Vector3I> active_bricks = new List<Vector3I>();
        GDict color_cache_by_cell = new GDict();
        bool incremental_ok = false;
        if (((has_region && !(force_full)) && FileAccess.FileExists(BAKE_CACHE_PATH)))
        {
            FileAccess fc = FileAccess.OpenCompressed(BAKE_CACHE_PATH, FileAccess.ModeFlags.Read, FileAccess.CompressionMode.Zstd);
            if ((fc != null))
            {
                Variant cache_d = fc.GetVar(true);
                fc.Close();
                if (((cache_d.VariantType == Variant.Type.Dictionary) && (VArr(DGet(VDict(cache_d), "sig", new GArray())) == grid_sig)))
                {
                    karst_2d = VFloatList(VDict(cache_d)["karst_2d"]);
                    patch_2d = VFloatList(VDict(cache_d)["patch_2d"]);
                    field = VFloatList(VDict(cache_d)["field"]);
                    computed_corner = VByteList(VDict(cache_d)["computed_corner"]);
                    GArray old_bricks = VArr(DGet(VDict(cache_d), "active_bricks", new GArray()));
                    List<int> cached_cells = VIntList(DGet(VDict(cache_d), "vert_cells", Array.Empty<int>()));
                    List<Color> cached_cols = VColorList(DGet(VDict(cache_d), "vert_colors", Array.Empty<Color>()));
                    for (int ci = 0; ci < mini(cached_cells.Count, cached_cols.Count); ci++)
                    {
                        color_cache_by_cell[cached_cells[ci]] = cached_cols[ci];
                    }
                    float cull_u0 = (reg_u0 - 8.0f);
                    float cull_u1 = (reg_u1 + 8.0f);
                    float cull_s0 = (reg_s0 - 8.0f);
                    float cull_s1 = (reg_s1 + 8.0f);
                    foreach (Variant _it1 in old_bricks)
                    {
                        Vector3I bv = VVec3I(_it1);
                        float b_u0 = (U_MIN + ((float)((bv.X * BRICK)) * VOXEL));
                        float b_u1 = (U_MIN + ((float)((((bv.X + 1)) * BRICK)) * VOXEL));
                        float b_s0 = (S_MIN + ((float)((bv.Z * BRICK)) * VOXEL));
                        float b_s1 = (S_MIN + ((float)((((bv.Z + 1)) * BRICK)) * VOXEL));
                        if (((((b_u1 < cull_u0) || (b_u0 > cull_u1)) || (b_s1 < cull_s0)) || (b_s0 > cull_s1)))
                        {
                            active_bricks.Add(bv);
                        }
                    }
                    incremental_ok = ((karst_2d.Count == (gx * gz)) && (field.Count == total_corners));
                    if (incremental_ok)
                    {
                        print(FormatArgs("Incremental region bake active: u=[%.1f..%.1f] s=[%.1f..%.1f] (preserved %d bricks, %d vertex caches)", reg_u0, reg_u1, reg_s0, reg_s1, active_bricks.Count, color_cache_by_cell.Count));
                    }
                }
            }
        }
        if (!(incremental_ok))
        {
            PackedScene terrain_sc = (GD.Load("res://terrain/terrain.tscn") as PackedScene);
            Node terrain = terrain_sc.Instantiate();
            terrain.Set("enable_cave", true);
            ResizeList(karst_2d, (gx * gz));
            ResizeList(patch_2d, (gx * gz));
            for (int iz = 0; iz < gz; iz++)
            {
                float s = (S_MIN + ((float)(iz) * VOXEL));
                for (int ix = 0; ix < gx; ix++)
                {
                    float u = (U_MIN + ((float)(ix) * VOXEL));
                    Vector3 wp = CaveLayout.to_world(new Vector3(u, 0.0f, s));
                    float kh = VFloat(terrain.Call("sample_height", wp.X, wp.Z));
                    karst_2d[((iz * gx) + ix)] = kh;
                    patch_2d[((iz * gx) + ix)] = CaveSDF.eval_surface_patch_t(u, s);
                }
            }
            terrain.Free();
            ResizeList(field, total_corners);
            FillList(field, 99.0f);
            ResizeList(computed_corner, total_corners);
        }
        float brick_half_diag = ((((float)(BRICK) * VOXEL) * 0.87f) + 5.5f);
        float scan_u0 = (incremental_ok ? ((reg_u0 - 8.0f)) : (U_MIN - 99.0f));
        float scan_u1 = (incremental_ok ? ((reg_u1 + 8.0f)) : (U_MAX + 99.0f));
        float scan_s0 = (incremental_ok ? ((reg_s0 - 8.0f)) : (S_MIN - 99.0f));
        float scan_s1 = (incremental_ok ? ((reg_s1 + 8.0f)) : (S_MAX + 99.0f));
        List<Vector3I> eval_bricks = new List<Vector3I>();
        for (int bz = 0; bz < bz_cnt; bz++)
        {
            float s_b0 = (S_MIN + ((float)((bz * BRICK)) * VOXEL));
            float s_b1 = (S_MIN + ((float)((((bz + 1)) * BRICK)) * VOXEL));
            if ((incremental_ok && (((s_b1 < scan_s0) || (s_b0 > scan_s1)))))
            {
                continue;
            }
            float s_mid = (0.5f * ((s_b0 + s_b1)));
            int iz0 = maxi(((bz * BRICK) - 1), 0);
            int iz1 = mini(((((bz + 1)) * BRICK) + 1), nz);
            for (int bx = 0; bx < bx_cnt; bx++)
            {
                float u_b0 = (U_MIN + ((float)((bx * BRICK)) * VOXEL));
                float u_b1 = (U_MIN + ((float)((((bx + 1)) * BRICK)) * VOXEL));
                if ((incremental_ok && (((u_b1 < scan_u0) || (u_b0 > scan_u1)))))
                {
                    continue;
                }
                float u_mid = (0.5f * ((u_b0 + u_b1)));
                int ix0 = maxi(((bx * BRICK) - 1), 0);
                int ix1 = mini(((((bx + 1)) * BRICK) + 1), nx);
                float kh_min = 1e9f;
                float kh_max = -1e9f;
                float pt_min = 1e9f;
                for (int izc = iz0; izc < (iz1 + 1); izc++)
                {
                    int k_row = (izc * gx);
                    for (int ixc = ix0; ixc < (ix1 + 1); ixc++)
                    {
                        float khv = karst_2d[(k_row + ixc)];
                        float ptv = patch_2d[(k_row + ixc)];
                        kh_min = minf(kh_min, khv);
                        kh_max = maxf(kh_max, khv);
                        pt_min = minf(pt_min, ptv);
                    }
                }
                for (int by = 0; by < by_cnt; by++)
                {
                    float y_lo = (Y_MIN + ((float)((by * BRICK)) * VOXEL));
                    float y_hi = (Y_MIN + ((float)((((by + 1)) * BRICK)) * VOXEL));
                    float y_mid = (0.5f * ((y_lo + y_hi)));
                    float dc = sdf.eval_cave_void_smooth(u_mid, y_mid, s_mid);
                    bool near_cave = (absf(dc) <= brick_half_diag);
                    bool near_patch_surface = ((((pt_min <= 0.92f)) && ((y_hi >= (kh_min - 7.0f)))) && ((y_lo <= (kh_max + 4.5f))));
                    if ((near_cave || near_patch_surface))
                    {
                        Vector3I bv = new Vector3I(bx, by, bz);
                        active_bricks.Add(bv);
                        eval_bricks.Add(bv);
                    }
                }
            }
        }
        print(FormatArgs("Active surface bricks: %d / %d (evaluating SDF on %d bricks)", active_bricks.Count, ((bx_cnt * by_cnt) * bz_cnt), eval_bricks.Count));
        int stride_y = gx;
        int stride_z = (gx * gy);
        if (incremental_ok)
        {
            int clr_x0 = maxi((int)(floor(((((scan_u0 + (VOXEL * 2.0f)) - U_MIN)) / VOXEL))), 0);
            int clr_x1 = mini((int)(ceil(((((scan_u1 - (VOXEL * 2.0f)) - U_MIN)) / VOXEL))), nx);
            int clr_z0 = maxi((int)(floor(((((scan_s0 + (VOXEL * 2.0f)) - S_MIN)) / VOXEL))), 0);
            int clr_z1 = mini((int)(ceil(((((scan_s1 - (VOXEL * 2.0f)) - S_MIN)) / VOXEL))), nz);
            for (int iz = clr_z0; iz < (clr_z1 + 1); iz++)
            {
                int z_off = (iz * stride_z);
                for (int iy = 0; iy < gy; iy++)
                {
                    int yz_off = (z_off + (iy * stride_y));
                    for (int ix = clr_x0; ix < (clr_x1 + 1); ix++)
                    {
                        int c_idx = (yz_off + ix);
                        field[c_idx] = 99.0f;
                        computed_corner[c_idx] = (byte)(0);
                    }
                }
            }
            foreach (Vector3I bvec in eval_bricks)
            {
                int x0 = maxi(((bvec.X * BRICK) - 1), 0);
                int x1 = mini(((((bvec.X + 1)) * BRICK) + 1), nx);
                int y0 = maxi(((bvec.Y * BRICK) - 1), 0);
                int y1 = mini(((((bvec.Y + 1)) * BRICK) + 1), ny);
                int z0 = maxi(((bvec.Z * BRICK) - 1), 0);
                int z1 = mini(((((bvec.Z + 1)) * BRICK) + 1), nz);
                for (int iz = z0; iz < (z1 + 1); iz++)
                {
                    int z_off = (iz * stride_z);
                    for (int iy = y0; iy < (y1 + 1); iy++)
                    {
                        int yz_off = (z_off + (iy * stride_y));
                        for (int ix = x0; ix < (x1 + 1); ix++)
                        {
                            computed_corner[(yz_off + ix)] = (byte)(0);
                        }
                    }
                }
            }
        }
        foreach (Vector3I bvec in eval_bricks)
        {
            int x0 = maxi(((bvec.X * BRICK) - 1), 0);
            int x1 = mini(((((bvec.X + 1)) * BRICK) + 1), nx);
            int y0 = maxi(((bvec.Y * BRICK) - 1), 0);
            int y1 = mini(((((bvec.Y + 1)) * BRICK) + 1), ny);
            int z0 = maxi(((bvec.Z * BRICK) - 1), 0);
            int z1 = mini(((((bvec.Z + 1)) * BRICK) + 1), nz);
            for (int iz = z0; iz < (z1 + 1); iz++)
            {
                float s = (S_MIN + ((float)(iz) * VOXEL));
                int z_off = (iz * stride_z);
                int k_row = (iz * gx);
                for (int iy = y0; iy < (y1 + 1); iy++)
                {
                    float y = (Y_MIN + ((float)(iy) * VOXEL));
                    int yz_off = (z_off + (iy * stride_y));
                    for (int ix = x0; ix < (x1 + 1); ix++)
                    {
                        int c_idx = (yz_off + ix);
                        if ((computed_corner[c_idx] != 0))
                        {
                            continue;
                        }
                        computed_corner[c_idx] = (byte)(1);
                        float u = (U_MIN + ((float)(ix) * VOXEL));
                        field[c_idx] = sdf.eval_sdf_full(u, y, s, karst_2d[(k_row + ix)]);
                    }
                }
            }
        }
        ulong t_sdf = Time.GetTicksMsec();
        print(FormatArgs("Fine SDF evaluated in %.2f s", ((float)((t_sdf - t0)) / 1000.0f)));
        int cell_total = ((nx * ny) * nz);
        var cell_vert = new List<int>();
        ResizeList(cell_vert, cell_total);
        FillList(cell_vert, -1);
        var local_verts = new List<Vector3>();
        var world_verts = new List<Vector3>();
        var vert_air_dirs = new List<Vector3>();
        var vert_cells = new List<int>();
        GArray edge_a = new GArray { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 };
        GArray edge_b = new GArray { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };
        List<Vector3> corner_pos = new List<Vector3>();
        ResizeList(corner_pos, 8);
        var corner_val = new List<float>();
        ResizeList(corner_val, 8);
        int c_stride_y = nx;
        int c_stride_z = (nx * ny);
        foreach (Vector3I bvec in active_bricks)
        {
            int x0 = (bvec.X * BRICK);
            int x1 = mini((x0 + BRICK), nx);
            int y0 = (bvec.Y * BRICK);
            int y1 = mini((y0 + BRICK), ny);
            int z0 = (bvec.Z * BRICK);
            int z1 = mini((z0 + BRICK), nz);
            for (int iz = z0; iz < z1; iz++)
            {
                float s = (S_MIN + ((float)(iz) * VOXEL));
                for (int iy = y0; iy < y1; iy++)
                {
                    float y = (Y_MIN + ((float)(iy) * VOXEL));
                    for (int ix = x0; ix < x1; ix++)
                    {
                        int cell_idx = (((iz * c_stride_z) + (iy * c_stride_y)) + ix);
                        if ((cell_vert[cell_idx] != -1))
                        {
                            continue;
                        }
                        float pt = patch_2d[((iz * gx) + ix)];
                        float u = (U_MIN + ((float)(ix) * VOXEL));
                        bool has_neg = false;
                        bool has_pos = false;
                        for (int c = 0; c < 8; c++)
                        {
                            int dx = (c & 1);
                            int dy = (((c >> 1)) & 1);
                            int dz = (((c >> 2)) & 1);
                            float fv = field[(((((iz + dz)) * stride_z) + (((iy + dy)) * stride_y)) + ((ix + dx)))];
                            corner_val[c] = fv;
                            if ((fv < 0.0f))
                            {
                                has_neg = true;
                            }
                            else
                            {
                                has_pos = true;
                            }
                        }
                        if (!(((has_neg && has_pos))))
                        {
                            continue;
                        }
                        if ((pt > 0.88f))
                        {
                            float dc_cell = sdf.eval_cave_void_smooth((u + (VOXEL * 0.5f)), (y + (VOXEL * 0.5f)), (s + (VOXEL * 0.5f)));
                            if ((dc_cell > 2.5f))
                            {
                                continue;
                            }
                        }
                        for (int c = 0; c < 8; c++)
                        {
                            corner_pos[c] = new Vector3((u + ((float)((c & 1)) * VOXEL)), (y + ((float)((((c >> 1)) & 1)) * VOXEL)), (s + ((float)((((c >> 2)) & 1)) * VOXEL)));
                        }
                        Vector3 sum_p = Vector3.Zero;
                        int cross_cnt = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int ca = VInt(edge_a[e]);
                            int cb = VInt(edge_b[e]);
                            float va = corner_val[ca];
                            float vb = corner_val[cb];
                            if ((((va < 0.0f)) != ((vb < 0.0f))))
                            {
                                float t = (va / ((va - vb)));
                                sum_p += corner_pos[ca].Lerp(corner_pos[cb], clampf(t, 0.0f, 1.0f));
                                cross_cnt += 1;
                            }
                        }
                        if ((cross_cnt == 0))
                        {
                            continue;
                        }
                        Vector3 p_local = (sum_p / (float)(cross_cnt));
                        float grad_x = (((((corner_val[1] + corner_val[3]) + corner_val[5]) + corner_val[7])) - ((((corner_val[0] + corner_val[2]) + corner_val[4]) + corner_val[6])));
                        float grad_y = (((((corner_val[2] + corner_val[3]) + corner_val[6]) + corner_val[7])) - ((((corner_val[0] + corner_val[1]) + corner_val[4]) + corner_val[5])));
                        float grad_z = (((((corner_val[4] + corner_val[5]) + corner_val[6]) + corner_val[7])) - ((((corner_val[0] + corner_val[1]) + corner_val[2]) + corner_val[3])));
                        Vector3 air_world = _dir_local_to_world(new Vector3(-grad_x, -grad_y, -grad_z));
                        Vector3 air_dir = ((air_world.LengthSquared() > 1e-8f) ? air_world.Normalized() : Vector3.Up);
                        int v_idx = local_verts.Count;
                        cell_vert[cell_idx] = v_idx;
                        local_verts.Add(p_local);
                        world_verts.Add(CaveLayout.to_world(p_local));
                        vert_air_dirs.Add(air_dir);
                        vert_cells.Add(cell_idx);
                    }
                }
            }
        }
        int vert_count = world_verts.Count;
        print(Format("Welded Surface-Nets vertices: %d", vert_count));
        var quad_verts = new List<int>();
        List<Vector3> quad_dirs = new List<Vector3>();
        for (int iz = 1; iz < nz; iz++)
        {
            for (int iy = 1; iy < ny; iy++)
            {
                for (int ix = 1; ix < nx; ix++)
                {
                    int c0 = (((iz * stride_z) + (iy * stride_y)) + ix);
                    float v0 = field[c0];
                    float vx = field[(c0 + 1)];
                    if ((((v0 < 0.0f)) != ((vx < 0.0f))))
                    {
                        int q0 = cell_vert[(((((iz - 1)) * c_stride_z) + (((iy - 1)) * c_stride_y)) + ix)];
                        int q1 = cell_vert[(((((iz - 1)) * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q2 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q3 = cell_vert[(((iz * c_stride_z) + (((iy - 1)) * c_stride_y)) + ix)];
                        if (((((q0 >= 0) && (q1 >= 0)) && (q2 >= 0)) && (q3 >= 0)))
                        {
                            quad_verts.Add(q0);
                            quad_verts.Add(q1);
                            quad_verts.Add(q2);
                            quad_verts.Add(q3);
                            quad_dirs.Add(_dir_local_to_world(new Vector3(((v0 < 0.0f) ? -1.0f : 1.0f), 0.0f, 0.0f)));
                        }
                    }
                    float vy = field[(c0 + stride_y)];
                    if ((((v0 < 0.0f)) != ((vy < 0.0f))))
                    {
                        int q0 = cell_vert[(((((iz - 1)) * c_stride_z) + (iy * c_stride_y)) + ((ix - 1)))];
                        int q1 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ((ix - 1)))];
                        int q2 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q3 = cell_vert[(((((iz - 1)) * c_stride_z) + (iy * c_stride_y)) + ix)];
                        if (((((q0 >= 0) && (q1 >= 0)) && (q2 >= 0)) && (q3 >= 0)))
                        {
                            quad_verts.Add(q0);
                            quad_verts.Add(q1);
                            quad_verts.Add(q2);
                            quad_verts.Add(q3);
                            quad_dirs.Add(new Vector3(0.0f, ((v0 < 0.0f) ? -1.0f : 1.0f), 0.0f));
                        }
                    }
                    float vz = field[(c0 + stride_z)];
                    if ((((v0 < 0.0f)) != ((vz < 0.0f))))
                    {
                        int q0 = cell_vert[(((iz * c_stride_z) + (((iy - 1)) * c_stride_y)) + ((ix - 1)))];
                        int q1 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ((ix - 1)))];
                        int q2 = cell_vert[(((iz * c_stride_z) + (iy * c_stride_y)) + ix)];
                        int q3 = cell_vert[(((iz * c_stride_z) + (((iy - 1)) * c_stride_y)) + ix)];
                        if (((((q0 >= 0) && (q1 >= 0)) && (q2 >= 0)) && (q3 >= 0)))
                        {
                            quad_verts.Add(q0);
                            quad_verts.Add(q1);
                            quad_verts.Add(q2);
                            quad_verts.Add(q3);
                            quad_dirs.Add(_dir_local_to_world(new Vector3(0.0f, 0.0f, ((v0 < 0.0f) ? -1.0f : 1.0f))));
                        }
                    }
                }
            }
        }
        int quad_count = quad_dirs.Count;
        var relax_weights = new List<float>();
        ResizeList(relax_weights, vert_count);
        for (int i = 0; i < vert_count; i++)
        {
            Vector3 lp = local_verts[i];
            float dc_rw = sdf.dist_to_crawlway(lp.X, lp.Y, lp.Z);
            float pt_rw = CaveSDF.eval_surface_patch_t(lp.X, lp.Z);
            float air_y = vert_air_dirs[i].Y;
            float sub_lk = ((smoothstep(6.05f, 5.05f, lp.Y) * smoothstep(128.0f, 138.0f, lp.Z)) * smoothstep(-58.0f, -48.0f, lp.X));
            float floor_rw = lerpf(0.34f, 0.18f, sub_lk);
            float base_rw = lerpf(0.15f, floor_rw, clampf((((air_y - 0.25f)) / 0.55f), 0.0f, 1.0f));
            relax_weights[i] = ((base_rw * smoothstep(-0.1f, 1.2f, dc_rw)) * ((1.0f - smoothstep(0.68f, 0.82f, pt_rw))));
        }
        var nb_sum = new List<Vector3>();
        ResizeList(nb_sum, vert_count);
        var nb_cnt = new List<int>();
        ResizeList(nb_cnt, vert_count);
        for (int _rpass = 0; _rpass < 3; _rpass++)
        {
            FillList(nb_sum, Vector3.Zero);
            FillList(nb_cnt, 0);
            for (int qi = 0; qi < quad_count; qi++)
            {
                int b = (qi * 4);
                int q0 = quad_verts[b];
                int q1 = quad_verts[(b + 1)];
                int q2 = quad_verts[(b + 2)];
                int q3 = quad_verts[(b + 3)];
                Vector3 p0 = local_verts[q0];
                Vector3 p1 = local_verts[q1];
                Vector3 p2 = local_verts[q2];
                Vector3 p3 = local_verts[q3];
                nb_sum[q0] += (p1 + p3);
                nb_cnt[q0] += 2;
                nb_sum[q1] += (p0 + p2);
                nb_cnt[q1] += 2;
                nb_sum[q2] += (p1 + p3);
                nb_cnt[q2] += 2;
                nb_sum[q3] += (p2 + p0);
                nb_cnt[q3] += 2;
            }
            for (int i = 0; i < vert_count; i++)
            {
                int cnt = nb_cnt[i];
                float rw = relax_weights[i];
                if (((cnt > 0) && (rw > 0.001f)))
                {
                    local_verts[i] = local_verts[i].Lerp((nb_sum[i] / (float)(cnt)), rw);
                }
            }
        }
        for (int i = 0; i < vert_count; i++)
        {
            world_verts[i] = CaveLayout.to_world(local_verts[i]);
        }
        var indices = new List<int>();
        var adj_sum = new List<Vector3>();
        ResizeList(adj_sum, vert_count);
        var adj_cnt = new List<int>();
        ResizeList(adj_cnt, vert_count);
        for (int qi = 0; qi < quad_count; qi++)
        {
            int b = (qi * 4);
            _emit_quad(quad_verts[b], quad_verts[(b + 1)], quad_verts[(b + 2)], quad_verts[(b + 3)], quad_dirs[qi], local_verts.ToArray(), world_verts.ToArray(), vert_air_dirs.ToArray(), field.ToArray(), gx, gy, gz, stride_y, stride_z, indices.ToArray(), adj_sum.ToArray(), adj_cnt.ToArray());
        }
        int tri_count = (indices.Count / 3);
        print(Format("Emitted triangles: %d (budget <= 250,000)", tri_count));
        var normals = new List<Vector3>();
        ResizeList(normals, vert_count);
        var floor_faces = new List<Vector3>();
        var wall_faces = new List<Vector3>();
        for (int t = 0; t < tri_count; t++)
        {
            int i0 = indices[(t * 3)];
            int i1 = indices[((t * 3) + 1)];
            int i2 = indices[((t * 3) + 2)];
            Vector3 p0 = world_verts[i0];
            Vector3 p1 = world_verts[i1];
            Vector3 p2 = world_verts[i2];
            Vector3 fn = ((p2 - p0)).Cross((p1 - p0));
            normals[i0] += fn;
            normals[i1] += fn;
            normals[i2] += fn;
            float fn_len = fn.Length();
            Vector3 n_unit = ((fn_len > 1e-8f) ? (fn / fn_len) : Vector3.Up);
            if ((n_unit.Y >= 0.54f))
            {
                floor_faces.Add(p0);
                floor_faces.Add(p1);
                floor_faces.Add(p2);
            }
            else
            {
                Vector3 lp_mid = ((((local_verts[i0] + local_verts[i1]) + local_verts[i2])) * ((1.0f / 3.0f)));
                float pt_mid = CaveSDF.eval_surface_patch_t(lp_mid.X, lp_mid.Z);
                float dc_mid = sdf.eval_cave_void_smooth(lp_mid.X, lp_mid.Y, lp_mid.Z);
                bool is_buried_skirt = ((pt_mid > 0.62f) && (((dc_mid > 1.8f) || (lp_mid.Z < -4.0f))));
                if (is_buried_skirt)
                {
                    continue;
                }
                float ln_u = ((n_unit.X * CaveLayout.RIGHT_XZ.X) + (n_unit.Z * CaveLayout.RIGHT_XZ.Y));
                float ln_s = ((n_unit.X * CaveLayout.FWD_XZ.X) + (n_unit.Z * CaveLayout.FWD_XZ.Y));
                Vector2 ln_h = new Vector2(ln_u, ln_s);
                float ln_hlen = ln_h.Length();
                float hu = ((ln_hlen > 1e-4f) ? ((ln_h.X / ln_hlen)) : 0.0f);
                float hs = ((ln_hlen > 1e-4f) ? ((ln_h.Y / ln_hlen)) : 0.0f);
                if ((n_unit.Y < -0.35f))
                {
                    bool is_ledge_underside = (sdf.eval_cave_void_smooth(lp_mid.X, (lp_mid.Y + 3.2f), lp_mid.Z) < -0.2f);
                    if (is_ledge_underside)
                    {
                        floor_faces.Add(p0);
                        floor_faces.Add(p1);
                        floor_faces.Add(p2);
                    }
                    else
                    {
                        wall_faces.Add(p0);
                        wall_faces.Add(p1);
                        wall_faces.Add(p2);
                    }
                }
                else
                {
                    float d_back_step_air = sdf.eval_cave_void_smooth((lp_mid.X - (hu * 1.15f)), (lp_mid.Y + 1.25f), (lp_mid.Z - (hs * 1.15f)));
                    if (((n_unit.Y >= 0.38f) && (d_back_step_air < -0.25f)))
                    {
                        floor_faces.Add(p0);
                        floor_faces.Add(p1);
                        floor_faces.Add(p2);
                    }
                    else
                    {
                        wall_faces.Add(p0);
                        wall_faces.Add(p1);
                        wall_faces.Add(p2);
                    }
                }
            }
        }
        for (int i = 0; i < vert_count; i++)
        {
            float nl = normals[i].Length();
            normals[i] = ((nl > 1e-8f) ? (normals[i] / nl) : Vector3.Up);
        }
        var colors = new List<Color>();
        ResizeList(colors, vert_count);
        var uvs = new List<Vector2>();
        ResizeList(uvs, vert_count);
        Vector3 sky_c = VVec3(CaveLayout.SKYLIGHT["c"]);
        Vector3 sky_target = new Vector3(sky_c.X, 58.0f, sky_c.Z);
        Vector3 mouth_target = new Vector3(0.0f, 29.5f, -6.0f);
        GArray ao_steps = new GArray { 0.65f, 1.45f, 2.80f, 4.80f };
        Vector3 pool_c = VVec3(CaveLayout.POOL["c"]);
        float pool_rx = VFloat(CaveLayout.POOL["rx"]);
        float pool_rz = VFloat(CaveLayout.POOL["rz"]);
        Vector3 lake_c_w = VVec3(CaveLayout.UNDERGROUND_LAKE["c"]);
        float lake_rx_w = VFloat(CaveLayout.UNDERGROUND_LAKE["rx"]);
        float lake_rz_w = VFloat(CaveLayout.UNDERGROUND_LAKE["rz"]);
        float lake_wy = VFloat(CaveLayout.UNDERGROUND_LAKE["water_y"]);
        float ao_u0 = (reg_u0 - 12.0f);
        float ao_u1 = (reg_u1 + 12.0f);
        float ao_s0 = (reg_s0 - 12.0f);
        float ao_s1 = (reg_s1 + 12.0f);
        int ao_reused = 0;
        for (int i = 0; i < vert_count; i++)
        {
            Vector3 lp = local_verts[i];
            Vector3 wp = world_verts[i];
            Vector3 wn = normals[i];
            int cid = vert_cells[i];
            float ao = 0.5f;
            float sky_vis = 0.0f;
            float wet = 0.0f;
            if (((incremental_ok && (((((lp.X < ao_u0) || (lp.X > ao_u1)) || (lp.Z < ao_s0)) || (lp.Z > ao_s1)))) && color_cache_by_cell.ContainsKey(cid)))
            {
                Color c_prev = VColor(color_cache_by_cell[cid]);
                ao = c_prev.R;
                sky_vis = c_prev.G;
                wet = c_prev.B;
                ao_reused += 1;
            }
            else
            {
                Vector3 ln = new Vector3(((wn.X * CaveLayout.RIGHT_XZ.X) + (wn.Z * CaveLayout.RIGHT_XZ.Y)), wn.Y, ((wn.X * CaveLayout.FWD_XZ.X) + (wn.Z * CaveLayout.FWD_XZ.Y))).Normalized();
                float occ = 0.0f;
                float w_sum = 0.0f;
                for (int si = 0; si < 4; si++)
                {
                    float dist_s = VFloat(ao_steps[si]);
                    Vector3 sp = (lp + (ln * dist_s));
                    float clearance = maxf(-sdf.eval_cave_void_smooth(sp.X, sp.Y, sp.Z), 0.0f);
                    float w = (1.0f / (float)((si + 1)));
                    occ += (clampf((clearance / dist_s), 0.0f, 1.0f) * w);
                    w_sum += w;
                }
                float pt = CaveSDF.eval_surface_patch_t(lp.X, lp.Z);
                float is_exterior = ((lp.Z < 6.0f) ? clampf((((lp.Y - 31.0f)) / 8.0f), 0.0f, 1.0f) : clampf((((lp.Y - 51.0f)) / 5.0f), 0.0f, 1.0f));
                ao = clampf((occ / w_sum), 0.12f, 1.0f);
                if ((pt < 0.95f))
                {
                    ao = lerpf(ao, maxf(ao, 0.88f), (is_exterior * ((1.0f - smoothstep(0.6f, 0.95f, pt)))));
                }
                Vector3 to_sky = (sky_target - lp);
                float d_sky = to_sky.Length();
                if ((d_sky < 48.0f))
                {
                    Vector3 dir_s = (to_sky / maxf(d_sky, 0.01f));
                    float ndl_s = clampf(((ln.Dot(dir_s) * 0.7f) + 0.3f), 0.0f, 1.0f);
                    if ((ndl_s > 0.02f))
                    {
                        float vis_s = 1.0f;
                        for (int ms = 1; ms < 7; ms++)
                        {
                            Vector3 mp = (lp + (dir_s * (((d_sky * (float)(ms)) / 7.0f))));
                            if ((mp.Y < 54.0f))
                            {
                                float md = -sdf.eval_cave_void_smooth(mp.X, mp.Y, mp.Z);
                                vis_s = minf(vis_s, clampf((((md + 0.6f)) / 3.2f), 0.0f, 1.0f));
                            }
                        }
                        sky_vis = maxf(sky_vis, ((vis_s * ndl_s) * ((1.0f - smoothstep(22.0f, 48.0f, d_sky)))));
                    }
                }
                Vector3 to_mouth = (mouth_target - lp);
                float d_mouth = to_mouth.Length();
                if (((d_mouth < 34.0f) && (lp.Z < 26.0f)))
                {
                    Vector3 dir_m = (to_mouth / maxf(d_mouth, 0.01f));
                    float ndl_m = clampf(((ln.Dot(dir_m) * 0.65f) + 0.35f), 0.0f, 1.0f);
                    float vis_m = 1.0f;
                    for (int mm = 1; mm < 5; mm++)
                    {
                        Vector3 mp = (lp + (dir_m * (((d_mouth * (float)(mm)) / 5.0f))));
                        if ((mp.Z > -1.0f))
                        {
                            float md = -sdf.eval_cave_void_smooth(mp.X, mp.Y, mp.Z);
                            vis_m = minf(vis_m, clampf((((md + 0.8f)) / 3.5f), 0.0f, 1.0f));
                        }
                    }
                    sky_vis = maxf(sky_vis, ((vis_m * ndl_m) * ((1.0f - smoothstep(8.0f, 34.0f, d_mouth)))));
                }
                if ((lp.Z < -1.5f))
                {
                    sky_vis = 1.0f;
                }
                float pt_ext = CaveSDF.eval_surface_patch_t(lp.X, lp.Z);
                if ((pt_ext < 1.0f))
                {
                    int ix_k = clampi((int)(round((((lp.X - U_MIN)) / VOXEL))), 0, (gx - 1));
                    int iz_k = clampi((int)(round((((lp.Z - S_MIN)) / VOXEL))), 0, (gz - 1));
                    float kh_lp = karst_2d[((iz_k * gx) + ix_k)];
                    bool near_mouth_arch = ((((absf(lp.X) < 11.5f) && (lp.Z > -4.0f)) && (lp.Z < 11.5f)) && (lp.Y < (kh_lp - 0.5f)));
                    if (((lp.Y >= (kh_lp - 3.5f)) && !(near_mouth_arch)))
                    {
                        if ((sdf.eval_sdf_full(lp.X, (lp.Y + 4.0f), lp.Z, kh_lp) < -1.0f))
                        {
                            sky_vis = 1.0f;
                            ao = maxf(ao, 0.88f);
                        }
                    }
                    else if ((((lp.Z >= -4.5f) && (lp.Z <= 11.0f)) && (absf(lp.X) <= 12.5f)))
                    {
                        Vector3 out_dir = ((ln + new Vector3(0.0f, 0.35f, -0.88f))).Normalized();
                        bool open_out = true;
                        foreach (Variant _it2 in new GArray { 1.1f, 2.4f, 4.2f, 6.2f })
                        {
                            float st_k = VFloat(_it2);
                            Vector3 sp_k = (lp + (out_dir * st_k));
                            int six_k = clampi((int)(round((((sp_k.X - U_MIN)) / VOXEL))), 0, (gx - 1));
                            int siz_k = clampi((int)(round((((sp_k.Z - S_MIN)) / VOXEL))), 0, (gz - 1));
                            float skh_k = karst_2d[((siz_k * gx) + six_k)];
                            if ((sdf.eval_sdf_full(sp_k.X, sp_k.Y, sp_k.Z, skh_k) >= -0.05f))
                            {
                                open_out = false;
                                break;
                            }
                        }
                        if (open_out)
                        {
                            float fade_z = (1.0f - smoothstep(-2.0f, 10.5f, lp.Z));
                            sky_vis = maxf(sky_vis, (0.55f + (0.40f * fade_z)));
                            ao = maxf(ao, (0.45f + (0.30f * fade_z)));
                        }
                    }
                }
                float dp_pool = new Vector2((((lp.X - pool_c.X)) / ((pool_rx + 2.5f))), (((lp.Z - pool_c.Z)) / ((pool_rz + 2.5f)))).Length();
                float pool_wet = (((1.0f - smoothstep(0.75f, 1.35f, dp_pool))) * ((1.0f - smoothstep(17.85f, 20.5f, lp.Y))));
                float lake_theta = atan2((((lp.Z - lake_c_w.Z)) / maxf(lake_rz_w, 1.0f)), (((lp.X - lake_c_w.X)) / maxf(lake_rx_w, 1.0f)));
                float dp_lake = (new Vector2((((lp.X - lake_c_w.X)) / ((lake_rx_w + 3.0f))), (((lp.Z - lake_c_w.Z)) / ((lake_rz_w + 3.0f)))).Length() / CaveLayout.lake_shore_radius_scale(lake_theta));
                float lake_wet = (((1.0f - smoothstep(0.85f, 1.12f, dp_lake))) * ((1.0f - smoothstep(lake_wy, (lake_wy + 1.35f), lp.Y))));
                float wf_wet = (1.0f - smoothstep(2.0f, 7.5f, new Vector2((lp.X - CaveLayout.WATERFALL.X), (lp.Z - CaveLayout.WATERFALL.Z)).Length()));
                float stream_wet = ((((1.0f - smoothstep(15.5f, 18.6f, lp.Y))) * smoothstep(55.0f, 75.0f, lp.Z)) * ((1.0f - smoothstep(-46.0f, -56.0f, lp.X))));
                wet = clampf(maxf(maxf(pool_wet, (lake_wet * 0.90f)), maxf((wf_wet * 0.85f), (stream_wet * 0.75f))), 0.0f, 1.0f);
            }
            float curv = 0.5f;
            if ((adj_cnt[i] > 0))
            {
                Vector3 avg_nb = (adj_sum[i] / (float)(adj_cnt[i]));
                float lap = ((wp - avg_nb)).Dot(wn);
                curv = clampf((0.5f + (lap * 0.65f)), 0.0f, 1.0f);
            }
            colors[i] = new Color(ao, clampf(sky_vis, 0.0f, 1.0f), wet, curv);
            uvs[i] = new Vector2((wp.X * 0.12f), (wp.Z * 0.12f));
        }
        if (incremental_ok)
        {
            print(FormatArgs("Vertex AO/SkyVis reused for %d / %d vertices (recomputed %d in region)", ao_reused, vert_count, (vert_count - ao_reused)));
        }
        GArray arrays = new GArray();
        arrays.Resize((int)(Mesh.ArrayType.Max));
        arrays[(int)(Mesh.ArrayType.Vertex)] = Variant.From(world_verts.ToArray());
        arrays[(int)(Mesh.ArrayType.Normal)] = Variant.From(normals.ToArray());
        arrays[(int)(Mesh.ArrayType.Color)] = Variant.From(colors.ToArray());
        arrays[(int)(Mesh.ArrayType.TexUV)] = Variant.From(uvs.ToArray());
        arrays[(int)(Mesh.ArrayType.Index)] = Variant.From(indices.ToArray());
        ArrayMesh mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        Error err_m = ResourceSaver.Save(mesh, "res://terrain/cave/cave_mesh.res", ResourceSaver.SaverFlags.Compress);
        ConcavePolygonShape3D floor_shape = new ConcavePolygonShape3D();
        floor_shape.BackfaceCollision = false;
        floor_shape.SetFaces(floor_faces.ToArray());
        Error err_f = ResourceSaver.Save(floor_shape, "res://terrain/cave/cave_floor_shape.res", ResourceSaver.SaverFlags.Compress);
        ConcavePolygonShape3D wall_shape = new ConcavePolygonShape3D();
        wall_shape.BackfaceCollision = true;
        wall_shape.SetFaces(wall_faces.ToArray());
        Error err_w = ResourceSaver.Save(wall_shape, "res://terrain/cave/cave_wall_shape.res", ResourceSaver.SaverFlags.Compress);
        FileAccess fc_out = FileAccess.OpenCompressed(BAKE_CACHE_PATH, FileAccess.ModeFlags.Write, FileAccess.CompressionMode.Zstd);
        if ((fc_out != null))
        {
            fc_out.StoreVar(new GDict { { "sig", grid_sig }, { "karst_2d", Variant.From(karst_2d.ToArray()) }, { "patch_2d", Variant.From(patch_2d.ToArray()) }, { "field", Variant.From(field.ToArray()) }, { "computed_corner", Variant.From(computed_corner.ToArray()) }, { "active_bricks", ToGArray(active_bricks) }, { "vert_cells", Variant.From(vert_cells.ToArray()) }, { "vert_colors", Variant.From(colors.ToArray()) } }, true);
            fc_out.Close();
        }
        float dt_total = ((float)((Time.GetTicksMsec() - t0)) / 1000.0f);
        print(FormatArgs("Saved cave_mesh.res (%d), cave_floor_shape.res (%d, %d tris), cave_wall_shape.res (%d, %d tris) in %.2f s", err_m, err_f, (floor_faces.Count / 3), err_w, (wall_faces.Count / 3), dt_total));
        if ((((err_m != Error.Ok) || (err_f != Error.Ok)) || (err_w != Error.Ok)))
        {
            Quit(1);
            return;
        }
        Quit(0);
    }

    public Vector3 _dir_local_to_world(Vector3 d)
    {
        return new Vector3(((CaveLayout.FWD_XZ.X * d.Z) + (CaveLayout.RIGHT_XZ.X * d.X)), d.Y, ((CaveLayout.FWD_XZ.Y * d.Z) + (CaveLayout.RIGHT_XZ.Y * d.X)));
    }

    public float _sample_field_trilinear(Vector3 lp, float[] field, int gx, int gy, int gz, int stride_y, int stride_z)
    {
        float fx = clampf((((lp.X - U_MIN)) / VOXEL), 0.0f, (float)((gx - 2)));
        float fy = clampf((((lp.Y - Y_MIN)) / VOXEL), 0.0f, (float)((gy - 2)));
        float fz = clampf((((lp.Z - S_MIN)) / VOXEL), 0.0f, (float)((gz - 2)));
        int ix = (int)(fx);
        int iy = (int)(fy);
        int iz = (int)(fz);
        float tx = (fx - (float)(ix));
        float ty = (fy - (float)(iy));
        float tz = (fz - (float)(iz));
        int c0 = (((iz * stride_z) + (iy * stride_y)) + ix);
        float v000 = field[c0];
        float v100 = field[(c0 + 1)];
        float v010 = field[(c0 + stride_y)];
        float v110 = field[((c0 + stride_y) + 1)];
        float v001 = field[(c0 + stride_z)];
        float v101 = field[((c0 + stride_z) + 1)];
        float v011 = field[((c0 + stride_z) + stride_y)];
        float v111 = field[(((c0 + stride_z) + stride_y) + 1)];
        float x00 = lerpf(v000, v100, tx);
        float x10 = lerpf(v010, v110, tx);
        float x01 = lerpf(v001, v101, tx);
        float x11 = lerpf(v011, v111, tx);
        return lerpf(lerpf(x00, x10, ty), lerpf(x01, x11, ty), tz);
    }

    public Vector3 _sample_centroid_air_dir(Vector3 lc, float[] field, int gx, int gy, int gz, int stride_y, int stride_z)
    {
        float eps = 0.35f;
        float gdx = (_sample_field_trilinear((lc + new Vector3(eps, 0.0f, 0.0f)), field, gx, gy, gz, stride_y, stride_z) - _sample_field_trilinear((lc - new Vector3(eps, 0.0f, 0.0f)), field, gx, gy, gz, stride_y, stride_z));
        float gdy = (_sample_field_trilinear((lc + new Vector3(0.0f, eps, 0.0f)), field, gx, gy, gz, stride_y, stride_z) - _sample_field_trilinear((lc - new Vector3(0.0f, eps, 0.0f)), field, gx, gy, gz, stride_y, stride_z));
        float gdz = (_sample_field_trilinear((lc + new Vector3(0.0f, 0.0f, eps)), field, gx, gy, gz, stride_y, stride_z) - _sample_field_trilinear((lc - new Vector3(0.0f, 0.0f, eps)), field, gx, gy, gz, stride_y, stride_z));
        return _dir_local_to_world(new Vector3(-gdx, -gdy, -gdz));
    }

    public void _append_oriented_tri(int ia, int ib, int ic, Vector3 fallback_dir_air, Vector3[] local_verts, Vector3[] world_verts, Vector3[] vert_air_dirs, float[] field, int gx, int gy, int gz, int stride_y, int stride_z, int[] indices)
    {
        Vector3 pa = world_verts[ia];
        Vector3 pb = world_verts[ib];
        Vector3 pc = world_verts[ic];
        Vector3 lc = ((((local_verts[ia] + local_verts[ib]) + local_verts[ic])) * ((1.0f / 3.0f)));
        Vector3 c_air = _sample_centroid_air_dir(lc, field, gx, gy, gz, stride_y, stride_z);
        Vector3 v_air = ((((vert_air_dirs[ia] + vert_air_dirs[ib]) + vert_air_dirs[ic])) * 0.25f);
        Vector3 @ref = ((c_air.LengthSquared() > 1e-6f) ? c_air : (((v_air.LengthSquared() > 1e-6f) ? v_air : fallback_dir_air)));
        Vector3 fn = ((pc - pa)).Cross((pb - pa));
        if ((fn.Dot(@ref) >= 0.0f))
        {
            indices = AppendArray(indices, ia);
            indices = AppendArray(indices, ib);
            indices = AppendArray(indices, ic);
        }
        else
        {
            indices = AppendArray(indices, ia);
            indices = AppendArray(indices, ic);
            indices = AppendArray(indices, ib);
        }
    }

    public void _emit_quad(int q0, int q1, int q2, int q3, Vector3 fallback_dir_air, Vector3[] local_verts, Vector3[] world_verts, Vector3[] vert_air_dirs, float[] field, int gx, int gy, int gz, int stride_y, int stride_z, int[] indices, Vector3[] adj_sum, int[] adj_cnt)
    {
        Vector3 p0 = world_verts[q0];
        Vector3 p1 = world_verts[q1];
        Vector3 p2 = world_verts[q2];
        Vector3 p3 = world_verts[q3];
        adj_sum[q0] += (p1 + p3);
        adj_cnt[q0] += 2;
        adj_sum[q1] += (p0 + p2);
        adj_cnt[q1] += 2;
        adj_sum[q2] += (p1 + p3);
        adj_cnt[q2] += 2;
        adj_sum[q3] += (p2 + p0);
        adj_cnt[q3] += 2;
        Vector3 na0 = ((p2 - p0)).Cross((p1 - p0)).Normalized();
        Vector3 na1 = ((p3 - p0)).Cross((p2 - p0)).Normalized();
        Vector3 nb0 = ((p3 - p1)).Cross((p2 - p1)).Normalized();
        Vector3 nb1 = ((p0 - p1)).Cross((p3 - p1)).Normalized();
        float score_a = absf(na0.Dot(na1));
        float score_b = absf(nb0.Dot(nb1));
        if ((score_a >= score_b))
        {
            _append_oriented_tri(q0, q1, q2, fallback_dir_air, local_verts, world_verts, vert_air_dirs, field, gx, gy, gz, stride_y, stride_z, indices);
            _append_oriented_tri(q0, q2, q3, fallback_dir_air, local_verts, world_verts, vert_air_dirs, field, gx, gy, gz, stride_y, stride_z, indices);
        }
        else
        {
            _append_oriented_tri(q1, q2, q3, fallback_dir_air, local_verts, world_verts, vert_air_dirs, field, gx, gy, gz, stride_y, stride_z, indices);
            _append_oriented_tri(q1, q3, q0, fallback_dir_air, local_verts, world_verts, vert_air_dirs, field, gx, gy, gz, stride_y, stride_z, indices);
        }
    }
}
