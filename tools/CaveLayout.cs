using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class CaveLayout : RefCounted
{
    public static readonly Vector3 ORIGIN = new Vector3(-24.0f, 27.2f, -52.0f);
    public static readonly Vector2 FWD_XZ = new Vector2(-0.425105f, -0.905144f);
    public static readonly Vector2 RIGHT_XZ = new Vector2(0.905144f, -0.425105f);
    public const float MOUNTAIN_SURFACE_OVER_HALL = 56.5f;
    public static readonly GDict TUNNELS = new GDict { { "twilight_passage", new GArray { new GDict { { "p", new Vector3(0.0f, 27.2f, -3.5f) }, { "w", 11.0f }, { "h", 7.4f } }, new GDict { { "p", new Vector3(-2.0f, 25.9f, 12.0f) }, { "w", 10.8f }, { "h", 7.8f } }, new GDict { { "p", new Vector3(-10.5f, 24.4f, 26.0f) }, { "w", 11.5f }, { "h", 8.8f } }, new GDict { { "p", new Vector3(-22.0f, 23.4f, 35.5f) }, { "w", 12.0f }, { "h", 9.0f } }, new GDict { { "p", new Vector3(-32.0f, 23.5f, 40.5f) }, { "w", 12.8f }, { "h", 9.5f } } } }, { "hall_throat", new GArray { new GDict { { "p", new Vector3(-32.0f, 23.5f, 40.5f) }, { "w", 13.5f }, { "h", 10.5f } }, new GDict { { "p", new Vector3(-40.0f, 20.8f, 49.0f) }, { "w", 15.0f }, { "h", 13.0f } }, new GDict { { "p", new Vector3(-48.5f, 18.5f, 58.0f) }, { "w", 17.5f }, { "h", 16.0f } } } }, { "stream_grotto", new GArray { new GDict { { "p", new Vector3(-44.0f, 18.5f, 88.5f) }, { "w", 10.6f }, { "h", 8.4f } }, new GDict { { "p", new Vector3(-35.0f, 17.6f, 95.0f) }, { "w", 9.6f }, { "h", 7.6f } }, new GDict { { "p", new Vector3(-20.0f, 17.1f, 99.5f) }, { "w", 9.6f }, { "h", 7.6f } }, new GDict { { "p", new Vector3(-7.0f, 16.5f, 92.5f) }, { "w", 9.6f }, { "h", 7.6f } }, new GDict { { "p", new Vector3(0.5f, 15.9f, 78.0f) }, { "w", 9.4f }, { "h", 7.4f } }, new GDict { { "p", new Vector3(2.0f, 15.4f, 63.0f) }, { "w", 9.8f }, { "h", 7.8f } } } }, { "deep_descent", new GArray { new GDict { { "p", new Vector3(5.5f, 15.1f, 52.5f) }, { "w", 11.4f }, { "h", 9.2f } }, new GDict { { "p", new Vector3(14.5f, 14.5f, 49.5f) }, { "w", 12.2f }, { "h", 9.2f } }, new GDict { { "p", new Vector3(26.5f, 13.6f, 55.5f) }, { "w", 12.6f }, { "h", 9.4f } }, new GDict { { "p", new Vector3(36.0f, 12.5f, 70.0f) }, { "w", 13.0f }, { "h", 9.5f } }, new GDict { { "p", new Vector3(40.0f, 11.2f, 92.0f) }, { "w", 13.8f }, { "h", 10.0f } }, new GDict { { "p", new Vector3(38.0f, 10.1f, 112.0f) }, { "w", 14.5f }, { "h", 10.2f } } } }, { "lake_tunnel", new GArray { new GDict { { "p", new Vector3(38.0f, 10.1f, 112.0f) }, { "w", 14.5f }, { "h", 10.2f } }, new GDict { { "p", new Vector3(35.5f, 9.4f, 121.0f) }, { "w", 14.8f }, { "h", 10.6f } }, new GDict { { "p", new Vector3(28.5f, 8.6f, 129.0f) }, { "w", 15.5f }, { "h", 11.2f } }, new GDict { { "p", new Vector3(19.5f, 7.9f, 134.8f) }, { "w", 16.5f }, { "h", 11.8f } }, new GDict { { "p", new Vector3(10.9f, 7.5f, 141.3f) }, { "w", 18.0f }, { "h", 12.5f } } } }, { "lake_shoreline", new GArray { new GDict { { "p", new Vector3(11.6f, 7.5f, 140.6f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(25.7f, 7.5f, 151.1f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(29.2f, 7.5f, 165.1f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(52.4f, 7.5f, 175.3f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(57.8f, 7.5f, 194.8f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(34.3f, 7.5f, 204.9f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(13.7f, 7.5f, 207.7f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-3.1f, 7.5f, 202.2f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-19.5f, 7.5f, 210.7f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-41.6f, 7.5f, 210.0f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-57.1f, 7.5f, 197.7f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-54.5f, 7.5f, 180.3f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-51.6f, 7.5f, 165.6f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-51.7f, 7.5f, 146.0f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-32.0f, 7.5f, 135.1f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(-8.4f, 7.5f, 135.2f) }, { "w", 8.6f }, { "h", 7.0f } }, new GDict { { "p", new Vector3(11.6f, 7.5f, 140.6f) }, { "w", 8.6f }, { "h", 7.0f } } } }, { "door_tunnel", new GArray { new GDict { { "p", new Vector3(-57.1f, 7.5f, 197.7f) }, { "w", 13.5f }, { "h", 10.5f } }, new GDict { { "p", new Vector3(-69.5f, 6.6f, 190.5f) }, { "w", 12.8f }, { "h", 9.8f } }, new GDict { { "p", new Vector3(-82.0f, 5.5f, 178.0f) }, { "w", 12.5f }, { "h", 9.5f } }, new GDict { { "p", new Vector3(-102.0f, 4.5f, 162.0f) }, { "w", 12.5f }, { "h", 9.5f } }, new GDict { { "p", new Vector3(-120.0f, 3.6f, 140.0f) }, { "w", 12.8f }, { "h", 9.8f } }, new GDict { { "p", new Vector3(-136.0f, 2.8f, 118.0f) }, { "w", 13.0f }, { "h", 10.0f } }, new GDict { { "p", new Vector3(-154.0f, 2.3f, 100.0f) }, { "w", 13.5f }, { "h", 10.4f } }, new GDict { { "p", new Vector3(-168.0f, 2.0f, 82.0f) }, { "w", 14.5f }, { "h", 11.2f } }, new GDict { { "p", new Vector3(-178.0f, 2.0f, 72.0f) }, { "w", 16.0f }, { "h", 12.0f } } } }, { "split_crawlway", new GArray { new GDict { { "p", new Vector3(-27.0f, 23.5f, 42.5f) }, { "w", 3.88f }, { "h", 3.70f } }, new GDict { { "p", new Vector3(-18.0f, 21.2f, 47.5f) }, { "w", 3.84f }, { "h", 3.65f } }, new GDict { { "p", new Vector3(-8.0f, 18.2f, 51.5f) }, { "w", 3.84f }, { "h", 3.65f } }, new GDict { { "p", new Vector3(-2.0f, 15.5f, 54.5f) }, { "w", 3.92f }, { "h", 3.75f } } } } };
    public static readonly GDict CHAMBERS = new GDict { { "breakdown_fork", new GDict { { "c", new Vector3(-32.5f, 23.5f, 42.0f) }, { "rx", 9.5f }, { "rz", 8.5f }, { "h", 11.0f } } }, { "collapse_hall", new GDict { { "c", new Vector3(-60.0f, 18.5f, 72.0f) }, { "rx", 35.0f }, { "rz", 23.0f }, { "h", 32.0f } } }, { "geode_pocket", new GDict { { "c", new Vector3(2.0f, 15.2f, 56.0f) }, { "rx", 7.5f }, { "rz", 7.5f }, { "h", 12.0f } } }, { "abyssal_atrium", new GDict { { "c", new Vector3(38.0f, 10.1f, 112.0f) }, { "rx", 16.0f }, { "rz", 15.0f }, { "h", 15.0f } } }, { "underground_lake", new GDict { { "c", new Vector3(-5.0f, 7.5f, 178.0f) }, { "rx", 44.5f }, { "rz", 34.5f }, { "h", 10.0f } } }, { "vault_sanctum", new GDict { { "c", new Vector3(-179.0f, 2.0f, 71.0f) }, { "rx", 22.0f }, { "rz", 20.0f }, { "h", 24.0f } } } };
    public static readonly GDict MOUND = new GDict { { "c", new Vector3(-62.0f, 18.5f, 68.0f) }, { "r", 12.0f }, { "rise", 3.4f } };
    public static readonly GDict RUBBLE_CREST = new GDict { { "c", new Vector3(-35.0f, 23.5f, 44.0f) }, { "r", 6.8f }, { "rise", 1.6f } };
    public static readonly GDict POOL = new GDict { { "c", new Vector3(-48.0f, 16.0f, 87.5f) }, { "rx", 10.2f }, { "rz", 5.8f }, { "water_y", 17.35f } };
    public static readonly GDict SKYLIGHT = new GDict { { "c", new Vector3(-62.0f, 56.5f, 68.0f) }, { "r", 6.4f } };
    public static readonly Vector3 WATERFALL = new Vector3(-52.5f, 17.35f, 91.5f);
    public static readonly List<Vector3> STREAM_CTRL = new List<Vector3> { new Vector3(-42.5f, 17.35f, 90.2f), new Vector3(-39.5f, 16.92f, 92.2f), new Vector3(-35.0f, 16.66f, 95.0f), new Vector3(-27.5f, 16.84f, 98.2f), new Vector3(-20.0f, 16.16f, 99.5f), new Vector3(-13.0f, 16.44f, 96.2f), new Vector3(-7.0f, 15.54f, 92.5f), new Vector3(-2.8f, 15.66f, 85.2f), new Vector3(0.5f, 14.98f, 78.0f), new Vector3(1.5f, 15.32f, 70.0f), new Vector3(1.8f, 14.60f, 63.5f) };
    public static readonly GDict UNDERGROUND_LAKE = new GDict { { "c", new Vector3(-5.0f, 3.6f, 178.0f) }, { "rx", 44.5f }, { "rz", 34.5f }, { "water_y", 6.40f } };
    public static readonly GDict LAKE_ABYSS_PIT = new GDict { { "c", new Vector3(-14.5f, 1.40f, 186.5f) }, { "rx", 12.5f }, { "rz", 9.8f }, { "yaw", -0.32f } };
    public static readonly GDict ANCIENT_DOOR = new GDict { { "pos", new Vector3(-190.5f, 2.0f, 59.5f) }, { "yaw", 0.7854f }, { "width", 8.6f }, { "height", 11.0f }, { "depth", 2.4f } };
    public static readonly GArray LEDGE_ROUTE = new GArray { new Vector3(-56.0f, 18.6f, 54.0f), new Vector3(-73.0f, 24.0f, 52.0f), new Vector3(-88.0f, 30.2f, 61.5f), new Vector3(-88.5f, 36.8f, 78.5f), new Vector3(-76.5f, 42.6f, 88.5f), new Vector3(-66.0f, 47.4f, 80.5f), new Vector3(-58.5f, 50.8f, 76.5f), new Vector3(-54.0f, 53.4f, 73.0f), new Vector3(-50.0f, 56.0f, 68.0f) };
    public const float LEDGE_WIDTH = 8.6f;
    public const float LEDGE_HEADROOM = 7.2f;
    public static readonly Vector3 SPAWN = new Vector3(-56.5f, 21.4f, 62.5f);
    public static readonly Vector3 SPAWN_LOOK_AT = new Vector3(-48.0f, 18.5f, 87.5f);
    public static readonly GArray MAIN_ROUTE = new GArray { "twilight_passage", "hall_throat", "@collapse_hall", "stream_grotto", "@geode_pocket" };
    public static readonly GArray BENCHMARK_SHOTS = new GArray { new GDict { { "file", "shot_01_spawn_player_cam.png" }, { "label", "1. Player Spawn Camera (OrbitCam behind Slime in Collapse Hall)" }, { "slime", new Vector3(-56.5f, 21.4f, 62.5f) }, { "cam", new Vector3(-59.8f, 24.4f, 57.5f) }, { "look", new Vector3(-50.5f, 20.5f, 82.0f) }, { "fov", 46.0f } }, new GDict { { "file", "shot_02_entrance_exterior.png" }, { "label", "2. Exterior Overhang Mouth (30 m outside on meadow slope)" }, { "slime", new Vector3(0.0f, 27.2f, -10.0f) }, { "cam", new Vector3(6.0f, 30.8f, -28.0f) }, { "look", new Vector3(-0.5f, 29.5f, 4.0f) }, { "fov", 50.0f } }, new GDict { { "file", "shot_03_twilight_bend.png" }, { "label", "3. Twilight Passage Bend (Sightline occlusion before reveal)" }, { "slime", new Vector3(-6.5f, 24.8f, 20.0f) }, { "cam", new Vector3(-2.5f, 27.2f, 13.5f) }, { "look", new Vector3(-16.0f, 24.5f, 31.0f) }, { "fov", 48.0f } }, new GDict { { "file", "shot_04_breakdown_fork.png" }, { "label", "4. Breakdown Fork & Split-Slime Crawlway Mouth" }, { "slime", new Vector3(-31.5f, 24.6f, 41.5f) }, { "cam", new Vector3(-35.5f, 26.8f, 36.5f) }, { "look", new Vector3(-24.0f, 23.8f, 45.0f) }, { "fov", 50.0f } }, new GDict { { "file", "shot_05_collapse_hall_reveal.png" }, { "label", "5. Collapse Hall Reveal (Emerging from throat toward Skylight & Mound)" }, { "slime", new Vector3(-46.5f, 19.3f, 56.0f) }, { "cam", new Vector3(-42.5f, 23.2f, 49.5f) }, { "look", new Vector3(-62.0f, 26.0f, 70.0f) }, { "fov", 56.0f } }, new GDict { { "file", "shot_06_pool_basin.png" }, { "label", "6. Carved Pool Basin & Waterfall Wall (Player-height view)" }, { "slime", new Vector3(-54.5f, 19.0f, 80.5f) }, { "cam", new Vector3(-58.5f, 21.8f, 74.5f) }, { "look", new Vector3(-47.5f, 17.8f, 89.0f) }, { "fov", 48.0f } }, new GDict { { "file", "shot_07_stream_grotto.png" }, { "label", "7. Low Stream Grotto Passage (Compression contrast after hall)" }, { "slime", new Vector3(-19.5f, 17.2f, 99.0f) }, { "cam", new Vector3(-27.0f, 19.6f, 97.5f) }, { "look", new Vector3(-8.0f, 17.2f, 93.0f) }, { "fov", 48.0f } }, new GDict { { "file", "shot_08_geode_pocket.png" }, { "label", "8. Secret Geode Pocket Chamber" }, { "slime", new Vector3(2.0f, 15.3f, 60.5f) }, { "cam", new Vector3(1.5f, 18.2f, 66.0f) }, { "look", new Vector3(2.0f, 17.2f, 54.0f) }, { "fov", 52.0f } }, new GDict { { "file", "shot_09_underground_lake.png" }, { "label", "9. Big Underground Lake (Organic multi-cove lagoon, peninsula & karst islets)" }, { "slime", new Vector3(10.9f, 7.5f, 141.3f) }, { "cam", new Vector3(15.5f, 13.8f, 134.0f) }, { "look", new Vector3(-8.0f, 7.2f, 174.0f) }, { "fov", 62.0f } }, new GDict { { "file", "shot_10_ancient_door.png" }, { "label", "10. Ancient Big Door (Monumental carved portal & braziers)" }, { "slime", new Vector3(-179.5f, 2.0f, 70.5f) }, { "cam", new Vector3(-173.0f, 4.8f, 77.0f) }, { "look", new Vector3(-190.0f, 5.5f, 60.0f) }, { "fov", 56.0f } } };

    public static Vector3 to_world(Vector3 local)
    {
        return new Vector3(((ORIGIN.X + (FWD_XZ.X * local.Z)) + (RIGHT_XZ.X * local.X)), local.Y, ((ORIGIN.Z + (FWD_XZ.Y * local.Z)) + (RIGHT_XZ.Y * local.X)));
    }

    public static Vector3 to_local(Vector3 world)
    {
        float dx = (world.X - ORIGIN.X);
        float dz = (world.Z - ORIGIN.Z);
        return new Vector3(((dx * RIGHT_XZ.X) + (dz * RIGHT_XZ.Y)), world.Y, ((dx * FWD_XZ.X) + (dz * FWD_XZ.Y)));
    }

    public static float lake_shore_radius_scale(float theta)
    {
        float peninsula_s = (0.40f * exp(-pow((wrapf((theta - 1.48f), -PI, PI) / 0.44f), 2.0f)));
        float spit_ne = (0.22f * exp(-pow((wrapf((theta + 0.58f), -PI, PI) / 0.36f), 2.0f)));
        float cove_ese = (0.28f * exp(-pow((wrapf((theta - 0.32f), -PI, PI) / 0.48f), 2.0f)));
        float cove_nnw = (0.26f * exp(-pow((wrapf((theta + 2.08f), -PI, PI) / 0.50f), 2.0f)));
        float cove_wsw = (0.16f * exp(-pow((wrapf((theta - 2.35f), -PI, PI) / 0.42f), 2.0f)));
        float ripple = ((0.055f * sin(((theta * 5.0f) + 0.7f))) + (0.035f * cos(((theta * 7.0f) - 1.1f))));
        return clampf(((((((1.0f + cove_ese) + cove_nnw) + cove_wsw) - peninsula_s) - spit_ne) + ripple), 0.52f, 1.32f);
    }

    public static Vector2 lake_shore_point(float theta, float radial_mult = 1.0f)
    {
        Vector3 lake_c = VVec3(UNDERGROUND_LAKE["c"]);
        float rx = VFloat(UNDERGROUND_LAKE["rx"]);
        float rz = VFloat(UNDERGROUND_LAKE["rz"]);
        float sc = (lake_shore_radius_scale(theta) * radial_mult);
        return new Vector2((lake_c.X + ((cos(theta) * rx) * sc)), (lake_c.Z + ((sin(theta) * rz) * sc)));
    }

    public static float world_spawn_facing_yaw()
    {
        Vector3 a = to_world(SPAWN);
        Vector3 b = to_world(SPAWN_LOOK_AT);
        Vector3 d = (b - a);
        return atan2(d.X, d.Z);
    }
    public const string ACTIVE_LAYOUT_PATH = "res://terrain/cave/cave_layout.tres";

    public static CaveLayoutData build_default_layout_data()
    {
        CaveLayoutData d = new CaveLayoutData();
        d.origin = ORIGIN;
        d.fwd_xz = FWD_XZ;
        d.right_xz = RIGHT_XZ;
        d.mountain_surface_over_hall = MOUNTAIN_SURFACE_OVER_HALL;
        d.tunnels = TUNNELS.Duplicate(true);
        d.tunnel_leans = new GDict { { "twilight_passage", -0.22f }, { "hall_throat", 0.18f }, { "stream_grotto", -0.20f }, { "deep_descent", -0.16f }, { "lake_tunnel", 0.14f }, { "door_tunnel", -0.12f } };
        d.chambers = CHAMBERS.Duplicate(true);
        d.chamber_leans = new GDict { { "breakdown_fork", -0.15f }, { "collapse_hall", 0.14f }, { "geode_pocket", -0.10f }, { "abyssal_atrium", 0.08f }, { "underground_lake", -0.12f }, { "vault_sanctum", 0.0f } };
        AssignGodotArray(d.ledge_route, GArrayToList<Vector3>(LEDGE_ROUTE));
        d.ledge_width = LEDGE_WIDTH;
        d.ledge_headroom = LEDGE_HEADROOM;
        d.stream_ctrl = ToGodotTypedArray(new List<Vector3>(STREAM_CTRL));
        d.mound = MOUND.Duplicate(true);
        d.rubble_crest = RUBBLE_CREST.Duplicate(true);
        d.pool = POOL.Duplicate(true);
        d.skylight = SKYLIGHT.Duplicate(true);
        d.waterfall = WATERFALL;
        d.underground_lake = UNDERGROUND_LAKE.Duplicate(true);
        d.lake_abyss_pit = LAKE_ABYSS_PIT.Duplicate(true);
        d.ancient_door = ANCIENT_DOOR.Duplicate(true);
        d.spawn = SPAWN;
        d.spawn_look_at = SPAWN_LOOK_AT;
        return d;
    }

    public static CaveLayoutData load_active_layout()
    {
        if (ResourceLoader.Exists(ACTIVE_LAYOUT_PATH))
        {
            CaveLayoutData loaded = (ResourceLoader.Load(ACTIVE_LAYOUT_PATH) as CaveLayoutData);
            if ((loaded != null))
            {
                return loaded;
            }
        }
        return build_default_layout_data();
    }
}
