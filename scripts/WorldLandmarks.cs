using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class WorldLandmarks : RefCounted
{
    public static readonly Vector2 SKEL_CAVE_MOUTH = new Vector2(-820.0f, 326.0f);
    public const float SKEL_FORECOURT_Y = 26.0f;
    public const float SKEL_UPPER_Y = 14.0f;
    public const float SKEL_MID_Y = 10.0f;
    public const float SKEL_SANCTUM_Y = 5.0f;
    public static readonly Vector2 SKEL_CUTOUT_MIN = new Vector2(-826.5f, 313.5f);
    public static readonly Vector2 SKEL_CUTOUT_MAX = new Vector2(-813.5f, 325.5f);
    public static readonly Vector2 SKEL_SUBDIV_MIN = new Vector2(-866.0f, 294.0f);
    public static readonly Vector2 SKEL_SUBDIV_MAX = new Vector2(-774.0f, 358.0f);
    public static readonly Vector2 SKEL_BOX_MIN = new Vector2(-990.0f, 35.0f);
    public static readonly Vector2 SKEL_BOX_MAX = new Vector2(-650.0f, 345.0f);
    public static readonly Vector2 RAT_WARREN_MOUTH = new Vector2(460.0f, 340.0f);
    public static readonly Vector2 RAT_WARREN_BAKED = new Vector2(-240.0f, 280.0f);
    public static readonly Vector2 RAT_WARREN_OFFSET = (RAT_WARREN_MOUTH - RAT_WARREN_BAKED);
    public const float RAT_FORECOURT_Y = 22.0f;
    public const float RAT_SWAMP_WATER_Y = 21.38f;
    public const float RAT_VAULT_Y = 14.5f;
    public const float RAT_SANCTUM_Y = 10.0f;
    public static readonly Vector2 RAT_CUTOUT_MIN = (new Vector2(-243.8f, 269.5f) + RAT_WARREN_OFFSET);
    public static readonly Vector2 RAT_CUTOUT_MAX = (new Vector2(-236.2f, 279.0f) + RAT_WARREN_OFFSET);
    public static readonly Vector2 RAT_SUBDIV_MIN = (new Vector2(-321.0f, 243.0f) + RAT_WARREN_OFFSET);
    public static readonly Vector2 RAT_SUBDIV_MAX = (new Vector2(-159.0f, 397.0f) + RAT_WARREN_OFFSET);
    public static readonly Vector2 RAT_BOX_MIN = (new Vector2(-296.0f, 174.0f) + RAT_WARREN_OFFSET);
    public static readonly Vector2 RAT_BOX_MAX = (new Vector2(-184.0f, 290.0f) + RAT_WARREN_OFFSET);
    public static readonly Vector2 SPIDER_FOREST_CENTER = new Vector2(-410.0f, 480.0f);
    public static readonly Vector2 SPIDER_TRAIL_START = new Vector2(-335.0f, 390.0f);
    public static readonly Vector2 SPIDER_TRAIL_BEND = new Vector2(-396.0f, 468.0f);
    public static readonly List<Vector2> SPIDER_NEST_SNAGS = new List<Vector2> { new Vector2(-12, -6), new Vector2(2, -13), new Vector2(12, 2), new Vector2(5, 13), new Vector2(-8, 9) };
    public const float SPIDER_FOREST_RADIUS = 165.0f;
    public const float SPIDER_TERRITORY_RADIUS = 125.0f;
    public const float SPIDER_LEASH_RADIUS = 158.0f;
    public static readonly List<Vector2> SPIDER_NEST_SATELLITES = new List<Vector2> { new Vector2(-362.0f, 405.0f), new Vector2(-498.0f, 466.0f), new Vector2(-416.0f, 566.0f), new Vector2(-328.0f, 514.0f) };
    public static readonly Vector2 WOLF_CRAG_CENTER = new Vector2(290.0f, -240.0f);
    public const float WOLF_GROVE_RADIUS = 105.0f;
    public const float WOLF_TERRITORY_RADIUS = 54.0f;
    public const float WOLF_LEASH_RADIUS = 105.0f;
    public static readonly Vector2 ALPINE_HOTSPRING_CENTER = new Vector2(12.0f, -760.0f);
    public static readonly Vector2 MESA_OASIS_CENTER = new Vector2(-920.0f, -110.0f);
    public static Vector2 shipwreck_cove_xz = new Vector2(1060.0f, 2260.0f);
    public static List<Vector2> roadside_poi_spots = new List<Vector2>();
    public static List<GDict> sticky_web_zones = new List<GDict>();
    public static int skel_dungeon_seed = 0;
    public static List<GDict> skel_dungeon_rooms = new List<GDict>();
    public static List<GDict> skel_dungeon_corridors = new List<GDict>();
    public static Vector2 skel_dungeon_bounds_min = new Vector2(-990.0f, 35.0f);
    public static Vector2 skel_dungeon_bounds_max = new Vector2(-650.0f, 345.0f);
    public static Vector3 skel_dungeon_vestibule_spawn = new Vector3(-820.0f, 14.0f, 280.0f);
    public static Vector3 skel_dungeon_sanctum_center = new Vector3(-820.0f, 5.0f, 184.0f);

    public static float _smoothstep(float edge0, float edge1, float x)
    {
        if ((edge1 < edge0))
        {
            return (1.0f - _smoothstep(edge1, edge0, x));
        }
        float t = clampf((((x - edge0)) / maxf((edge1 - edge0), 1e-6f)), 0.0f, 1.0f);
        return ((t * t) * ((3.0f - (2.0f * t))));
    }

    public static float apply_landmark_terrain_grading(float x, float z, float base_h, Vector2 webwood_center = default)
    {
        float h = base_h;
        if (((((x > -1025.0f) && (x < -615.0f)) && (z > 10.0f)) && (z < 385.0f)))
        {
            float dx_sk = (x - SKEL_CAVE_MOUTH.X);
            if ((z < 342.0f))
            {
                float ridge_x = (1.0f - _smoothstep(108.0f, 196.0f, absf(dx_sk)));
                float ridge_z = (_smoothstep(340.0f, 310.0f, z) * _smoothstep(12.0f, 48.0f, z));
                float hill_w = (ridge_x * ridge_z);
                if ((hill_w > 0.002f))
                {
                    float undul = (((2.6f * sin(((x * 0.055f) + 0.4f))) * cos(((z * 0.060f) - 0.3f))) + (1.3f * sin(((x * 0.12f) - (z * 0.10f)))));
                    float barrow_h = (38.0f + undul);
                    h = lerpf(h, maxf(h, barrow_h), (hill_w * 0.92f));
                }
            }
            if (((z < 326.0f) && (z > 20.0f)))
            {
                float cov_x = (1.0f - _smoothstep(145.0f, 188.0f, absf(dx_sk)));
                float cov_z = (_smoothstep(326.0f, 314.0f, z) * _smoothstep(20.0f, 44.0f, z));
                h = maxf(h, lerpf(SKEL_FORECOURT_Y, 35.0f, (cov_x * cov_z)));
            }
            if ((((z >= 316.0f) && (z <= 372.0f)) && (absf(dx_sk) < 56.0f)))
            {
                float side_ridge = (clampf((((absf(dx_sk) - 8.5f)) / 15.0f), 0.0f, 1.0f) * ((1.0f - _smoothstep(28.0f, 52.0f, absf(dx_sk)))));
                float shoulder_z = (_smoothstep(358.0f, 336.0f, z) * _smoothstep(316.0f, 323.0f, z));
                h += ((side_ridge * shoulder_z) * 4.5f);
                float rav_x = (1.0f - _smoothstep(7.2f, 19.5f, absf(dx_sk)));
                float rav_z = (_smoothstep(368.0f, 338.0f, z) * _smoothstep(314.0f, 322.0f, z));
                float rav_t = (rav_x * rav_z);
                if ((rav_t > 0.002f))
                {
                    h = lerpf(h, SKEL_FORECOURT_Y, rav_t);
                }
            }
        }
        float bx = (x - RAT_WARREN_OFFSET.X);
        float bz = (z - RAT_WARREN_OFFSET.Y);
        if (((((bx > -378.0f) && (bx < -102.0f)) && (bz > 158.0f)) && (bz < 462.0f)))
        {
            float web_guard = 1.0f;
            float dx_b = (bx - RAT_WARREN_BAKED.X);
            float d_ruin = new Vector2((dx_b / 104.0f), (((bz - 336.0f)) / 106.0f)).Length();
            float rc_blend = (((1.0f - _smoothstep(0.52f, 1.0f, d_ruin))) * web_guard);
            h = lerpf(h, RAT_FORECOURT_Y, rc_blend);
            if ((((bz > 282.0f) && (bz < 438.0f)) && (absf(dx_b) < 98.0f)))
            {
                float ang = atan2((bz - 342.0f), dx_b);
                float shore_lobe = (((1.0f + (0.14f * sin(((ang * 3.0f) + 0.55f)))) + (0.09f * cos(((ang * 5.0f) - 0.9f)))) + (0.06f * sin(((dx_b * 0.055f) + (bz * 0.045f)))));
                float ell_r = (new Vector2((dx_b / 68.0f), (((bz - 342.0f)) / 56.0f)).Length() / shore_lobe);
                float outer_fade = ((((1.0f - _smoothstep(0.62f, 1.04f, ell_r))) * _smoothstep(282.0f, 294.0f, bz)) * web_guard);
                float d_core_plaza = maxf((absf(dx_b) / 14.5f), (absf((bz - 304.0f)) / 21.0f));
                float keep_plaza = (1.0f - _smoothstep(0.86f, 1.18f, d_core_plaza));
                float keep_causeway = ((((1.0f - _smoothstep(5.2f, 8.6f, absf(dx_b)))) * _smoothstep(278.0f, 286.0f, bz)) * ((1.0f - _smoothstep(378.0f, 395.0f, bz))));
                float keep_west_hall = (1.0f - _smoothstep(0.78f, 1.18f, new Vector2((((bx - ((RAT_WARREN_BAKED.X - 33.5f)))) / 10.5f), (((bz - 308.0f)) / 13.5f)).Length()));
                float keep_east_hall = (1.0f - _smoothstep(0.78f, 1.18f, new Vector2((((bx - ((RAT_WARREN_BAKED.X + 31.5f)))) / 10.5f), (((bz - 306.0f)) / 13.5f)).Length()));
                float keep_barbican = (1.0f - _smoothstep(0.76f, 1.15f, new Vector2((dx_b / 13.0f), (((bz - 354.5f)) / 8.5f)).Length()));
                float dry_island = clampf(maxf(maxf(keep_plaza, keep_causeway), maxf(maxf(keep_west_hall, keep_east_hall), keep_barbican)), 0.0f, 1.0f);
                float cistern_slot = ((((1.0f - _smoothstep(2.4f, 4.6f, absf((dx_b + 8.0f))))) * _smoothstep(282.0f, 286.0f, bz)) * ((1.0f - _smoothstep(293.0f, 298.0f, bz))));
                dry_island = clampf((dry_island - (cistern_slot * 0.92f)), 0.0f, 1.0f);
                float swamp_mask = (outer_fade * ((1.0f - dry_island)));
                if ((swamp_mask > 0.002f))
                {
                    float hummock = (sin(((bx * 0.13f) + (bz * 0.09f))) * cos(((bx * 0.07f) - (bz * 0.12f))));
                    float bog_target = (((RAT_SWAMP_WATER_Y - 0.56f)) + (hummock * 0.42f));
                    h = lerpf(h, bog_target, swamp_mask);
                }
            }
            float rx = (((bx - RAT_WARREN_BAKED.X)) / 76.0f);
            float rz = (((bz - 220.0f)) / 58.0f);
            float rd = sqrt(((rx * rx) + (rz * rz)));
            if ((rd < 1.35f))
            {
                float r_dome = (1.0f - _smoothstep(0.28f, 1.30f, rd));
                float r_crest = (RAT_FORECOURT_Y + (12.8f * r_dome));
                if ((bz > 262.0f))
                {
                    r_crest = lerpf(r_crest, RAT_FORECOURT_Y, _smoothstep(262.0f, 280.0f, bz));
                }
                h = maxf(h, r_crest);
            }
            if (((((bx > -312.0f) && (bx < -168.0f)) && (bz > 164.0f)) && (bz < 280.0f)))
            {
                float x_cov = (1.0f - _smoothstep(42.0f, 72.0f, absf((bx - RAT_WARREN_BAKED.X))));
                float z_cov = (((1.0f - _smoothstep(256.0f, 279.0f, bz))) * _smoothstep(166.0f, 184.0f, bz));
                h = maxf(h, lerpf(RAT_FORECOURT_Y, 34.5f, (x_cov * z_cov)));
            }
        }
        if (((absf((x - webwood_center.X)) < 58.0f) && (absf((z - webwood_center.Y)) < 58.0f)))
        {
            float d_sf = new Vector2((x - webwood_center.X), (z - webwood_center.Y)).Length();
            if ((d_sf < 48.0f))
            {
                float sf_w = (((1.0f - _smoothstep(14.0f, 48.0f, d_sf))) * 0.65f);
                h = lerpf(h, 54.5f, sf_w);
            }
        }
        if (((((x > 215.0f) && (x < 365.0f)) && (z > -315.0f)) && (z < -165.0f)))
        {
            Vector2 rel_w = new Vector2((x - WOLF_CRAG_CENTER.X), (z - WOLF_CRAG_CENTER.Y));
            float d_wf = rel_w.Length();
            if ((d_wf < 64.0f))
            {
                float wf_w = (((1.0f - _smoothstep(16.0f, 62.0f, d_wf))) * 0.78f);
                h = lerpf(h, 77.5f, wf_w);
            }
            if (((d_wf > 15.0f) && (d_wf < 62.0f)))
            {
                float north_arc = _smoothstep(-241.0f, -258.0f, z);
                float flank_spurs = (clampf((((absf(rel_w.X) - 14.0f)) / 18.0f), 0.0f, 1.0f) * ((1.0f - _smoothstep(-226.0f, -214.0f, z))));
                float ridge_env = ((clampf(maxf(north_arc, (flank_spurs * 0.75f)), 0.0f, 1.0f) * _smoothstep(15.0f, 26.0f, d_wf)) * ((1.0f - _smoothstep(38.0f, 60.0f, d_wf))));
                h += (ridge_env * ((5.2f + (1.8f * sin(((x * 0.14f) + (z * 0.11f)))))));
            }
        }
        if (((absf((x - ALPINE_HOTSPRING_CENTER.X)) < 86.0f) && (absf((z - ALPINE_HOTSPRING_CENTER.Y)) < 86.0f)))
        {
            Vector2 rel_hs = new Vector2((x - ALPINE_HOTSPRING_CENTER.X), (z - ALPINE_HOTSPRING_CENTER.Y));
            float d_hs = rel_hs.Length();
            if ((d_hs < 82.0f))
            {
                float cascade_u = rel_hs.Dot(new Vector2(0.7071f, 0.7071f));
                float step_h = ((73.0f + (2.8f * ((1.0f - _smoothstep(-8.5f, -5.5f, cascade_u))))) - (2.4f * _smoothstep(5.5f, 8.5f, cascade_u)));
                float d_up = new Vector2((rel_hs.X + 9.2f), (rel_hs.Y + 9.2f)).Length();
                float d_mid = rel_hs.Length();
                float d_lo = new Vector2((rel_hs.X - 8.6f), (rel_hs.Y - 8.6f)).Length();
                step_h -= (0.58f * ((1.0f - _smoothstep(2.6f, 4.2f, d_up))));
                step_h -= (0.68f * ((1.0f - _smoothstep(4.8f, 7.2f, d_mid))));
                step_h -= (0.58f * ((1.0f - _smoothstep(2.8f, 4.5f, d_lo))));
                float hs_t = (1.0f - _smoothstep(28.0f, 82.0f, d_hs));
                h = lerpf(h, step_h, hs_t);
                if (((d_hs > 16.5f) && (d_hs < 72.0f)))
                {
                    float back_arc = _smoothstep(-10.0f, -26.0f, cascade_u);
                    float ridge_w = ((back_arc * _smoothstep(16.5f, 28.0f, d_hs)) * ((1.0f - _smoothstep(48.0f, 72.0f, d_hs))));
                    h += (ridge_w * ((6.2f + (1.4f * sin(((x * 0.13f) - (z * 0.11f)))))));
                }
            }
        }
        if (((absf((x - MESA_OASIS_CENTER.X)) < 82.0f) && (absf((z - MESA_OASIS_CENTER.Y)) < 82.0f)))
        {
            Vector2 rel_oa = new Vector2((x - MESA_OASIS_CENTER.X), (z - MESA_OASIS_CENTER.Y));
            float d_oa = rel_oa.Length();
            if ((d_oa < 78.0f))
            {
                float along = rel_oa.Dot(new Vector2(0.80f, -0.60f));
                float across = rel_oa.Dot(new Vector2(0.60f, 0.80f));
                float wadi_meander = (across - (1.6f * sin((along * 0.14f))));
                float wadi_dip = ((1.65f * ((1.0f - _smoothstep(5.5f, 11.2f, absf(wadi_meander))))) * ((1.0f - _smoothstep(11.0f, 21.0f, absf(along)))));
                float oa_t = (1.0f - _smoothstep(24.0f, 78.0f, d_oa));
                h = lerpf(h, (46.0f - wadi_dip), oa_t);
                if (((d_oa > 16.5f) && (d_oa < 72.0f)))
                {
                    float cliff_side = _smoothstep(-9.0f, -21.0f, across);
                    float plateau_env = ((cliff_side * _smoothstep(16.5f, 25.5f, d_oa)) * ((1.0f - _smoothstep(46.0f, 72.0f, d_oa))));
                    h += (plateau_env * ((10.5f + (1.2f * cos(((x * 0.09f) + (z * 0.12f)))))));
                }
            }
        }
        if ((((shipwreck_cove_xz != Vector2.Zero) && (absf((x - shipwreck_cove_xz.X)) < 52.0f)) && (absf((z - shipwreck_cove_xz.Y)) < 52.0f)))
        {
            float theta_sw = atan2(2260.0f, 1060.0f);
            Vector2 tang_sw = new Vector2(-sin(theta_sw), cos(theta_sw));
            Vector2 outw_sw = new Vector2(cos(theta_sw), sin(theta_sw));
            Vector2 prom_c = ((shipwreck_cove_xz - (tang_sw * 17.5f)) - (outw_sw * 11.5f));
            float d_prom = new Vector2((x - prom_c.X), (z - prom_c.Y)).Length();
            if ((d_prom < 24.0f))
            {
                float prom_w = (1.0f - _smoothstep(6.0f, 24.0f, d_prom));
                h += (prom_w * ((4.2f + (0.8f * sin(((x * 0.18f) + (z * 0.16f)))))));
            }
            Vector2 tp_a = ((shipwreck_cove_xz - (tang_sw * 11.2f)) + (outw_sw * 2.4f));
            Vector2 tp_b = ((shipwreck_cove_xz - (tang_sw * 6.8f)) + (outw_sw * 3.8f));
            float tp_a_w = (1.0f - _smoothstep(2.4f, 4.5f, new Vector2((x - tp_a.X), (z - tp_a.Y)).Length()));
            float tp_b_w = (1.0f - _smoothstep(2.0f, 3.8f, new Vector2((x - tp_b.X), (z - tp_b.Y)).Length()));
            h = lerpf(h, 0.08f, (tp_a_w * 0.85f));
            h = lerpf(h, 0.08f, (tp_b_w * 0.85f));
        }
        return h;
    }

    public static bool is_quad_in_extra_cutout(Vector3 v00, Vector3 v10, Vector3 v01, Vector3 v11)
    {
        float cx = (0.25f * ((((v00.X + v10.X) + v01.X) + v11.X)));
        float cz = (0.25f * ((((v00.Z + v10.Z) + v01.Z) + v11.Z)));
        if (((((cx >= SKEL_CUTOUT_MIN.X) && (cx <= SKEL_CUTOUT_MAX.X)) && (cz >= SKEL_CUTOUT_MIN.Y)) && (cz <= SKEL_CUTOUT_MAX.Y)))
        {
            return true;
        }
        if (((((cx >= RAT_CUTOUT_MIN.X) && (cx <= RAT_CUTOUT_MAX.X)) && (cz >= RAT_CUTOUT_MIN.Y)) && (cz <= RAT_CUTOUT_MAX.Y)))
        {
            return true;
        }
        return false;
    }
    // Road geometry is read on hot foliage and habitat placement paths. Keep the
    // authored points in managed memory; only the one Webwood endpoint varies.
    // No per-layout cache means arbitrary centers cannot produce stale geometry.
    private readonly record struct RoadSegment(Vector2 Start, Vector2 End, bool EndsAtWebwood = false)
    {
        public Vector2 EndFor(Vector2 webwoodCenter) => EndsAtWebwood ? webwoodCenter : End;
    }

    private static readonly RoadSegment[] Roads =
    {
        new(new Vector2(-6.0f, -17.0f), new Vector2(-16.0f, -28.0f)),
        new(new Vector2(-16.0f, -28.0f), new Vector2(-20.0f, -38.0f)),
        new(new Vector2(-6.0f, 15.0f), new Vector2(-105.0f, 140.0f)),
        new(new Vector2(-105.0f, 140.0f), new Vector2(-220.0f, 260.0f)),
        new(new Vector2(-220.0f, 260.0f), SPIDER_TRAIL_START),
        new(SPIDER_TRAIL_START, SPIDER_TRAIL_BEND),
        new(SPIDER_TRAIL_BEND, default, EndsAtWebwood: true),
        new(new Vector2(12.0f, 15.0f), new Vector2(215.0f, 185.0f)),
        new(new Vector2(215.0f, 185.0f), new Vector2(375.0f, 442.0f)),
        new(new Vector2(375.0f, 442.0f), new Vector2(460.0f, 442.0f)),
        new(new Vector2(460.0f, 442.0f), new Vector2(460.0f, 490.0f)),
        new(new Vector2(460.0f, 442.0f), RAT_WARREN_MOUTH),
        new(SPIDER_TRAIL_START, new Vector2(-530.0f, 316.0f)),
        new(new Vector2(-530.0f, 316.0f), new Vector2(-820.0f, 344.0f)),
        new(new Vector2(-820.0f, 344.0f), SKEL_CAVE_MOUTH),
        new(new Vector2(18.0f, -14.0f), new Vector2(150.0f, -125.0f)),
        new(new Vector2(150.0f, -125.0f), new Vector2(286.0f, -218.0f)),
        new(new Vector2(286.0f, -218.0f), WOLF_CRAG_CENTER),
        new(new Vector2(150.0f, -125.0f), new Vector2(82.0f, -390.0f)),
        new(new Vector2(82.0f, -390.0f), new Vector2(28.0f, -610.0f)),
        new(new Vector2(28.0f, -610.0f), new Vector2(16.0f, -738.0f)),
        new(new Vector2(-530.0f, 316.0f), new Vector2(-685.0f, 165.0f)),
        new(new Vector2(-685.0f, 165.0f), new Vector2(-815.0f, 18.0f)),
        new(new Vector2(-815.0f, 18.0f), new Vector2(-898.0f, -88.0f)),
    };

    // The road-texture builder needs writable Godot arrays for its temporary spurs.
    public static List<GArray> get_world_road_segments(Vector2 webwood_center = default)
    {
        var result = new List<GArray>(Roads.Length);
        foreach (var road in Roads)
            result.Add(new GArray { road.Start, road.EndFor(webwood_center) });
        return result;
    }

    public static List<Vector2> get_roadside_turnout_candidates()
    {
        return new List<Vector2> { new Vector2(-62.0f, 92.0f), new Vector2(-175.0f, 212.0f), new Vector2(108.0f, 96.0f), new Vector2(292.0f, 310.0f), new Vector2(102.0f, -78.0f), new Vector2(-525.0f, 326.0f) };
    }

    public static GDict get_closest_road_frame(Vector2 xz, Vector2 webwood_center = default)
    {
        float best_d = 1e6f;
        Vector2 best_closest = xz;
        Vector2 best_dir = new Vector2(1.0f, 0.0f);
        foreach (var road in Roads)
        {
            Vector2 a = road.Start;
            Vector2 b = road.EndFor(webwood_center);
            Vector2 ab = (b - a);
            float l2 = ab.LengthSquared();
            float t = clampf((((xz - a)).Dot(ab) / maxf(l2, 1e-6f)), 0.0f, 1.0f);
            Vector2 c = (a + (ab * t));
            float d = xz.DistanceTo(c);
            if ((d < best_d))
            {
                best_d = d;
                best_closest = c;
                best_dir = ((l2 > 1e-6f) ? ab.Normalized() : new Vector2(1.0f, 0.0f));
            }
        }
        Vector2 normal = (xz - best_closest);
        if ((normal.LengthSquared() < 1e-4f))
        {
            normal = new Vector2(-best_dir.Y, best_dir.X);
        }
        else
        {
            normal = normal.Normalized();
        }
        return new GDict { { "point", best_closest }, { "tangent", best_dir }, { "normal", normal }, { "dist", best_d } };
    }

    public static float _seg_dist_sq_2d(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = (b - a);
        float l2 = ab.LengthSquared();
        if ((l2 <= 1e-6f))
        {
            return p.DistanceSquaredTo(a);
        }
        float t = clampf((((p - a)).Dot(ab) / l2), 0.0f, 1.0f);
        return p.DistanceSquaredTo((a + (ab * t)));
    }

    public static float min_dist_to_world_road(float x, float z, Vector2 webwood_center = default)
    {
        if (((((x < -940.0f) || (x > 480.0f)) || (z < -765.0f)) || (z > 505.0f)))
        {
            return 1e6f;
        }
        Vector2 p = new Vector2(x, z);
        float d2_min = 1e12f;
        foreach (var road in Roads)
        {
            float d2 = _seg_dist_sq_2d(p, road.Start, road.EndFor(webwood_center));
            if ((d2 < d2_min))
            {
                d2_min = d2;
            }
        }
        return sqrt(d2_min);
    }

    public static Vector2 project_off_world_road(Vector2 xz, float min_clearance = 7.5f, Vector2 webwood_center = default)
    {
        Vector2 @out = xz;
        for (int _pass = 0; _pass < 2; _pass++)
        {
            float best_d = 1e6f;
            Vector2 best_closest = @out;
            Vector2 best_dir = new Vector2(1.0f, 0.0f);
            foreach (var road in Roads)
            {
                Vector2 a = road.Start;
                Vector2 b = road.EndFor(webwood_center);
                Vector2 ab = (b - a);
                float l2 = ab.LengthSquared();
                float t = clampf((((@out - a)).Dot(ab) / maxf(l2, 1e-6f)), 0.0f, 1.0f);
                Vector2 c = (a + (ab * t));
                float d = @out.DistanceTo(c);
                if ((d < best_d))
                {
                    best_d = d;
                    best_closest = c;
                    best_dir = ((l2 > 1e-6f) ? ab.Normalized() : new Vector2(0.0f, 1.0f));
                }
            }
            if ((best_d >= min_clearance))
            {
                break;
            }
            Vector2 normal = (@out - best_closest);
            if ((normal.LengthSquared() < 1e-4f))
            {
                normal = new Vector2(-best_dir.Y, best_dir.X);
            }
            else
            {
                normal = normal.Normalized();
            }
            @out = (best_closest + (normal * min_clearance));
        }
        return @out;
    }

    public static bool is_in_landmark_exclusion(float x, float z, bool is_grass = false, Vector2 webwood_center = default)
    {
        if (((((x >= -845.0f) && (x <= -795.0f)) && (z >= 306.0f)) && (z <= 360.0f)))
        {
            if ((!(is_grass) && (((((x >= -832.0f) && (x <= -808.0f)) && (z >= 310.0f)) && (z <= 356.0f)))))
            {
                return true;
            }
            if ((!(is_grass) && (new Vector2((x - SKEL_CAVE_MOUTH.X), (z - SKEL_CAVE_MOUTH.Y)).Length() < 16.0f)))
            {
                return true;
            }
            if (((((is_grass && (x >= -828.0f)) && (x <= -812.0f)) && (z >= 313.0f)) && (z <= 348.5f)))
            {
                return true;
            }
        }
        float rbx = (x - RAT_WARREN_OFFSET.X);
        float rbz = (z - RAT_WARREN_OFFSET.Y);
        if (((((rbx >= -304.0f) && (rbx <= -176.0f)) && (rbz >= 256.0f)) && (rbz <= 392.0f)))
        {
            if (!(is_grass))
            {
                return true;
            }
            if (((((((((rbx >= -254.0f) && (rbx <= -226.0f)) && (rbz >= 274.0f)) && (rbz <= 326.5f))) || (((((rbx >= -247.5f) && (rbx <= -232.5f)) && (rbz >= 326.5f)) && (rbz <= 382.5f)))) || (((((rbx >= -278.5f) && (rbx <= -251.0f)) && (rbz >= 294.0f)) && (rbz <= 322.0f)))) || (((((rbx >= -229.0f) && (rbx <= -202.0f)) && (rbz >= 290.0f)) && (rbz <= 322.0f)))))
            {
                return true;
            }
        }
        float d_wolf_c = new Vector2((x - WOLF_CRAG_CENTER.X), (z - WOLF_CRAG_CENTER.Y)).Length();
        float d_wolf_hollow = new Vector2((x - WOLF_CRAG_CENTER.X), (z - ((WOLF_CRAG_CENTER.Y - 4.8f)))).Length();
        if ((((!(is_grass) && (d_wolf_c < 19.5f))) || ((is_grass && (((d_wolf_c < 13.0f) || (d_wolf_hollow < 13.0f)))))))
        {
            return true;
        }
        float d_spider_c = new Vector2((x - webwood_center.X), (z - webwood_center.Y)).Length();
        if ((((!(is_grass) && (d_spider_c < 11.0f))) || ((is_grass && (d_spider_c < 5.0f)))))
        {
            return true;
        }
        float d_road = min_dist_to_world_road(x, z, webwood_center);
        if (is_grass)
        {
            if ((d_road < 5.6f))
            {
                return true;
            }
        }
        else
        {
            float road_clear = ((d_spider_c < 165.0f) ? 5.4f : 7.2f);
            if ((d_road < road_clear))
            {
                return true;
            }
        }
        Vector2 rel_hs_ex = new Vector2((x - ALPINE_HOTSPRING_CENTER.X), (z - ALPINE_HOTSPRING_CENTER.Y));
        if (((absf(rel_hs_ex.X) < 32.0f) && (absf(rel_hs_ex.Y) < 32.0f)))
        {
            float hs_along = rel_hs_ex.Dot(new Vector2(0.7071f, 0.7071f));
            float hs_perp = rel_hs_ex.Dot(new Vector2(-0.7071f, 0.7071f));
            float hs_ell = new Vector2((hs_along / 20.5f), (hs_perp / 12.5f)).Length();
            if ((((!(is_grass) && (hs_ell < 1.45f))) || ((is_grass && (hs_ell < 0.96f)))))
            {
                return true;
            }
        }
        Vector2 rel_oa_ex = new Vector2((x - MESA_OASIS_CENTER.X), (z - MESA_OASIS_CENTER.Y));
        if (((absf(rel_oa_ex.X) < 32.0f) && (absf(rel_oa_ex.Y) < 32.0f)))
        {
            float oa_along = rel_oa_ex.Dot(new Vector2(0.80f, -0.60f));
            float oa_perp = rel_oa_ex.Dot(new Vector2(0.60f, 0.80f));
            float oa_ell = new Vector2((oa_along / 20.0f), (oa_perp / 12.0f)).Length();
            if ((((!(is_grass) && (oa_ell < 1.50f))) || ((is_grass && (oa_ell < 0.96f)))))
            {
                return true;
            }
        }
        float d_sw_ex = new Vector2((x - shipwreck_cove_xz.X), (z - shipwreck_cove_xz.Y)).Length();
        if ((((!(is_grass) && (d_sw_ex < 28.0f))) || ((is_grass && (d_sw_ex < 14.5f)))))
        {
            return true;
        }
        foreach (Vector2 poi_xz in roadside_poi_spots)
        {
            float d_poi = new Vector2((x - poi_xz.X), (z - poi_xz.Y)).Length();
            if ((((!(is_grass) && (d_poi < 9.5f))) || ((is_grass && (d_poi < 5.2f)))))
            {
                return true;
            }
        }
        return false;
    }

    public static bool is_in_extra_subdiv_box(float x0, float x1, float z0, float z1)
    {
        bool in_skel = ((((x1 > SKEL_SUBDIV_MIN.X) && (x0 < SKEL_SUBDIV_MAX.X)) && (z1 > SKEL_SUBDIV_MIN.Y)) && (z0 < SKEL_SUBDIV_MAX.Y));
        if (in_skel)
        {
            return true;
        }
        bool in_rat = ((((x1 > RAT_SUBDIV_MIN.X) && (x0 < RAT_SUBDIV_MAX.X)) && (z1 > RAT_SUBDIV_MIN.Y)) && (z0 < RAT_SUBDIV_MAX.Y));
        if (in_rat)
        {
            return true;
        }
        bool in_spider = ((((x1 > -445.0f) && (x0 < -375.0f)) && (z1 > 445.0f)) && (z0 < 515.0f));
        if (in_spider)
        {
            return true;
        }
        bool in_wolf = ((((x1 > 230.0f) && (x0 < 350.0f)) && (z1 > -305.0f)) && (z0 < -180.0f));
        if (in_wolf)
        {
            return true;
        }
        bool in_hotsprings = ((((x1 > ((ALPINE_HOTSPRING_CENTER.X - 62.0f))) && (x0 < ((ALPINE_HOTSPRING_CENTER.X + 62.0f)))) && (z1 > ((ALPINE_HOTSPRING_CENTER.Y - 62.0f)))) && (z0 < ((ALPINE_HOTSPRING_CENTER.Y + 62.0f))));
        if (in_hotsprings)
        {
            return true;
        }
        bool in_oasis = ((((x1 > ((MESA_OASIS_CENTER.X - 62.0f))) && (x0 < ((MESA_OASIS_CENTER.X + 62.0f)))) && (z1 > ((MESA_OASIS_CENTER.Y - 62.0f)))) && (z0 < ((MESA_OASIS_CENTER.Y + 62.0f))));
        if (in_oasis)
        {
            return true;
        }
        if ((shipwreck_cove_xz != Vector2.Zero))
        {
            return ((((x1 > ((shipwreck_cove_xz.X - 45.0f))) && (x0 < ((shipwreck_cove_xz.X + 45.0f)))) && (z1 > ((shipwreck_cove_xz.Y - 45.0f)))) && (z0 < ((shipwreck_cove_xz.Y + 45.0f))));
        }
        return false;
    }

    public static bool is_in_extra_cave(float x, float z, float foot_y, float overworld_h)
    {
        Vector2 sk_min = new Vector2(minf(SKEL_BOX_MIN.X, skel_dungeon_bounds_min.X), minf(SKEL_BOX_MIN.Y, skel_dungeon_bounds_min.Y));
        Vector2 sk_max = new Vector2(maxf(SKEL_BOX_MAX.X, skel_dungeon_bounds_max.X), maxf(SKEL_BOX_MAX.Y, skel_dungeon_bounds_max.Y));
        if (((((x >= SKEL_CUTOUT_MIN.X) && (x <= SKEL_CUTOUT_MAX.X)) && (z >= SKEL_CUTOUT_MIN.Y)) && (z <= (SKEL_CUTOUT_MAX.Y + 2.5f))))
        {
            return true;
        }
        if (((((x >= sk_min.X) && (x <= sk_max.X)) && (z >= sk_min.Y)) && (z <= sk_max.Y)))
        {
            if ((foot_y < (overworld_h - 1.5f)))
            {
                return true;
            }
        }
        if (((((x >= RAT_CUTOUT_MIN.X) && (x <= RAT_CUTOUT_MAX.X)) && (z >= RAT_CUTOUT_MIN.Y)) && (z <= (RAT_CUTOUT_MAX.Y + 1.5f))))
        {
            return true;
        }
        if (((((x >= RAT_BOX_MIN.X) && (x <= RAT_BOX_MAX.X)) && (z >= RAT_BOX_MIN.Y)) && (z <= RAT_BOX_MAX.Y)))
        {
            if ((foot_y < (overworld_h - 2.0f)))
            {
                return true;
            }
        }
        return false;
    }

    public static Vector4 sample_skeleton_cave_floor(float x, float z)
    {
        if ((((z >= 289.0f) && (z <= 332.0f)) && (absf((x - SKEL_CAVE_MOUTH.X)) <= 8.2f)))
        {
            float t = clampf((((326.0f - z)) / 37.0f), 0.0f, 1.0f);
            float y = lerpf(SKEL_FORECOURT_Y, SKEL_UPPER_Y, t);
            float slope_dz = (((SKEL_UPPER_Y - SKEL_FORECOURT_Y)) / 37.0f);
            Vector3 n = new Vector3(0.0f, 1.0f, -slope_dz).Normalized();
            return new Vector4(n.X, n.Y, n.Z, y);
        }
        foreach (GDict room in skel_dungeon_rooms)
        {
            Vector2 c = VVec2(room["center"]);
            Vector2 half = VVec2(room["half"]);
            if (((absf((x - c.X)) <= (half.X + 1.0f)) && (absf((z - c.Y)) <= (half.Y + 1.0f))))
            {
                return new Vector4(0.0f, 1.0f, 0.0f, VFloat(room["floor_y"]));
            }
        }
        Vector2 p = new Vector2(x, z);
        foreach (GDict corr in skel_dungeon_corridors)
        {
            Vector2 a = VVec2(corr["a"]);
            Vector2 b = VVec2(corr["b"]);
            Vector2 ab = (b - a);
            float ab_len = ab.Length();
            if ((ab_len < 0.05f))
            {
                continue;
            }
            Vector2 dir = (ab / ab_len);
            Vector2 rel = (p - a);
            float along = rel.Dot(dir);
            float perp = absf(rel.Dot(new Vector2(-dir.Y, dir.X)));
            float half_w = (float)(DFloat(corr, "half_w", 3.4f));
            if ((((perp <= (half_w + 1.2f)) && (along >= -1.2f)) && (along <= (ab_len + 1.2f))))
            {
                float t_c = clampf((along / ab_len), 0.0f, 1.0f);
                float y_a = VFloat(corr["y_a"]);
                float y_b = VFloat(corr["y_b"]);
                float y_c = lerpf(y_a, y_b, t_c);
                Vector3 t3 = new Vector3((dir.X * ab_len), (y_b - y_a), (dir.Y * ab_len)).Normalized();
                Vector3 r3 = new Vector3(-dir.Y, 0.0f, dir.X);
                Vector3 nc = r3.Cross(t3).Normalized();
                if ((nc.Y < 0.0f))
                {
                    nc = -nc;
                }
                return new Vector4(nc.X, nc.Y, nc.Z, y_c);
            }
        }
        return new Vector4(0.0f, 1.0f, 0.0f, SKEL_UPPER_Y);
    }

    public static Vector4 sample_rat_warren_floor(float z, float x = -240.0f)
    {
        bool is_world = (x > 0.0f);
        float bz = (is_world ? (z - RAT_WARREN_OFFSET.Y) : z);
        float bx = (is_world ? (x - RAT_WARREN_OFFSET.X) : x);
        if (((bz >= 258.0f) && (bz <= 284.0f)))
        {
            float t = clampf((((278.0f - bz)) / 20.0f), 0.0f, 1.0f);
            float y = lerpf(RAT_FORECOURT_Y, RAT_VAULT_Y, t);
            float slope_dz = (((RAT_VAULT_Y - RAT_FORECOURT_Y)) / 20.0f);
            Vector3 n = new Vector3(0.0f, 1.0f, -slope_dz).Normalized();
            return new Vector4(n.X, n.Y, n.Z, y);
        }
        if (((bz >= 203.0f) && (bz <= 232.0f)))
        {
            float ts = clampf((((232.0f - bz)) / 29.0f), 0.0f, 1.0f);
            float ys = lerpf(RAT_VAULT_Y, RAT_SANCTUM_Y, ts);
            float sd = (((RAT_SANCTUM_Y - RAT_VAULT_Y)) / 29.0f);
            Vector3 ns = new Vector3(0.0f, 1.0f, -sd).Normalized();
            return new Vector4(ns.X, ns.Y, ns.Z, ys);
        }
        if ((bz < 203.0f))
        {
            float plateau_w = (((1.0f - _smoothstep(7.5f, 11.5f, absf((bx - RAT_WARREN_BAKED.X))))) * _smoothstep(190.0f, 185.0f, bz));
            return new Vector4(0.0f, 1.0f, 0.0f, (RAT_SANCTUM_Y + (1.45f * plateau_w)));
        }
        if ((((bx > -199.5f) && (bz > 233.0f)) && (bz < 250.0f)))
        {
            float shelf_w = _smoothstep(-199.5f, -196.5f, bx);
            return new Vector4(0.0f, 1.0f, 0.0f, (RAT_VAULT_Y + (1.50f * shelf_w)));
        }
        return new Vector4(0.0f, 1.0f, 0.0f, RAT_VAULT_Y);
    }

    public static Vector4 sample_extra_cave_floor(float x, float z, float foot_y, float overworld_h)
    {
        Vector2 sk_min = new Vector2(minf(SKEL_BOX_MIN.X, skel_dungeon_bounds_min.X), minf(SKEL_BOX_MIN.Y, skel_dungeon_bounds_min.Y));
        Vector2 sk_max = new Vector2(maxf(SKEL_BOX_MAX.X, skel_dungeon_bounds_max.X), maxf(SKEL_BOX_MAX.Y, skel_dungeon_bounds_max.Y));
        if (((((x >= sk_min.X) && (x <= sk_max.X)) && (z >= sk_min.Y)) && (z <= (sk_max.Y + 6.0f))))
        {
            if (((((((x >= SKEL_CUTOUT_MIN.X) && (x <= SKEL_CUTOUT_MAX.X)) && (z >= SKEL_CUTOUT_MIN.Y)) && (z <= (SKEL_CUTOUT_MAX.Y + 2.5f)))) || (foot_y < (overworld_h - 1.5f))))
            {
                return sample_skeleton_cave_floor(x, z);
            }
        }
        if (((((x >= RAT_BOX_MIN.X) && (x <= RAT_BOX_MAX.X)) && (z >= RAT_BOX_MIN.Y)) && (z <= (RAT_BOX_MAX.Y + 6.0f))))
        {
            if (((((((x >= RAT_CUTOUT_MIN.X) && (x <= RAT_CUTOUT_MAX.X)) && (z >= RAT_CUTOUT_MIN.Y)) && (z <= (RAT_CUTOUT_MAX.Y + 1.5f)))) || (foot_y < (overworld_h - 2.0f))))
            {
                return sample_rat_warren_floor(z, x);
            }
        }
        return new Vector4(0.0f, 1.0f, 0.0f, overworld_h);
    }

    public static float eval_underground_atmosphere(Vector3 cam_pos)
    {
        float factor = 0.0f;
        Vector2 sk_min = new Vector2(minf(SKEL_BOX_MIN.X, skel_dungeon_bounds_min.X), minf(SKEL_BOX_MIN.Y, skel_dungeon_bounds_min.Y));
        Vector2 sk_max = new Vector2(maxf(SKEL_BOX_MAX.X, skel_dungeon_bounds_max.X), maxf(SKEL_BOX_MAX.Y, skel_dungeon_bounds_max.Y));
        if ((((((cam_pos.X >= (sk_min.X - 4.0f)) && (cam_pos.X <= (sk_max.X + 4.0f))) && (cam_pos.Z >= (sk_min.Y - 4.0f))) && (cam_pos.Z <= 326.0f)) && (cam_pos.Y < 26.5f)))
        {
            float in_z = _smoothstep(324.0f, 302.0f, cam_pos.Z);
            float in_y = (1.0f - _smoothstep(18.0f, 25.0f, cam_pos.Y));
            factor = maxf(factor, (in_z * in_y));
        }
        float rbx = (cam_pos.X - RAT_WARREN_OFFSET.X);
        float rbz = (cam_pos.Z - RAT_WARREN_OFFSET.Y);
        if ((((((rbx >= -294.0f) && (rbx <= -186.0f)) && (rbz >= 174.0f)) && (rbz <= 282.0f)) && (cam_pos.Y < 26.5f)))
        {
            float in_rz = _smoothstep(280.0f, 264.0f, rbz);
            float in_ry = (1.0f - _smoothstep(22.0f, 26.0f, cam_pos.Y));
            factor = maxf(factor, (in_rz * in_ry));
        }
        return clampf(factor, 0.0f, 1.0f);
    }

    public static bool is_in_sticky_web(Vector3 pos)
    {
        if ((sticky_web_zones.Count == 0))
        {
            return false;
        }
        if (((absf((pos.X - SPIDER_FOREST_CENTER.X)) > SPIDER_FOREST_RADIUS) || (absf((pos.Z - SPIDER_FOREST_CENTER.Y)) > SPIDER_FOREST_RADIUS)))
        {
            return false;
        }
        Vector2 px = new Vector2(pos.X, pos.Z);
        foreach (GDict z in sticky_web_zones)
        {
            Vector2 c = VVec2(z["xz"]);
            float r = VFloat(z["radius"]);
            if ((px.DistanceSquaredTo(c) <= (r * r)))
            {
                return true;
            }
        }
        return false;
    }

    public static string describe_zone(Vector3 pos, float overworld_h, Vector2 webwood_center = default)
    {
        Vector2 sk_min = new Vector2(minf(SKEL_BOX_MIN.X, skel_dungeon_bounds_min.X), minf(SKEL_BOX_MIN.Y, skel_dungeon_bounds_min.Y));
        Vector2 sk_max = new Vector2(maxf(SKEL_BOX_MAX.X, skel_dungeon_bounds_max.X), maxf(SKEL_BOX_MAX.Y, skel_dungeon_bounds_max.Y));
        if (((((pos.X >= sk_min.X) && (pos.X <= sk_max.X)) && (pos.Z >= sk_min.Y)) && (pos.Z <= (sk_max.Y + 8.0f))))
        {
            if (((pos.Y < (overworld_h - 1.2f)) || ((((((pos.X >= -826.5f) && (pos.X <= -813.5f)) && (pos.Z >= 312.0f)) && (pos.Z <= 327.0f)) && (pos.Y < 27.5f)))))
            {
                if ((pos.Z >= 290.0f))
                {
                    return "Skeleton Catacombs · Barrow Descent";
                }
                foreach (GDict room in skel_dungeon_rooms)
                {
                    Vector2 c = VVec2(room["center"]);
                    Vector2 half = VVec2(room["half"]);
                    if (((absf((pos.X - c.X)) <= (half.X + 1.0f)) && (absf((pos.Z - c.Y)) <= (half.Y + 1.0f))))
                    {
                        return Format("Skeleton Catacombs · %s", str(DStr(room, "title", "Vault")));
                    }
                }
                return "Skeleton Catacombs · Passage";
            }
        }
        if ((((((pos.X >= RAT_BOX_MIN.X) && (pos.X <= RAT_BOX_MAX.X)) && (pos.Z >= RAT_BOX_MIN.Y)) && (pos.Z <= (RAT_BOX_MAX.Y + 6.0f))) && (pos.Y < (overworld_h - 1.5f))))
        {
            float rbx = (pos.X - RAT_WARREN_OFFSET.X);
            float rbz = (pos.Z - RAT_WARREN_OFFSET.Y);
            if ((rbz < 215.0f))
            {
                return "Rat Warren · King's Deep Brood Hollow";
            }
            else if ((rbx < -256.0f))
            {
                return "Rat Warren · West Sump & Cistern";
            }
            else if ((rbx > -224.0f))
            {
                return "Rat Warren · East Root Larder";
            }
            return "Rat Warren · Winding Burrows";
        }
        if ((new Vector2((pos.X - RAT_WARREN_MOUTH.X), (pos.Z - ((RAT_WARREN_MOUTH.Y + 42.0f)))).Length() <= 94.0f))
        {
            return "Sunken Swamp Ruins · Rat Territory";
        }
        if ((new Vector2((pos.X - webwood_center.X), (pos.Z - webwood_center.Y)).Length() <= 68.0f))
        {
            return "Webwood Spider Forest";
        }
        if ((new Vector2((pos.X - WOLF_CRAG_CENTER.X), (pos.Z - WOLF_CRAG_CENTER.Y)).Length() <= 82.0f))
        {
            return "Howlcrest Wolf Territory";
        }
        if ((new Vector2((pos.X - 590.0f), (pos.Z - 2200.0f)).Length() <= 135.0f))
        {
            return "Slimebrook Village";
        }
        if ((new Vector2((pos.X - 670.0f), (pos.Z - 2447.0f)).Length() <= 115.0f))
        {
            return "Slimebrook Fishing Harbor";
        }
        if (((((pos.X >= -260.0f) && (pos.X <= 80.0f)) && (pos.Z >= -320.0f)) && (pos.Z <= 80.0f)))
        {
            if ((pos.Y < (overworld_h - 2.2f)))
            {
                return "Crystal Cave Interior";
            }
            else if ((new Vector2((pos.X - (-24.0f)), (pos.Z - (-52.0f))).Length() <= 45.0f))
            {
                return "Crystal Cave Entrance";
            }
            else if ((new Vector2((pos.X - (-109.0f)), (pos.Z - (-87.0f))).Length() <= 45.0f))
            {
                return "Crystal Cave Skylight Hill";
            }
        }
        if ((new Vector2(pos.X, pos.Z).Length() <= 140.0f))
        {
            return "Spawn Meadow & Forest";
        }
        if ((new Vector2((pos.X - ALPINE_HOTSPRING_CENTER.X), (pos.Z - ALPINE_HOTSPRING_CENTER.Y)).Length() <= 55.0f))
        {
            return "Alpine Hot Springs";
        }
        if ((new Vector2((pos.X - MESA_OASIS_CENTER.X), (pos.Z - MESA_OASIS_CENTER.Y)).Length() <= 60.0f))
        {
            return "Amber Mesa Oasis";
        }
        if ((new Vector2((pos.X - shipwreck_cove_xz.X), (pos.Z - shipwreck_cove_xz.Y)).Length() <= 75.0f))
        {
            return "Shipwreck Cove & Tide Pools";
        }
        if ((pos.Z < -450.0f))
        {
            return "Northern Alpine Foothills";
        }
        if ((pos.X < -450.0f))
        {
            return "Western Mesa & Woodlands";
        }
        if ((pos.Z > 1800.0f))
        {
            return "Southern Coastline";
        }
        return "Emerald Forest Valley";
    }
}
