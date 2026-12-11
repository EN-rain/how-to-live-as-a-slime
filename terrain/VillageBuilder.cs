using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class VillageBuilder : RefCounted
{
    public static readonly Vector3 VILLAGE_CENTER = new Vector3(590.0f, 20.4f, 2200.0f);
    public const float V_SCALE = 1.40f;
    public static readonly float VILLAGE_RADIUS_X = (76.0f * V_SCALE);
    public static readonly float VILLAGE_RADIUS_Z = (66.0f * V_SCALE);
    public static readonly float STORY_H = (3.0f * V_SCALE);
    public static readonly float CELL = (2.0f * V_SCALE);
    public const int LAYER_OBSTACLES = 4;
    public const string ASSET_DIR = "res://assets/village/";
    public const string VILLAGE_CACHE_PATH = "user://cache/village_baked.scn";
    public const string GRAY_TILE_TEX_PATH = "user://cache/village_gray_tile_tex.res";
    public static readonly GDict ROOF_PALETTES = new GDict { { "slate", new Color(0.48f, 0.54f, 0.62f) }, { "burgundy", new Color(0.58f, 0.34f, 0.30f) }, { "ochre", new Color(0.84f, 0.66f, 0.40f) }, { "terracotta", new Color(0.82f, 0.44f, 0.30f) } };
    public static readonly List<GDict> HOUSE_SPECS = new List<GDict> { new GDict { { "name", "GateTowerWest" }, { "offset", new Vector2(-4.5f, -52.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", 0.0f }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "GateTowerEast" }, { "offset", new Vector2(4.5f, -52.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", 0.0f }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "SouthGateWest" }, { "offset", new Vector2(-4.5f, 52.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", PI }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "SouthGateEast" }, { "offset", new Vector2(4.5f, 52.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", PI }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "WestGateTowerNorth" }, { "offset", new Vector2(-58.5f, -4.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (PI * 0.5f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "WestGateTowerSouth" }, { "offset", new Vector2(-58.5f, 4.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (PI * 0.5f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "EastGatehouseTower" }, { "offset", new Vector2(58.5f, -4.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (-PI * 0.5f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "EastGateSouthTower" }, { "offset", new Vector2(58.5f, 4.5f) }, { "w", 4 }, { "d", 4 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (-PI * 0.5f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "NWWatchtower" }, { "offset", new Vector2(-45.0f, -41.0f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (PI * 0.25f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "NEWatchtower" }, { "offset", new Vector2(45.0f, -41.0f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (-PI * 0.25f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "SWWatchtower" }, { "offset", new Vector2(-45.0f, 41.0f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (PI * 0.75f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "SEWatchtower" }, { "offset", new Vector2(45.0f, 41.0f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (-PI * 0.75f) }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "Guildhall" }, { "offset", new Vector2(-8.5f, -20.5f) }, { "w", 8 }, { "d", 10 }, { "stories", 3 }, { "style", "plaster" }, { "roof", "slate" }, { "yaw", 0.0f }, { "is_tower", false }, { "open_door", true }, { "civic", true } }, new GDict { { "name", "GuildBellTower" }, { "offset", new Vector2(-14.8f, -24.0f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", 0.0f }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "VillageAbbey" }, { "offset", new Vector2(8.5f, -20.5f) }, { "w", 8 }, { "d", 10 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", 0.0f }, { "is_tower", false }, { "open_door", true }, { "civic", true } }, new GDict { { "name", "AbbeySpireTower" }, { "offset", new Vector2(14.8f, -24.0f) }, { "w", 4 }, { "d", 4 }, { "stories", 3 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", 0.0f }, { "is_tower", true }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "MerchantExchange" }, { "offset", new Vector2(-8.5f, 20.5f) }, { "w", 8 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "burgundy" }, { "yaw", PI }, { "is_tower", false }, { "open_door", true }, { "civic", true } }, new GDict { { "name", "Blacksmith" }, { "offset", new Vector2(8.5f, 20.5f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", PI }, { "is_tower", false }, { "open_door", true }, { "civic", false }, { "wing", new GDict { { "local_off", new Vector2(0.8f, -5.6f) }, { "w", 4 }, { "d", 4 }, { "stories", 1 }, { "style", "brick" } } } }, new GDict { { "name", "GoldenSlimeInn" }, { "offset", new Vector2(-20.5f, -8.2f) }, { "w", 8 }, { "d", 8 }, { "stories", 3 }, { "style", "plaster" }, { "roof", "burgundy" }, { "yaw", (PI * 0.5f) }, { "is_tower", false }, { "open_door", true }, { "civic", true } }, new GDict { { "name", "Bakery" }, { "offset", new Vector2(-20.5f, 8.2f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", (PI * 0.5f) }, { "is_tower", false }, { "open_door", true }, { "civic", false } }, new GDict { { "name", "MarketHall" }, { "offset", new Vector2(20.5f, -8.2f) }, { "w", 8 }, { "d", 8 }, { "stories", 2 }, { "style", "brick" }, { "roof", "burgundy" }, { "yaw", (-PI * 0.5f) }, { "is_tower", false }, { "open_door", true }, { "civic", true } }, new GDict { { "name", "Apothecary" }, { "offset", new Vector2(20.5f, 8.2f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", (-PI * 0.5f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "CornerTavernNW" }, { "offset", new Vector2(-19.8f, -17.2f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "burgundy" }, { "yaw", (PI * 0.25f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "ClockmakerHouseNE" }, { "offset", new Vector2(19.8f, -17.2f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", (-PI * 0.25f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "JewelerHouseSW" }, { "offset", new Vector2(-19.5f, 16.8f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", (PI * 0.75f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "ScribeManorSE" }, { "offset", new Vector2(19.5f, 16.8f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", (-PI * 0.75f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "InnKitchenWing" }, { "offset", new Vector2(-29.5f, -8.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "burgundy" }, { "yaw", 0.05f }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "CobblerShop" }, { "offset", new Vector2(-29.5f, 8.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "terracotta" }, { "yaw", (PI - 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "SpiceMerchant" }, { "offset", new Vector2(29.5f, -8.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", -0.05f }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "ArmorerForge" }, { "offset", new Vector2(29.5f, 8.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", (PI + 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "WeaverManor" }, { "offset", new Vector2(-46.0f, -9.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "burgundy" }, { "yaw", -0.06f }, { "is_tower", false }, { "open_door", false }, { "civic", false }, { "wing", new GDict { { "local_off", new Vector2(-0.8f, -5.8f) }, { "w", 4 }, { "d", 4 }, { "stories", 1 }, { "style", "plaster" } } } }, new GDict { { "name", "CarpenterShop" }, { "offset", new Vector2(-46.0f, 9.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", (PI + 0.06f) }, { "is_tower", false }, { "open_door", false }, { "civic", false }, { "wing", new GDict { { "local_off", new Vector2(0.8f, -5.8f) }, { "w", 4 }, { "d", 4 }, { "stories", 1 }, { "style", "brick" } } } }, new GDict { { "name", "TailorHouse" }, { "offset", new Vector2(46.0f, -9.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", 0.06f }, { "is_tower", false }, { "open_door", false }, { "civic", false }, { "wing", new GDict { { "local_off", new Vector2(0.8f, -5.8f) }, { "w", 4 }, { "d", 4 }, { "stories", 1 }, { "style", "brick" } } } }, new GDict { { "name", "MerchantHouse" }, { "offset", new Vector2(46.0f, 9.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "burgundy" }, { "yaw", (PI - 0.06f) }, { "is_tower", false }, { "open_door", false }, { "civic", false }, { "wing", new GDict { { "local_off", new Vector2(-0.8f, -5.8f) }, { "w", 4 }, { "d", 4 }, { "stories", 1 }, { "style", "plaster" } } } }, new GDict { { "name", "NorthWatchBarracks" }, { "offset", new Vector2(-9.5f, -41.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", 0.04f }, { "is_tower", false }, { "open_door", false }, { "civic", true } }, new GDict { { "name", "OrchardStewardCottage" }, { "offset", new Vector2(-23.5f, -40.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", -0.05f }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "GranaryBarn" }, { "offset", new Vector2(9.5f, -41.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", -0.04f }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "CandlemakerShop" }, { "offset", new Vector2(23.5f, -40.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "terracotta" }, { "yaw", 0.05f }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "MillerHouse" }, { "offset", new Vector2(-9.5f, 41.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "burgundy" }, { "yaw", (PI - 0.04f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "HerbalistLodge" }, { "offset", new Vector2(-23.5f, 40.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 1 }, { "style", "plaster" }, { "roof", "terracotta" }, { "yaw", (PI + 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "BreweryHall" }, { "offset", new Vector2(9.5f, 41.0f) }, { "w", 6 }, { "d", 8 }, { "stories", 2 }, { "style", "brick" }, { "roof", "burgundy" }, { "yaw", (PI + 0.04f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "PotteryCottage" }, { "offset", new Vector2(23.5f, 40.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", (PI - 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "CooperCottage" }, { "offset", new Vector2(-28.5f, -22.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 1 }, { "style", "plaster" }, { "roof", "terracotta" }, { "yaw", ((-PI * 0.5f) + 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "InnStablesWing" }, { "offset", new Vector2(-28.5f, 22.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "ochre" }, { "yaw", ((-PI * 0.5f) - 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "TanneryWorkshop" }, { "offset", new Vector2(-45.0f, -22.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", ((PI * 0.5f) - 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "FletcherCottage" }, { "offset", new Vector2(-45.0f, 22.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", ((PI * 0.5f) + 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "DyerCottage" }, { "offset", new Vector2(28.5f, -22.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 2 }, { "style", "plaster" }, { "roof", "ochre" }, { "yaw", ((PI * 0.5f) - 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "GlassblowerShop" }, { "offset", new Vector2(28.5f, 22.5f) }, { "w", 4 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", ((PI * 0.5f) + 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "WheelwrightShop" }, { "offset", new Vector2(45.0f, -22.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 1 }, { "style", "brick" }, { "roof", "terracotta" }, { "yaw", ((-PI * 0.5f) + 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } }, new GDict { { "name", "MasonWorkshop" }, { "offset", new Vector2(45.0f, 22.5f) }, { "w", 6 }, { "d", 6 }, { "stories", 2 }, { "style", "brick" }, { "roof", "slate" }, { "yaw", ((-PI * 0.5f) - 0.05f) }, { "is_tower", false }, { "open_door", false }, { "civic", false } } };
    public static readonly List<GDict> STALL_SPECS = new List<GDict> { new GDict { { "offset", new Vector2(-8.4f, -8.6f) }, { "yaw", (PI * 0.5f) }, { "canopy", new Color(0.56f, 0.22f, 0.18f) } }, new GDict { { "offset", new Vector2(-8.4f, -4.6f) }, { "yaw", (PI * 0.5f) }, { "canopy", new Color(0.24f, 0.40f, 0.24f) } }, new GDict { { "offset", new Vector2(-8.4f, 4.6f) }, { "yaw", (PI * 0.5f) }, { "canopy", new Color(0.64f, 0.46f, 0.20f) } }, new GDict { { "offset", new Vector2(-8.4f, 8.6f) }, { "yaw", (PI * 0.5f) }, { "canopy", new Color(0.24f, 0.34f, 0.48f) } }, new GDict { { "offset", new Vector2(8.4f, -8.6f) }, { "yaw", (-PI * 0.5f) }, { "canopy", new Color(0.54f, 0.28f, 0.20f) } }, new GDict { { "offset", new Vector2(8.4f, -4.6f) }, { "yaw", (-PI * 0.5f) }, { "canopy", new Color(0.62f, 0.48f, 0.28f) } }, new GDict { { "offset", new Vector2(8.4f, 4.6f) }, { "yaw", (-PI * 0.5f) }, { "canopy", new Color(0.24f, 0.40f, 0.24f) } }, new GDict { { "offset", new Vector2(8.4f, 8.6f) }, { "yaw", (-PI * 0.5f) }, { "canopy", new Color(0.24f, 0.34f, 0.48f) } } };
    public static readonly List<GDict> WAGON_SPECS = new List<GDict> { new GDict { { "offset", new Vector2(-5.2f, -11.4f) }, { "yaw", 1.52f } }, new GDict { { "offset", new Vector2(5.2f, 11.4f) }, { "yaw", -1.52f } }, new GDict { { "offset", new Vector2(-39.8f, 3.6f) }, { "yaw", 1.50f } }, new GDict { { "offset", new Vector2(39.8f, -3.6f) }, { "yaw", -1.50f } }, new GDict { { "offset", new Vector2(-17.5f, -35.8f) }, { "yaw", 1.55f } } };
    public static readonly List<Vector2> LANTERN_OFFSETS = new List<Vector2> { new Vector2(-3.6f, -3.6f), new Vector2(3.6f, -3.6f), new Vector2(-3.6f, 3.6f), new Vector2(3.6f, 3.6f), new Vector2(-3.2f, -12.8f), new Vector2(3.2f, -12.8f), new Vector2(-3.2f, 12.8f), new Vector2(3.2f, 12.8f), new Vector2(-12.8f, -3.2f), new Vector2(-12.8f, 3.2f), new Vector2(12.8f, -3.2f), new Vector2(12.8f, 3.2f), new Vector2(-3.2f, -26.0f), new Vector2(3.2f, -26.0f), new Vector2(-3.2f, -37.0f), new Vector2(3.2f, -37.0f), new Vector2(-3.2f, -47.5f), new Vector2(3.2f, -47.5f), new Vector2(-3.2f, 26.0f), new Vector2(3.2f, 26.0f), new Vector2(-3.2f, 37.0f), new Vector2(3.2f, 37.0f), new Vector2(-3.2f, 47.5f), new Vector2(3.2f, 47.5f), new Vector2(-26.0f, -3.0f), new Vector2(-40.5f, -3.0f), new Vector2(-53.0f, -3.0f), new Vector2(26.0f, 3.0f), new Vector2(40.5f, 3.0f), new Vector2(53.0f, 3.0f), new Vector2(-33.5f, -29.5f), new Vector2(33.5f, -29.5f), new Vector2(-33.5f, 29.5f), new Vector2(33.5f, 29.5f) };
    public static readonly List<GDict> TREE_SPECS = new List<GDict> { new GDict { { "offset", new Vector2(-15.0f, -56.0f) }, { "arch", 0 }, { "scale", 1.06f }, { "yaw", 0.4f } }, new GDict { { "offset", new Vector2(15.0f, -56.0f) }, { "arch", 4 }, { "scale", 1.02f }, { "yaw", 1.7f } }, new GDict { { "offset", new Vector2(-30.0f, -51.5f) }, { "arch", 6 }, { "scale", 1.12f }, { "yaw", 2.3f } }, new GDict { { "offset", new Vector2(30.0f, -51.5f) }, { "arch", 0 }, { "scale", 1.08f }, { "yaw", 0.9f } }, new GDict { { "offset", new Vector2(-15.0f, 56.0f) }, { "arch", 4 }, { "scale", 1.04f }, { "yaw", 3.1f } }, new GDict { { "offset", new Vector2(15.0f, 56.0f) }, { "arch", 6 }, { "scale", 1.10f }, { "yaw", 4.2f } }, new GDict { { "offset", new Vector2(-30.0f, 51.5f) }, { "arch", 0 }, { "scale", 1.05f }, { "yaw", 1.2f } }, new GDict { { "offset", new Vector2(30.0f, 51.5f) }, { "arch", 4 }, { "scale", 1.00f }, { "yaw", 2.9f } }, new GDict { { "offset", new Vector2(-62.5f, -13.5f) }, { "arch", 0 }, { "scale", 1.04f }, { "yaw", 1.1f } }, new GDict { { "offset", new Vector2(-62.5f, 13.5f) }, { "arch", 4 }, { "scale", 0.98f }, { "yaw", 2.8f } }, new GDict { { "offset", new Vector2(62.5f, -13.5f) }, { "arch", 6 }, { "scale", 1.08f }, { "yaw", 5.0f } }, new GDict { { "offset", new Vector2(62.5f, 13.5f) }, { "arch", 0 }, { "scale", 1.02f }, { "yaw", 0.6f } }, new GDict { { "offset", new Vector2(-21.2f, -25.8f) }, { "arch", 4 }, { "scale", 0.96f }, { "yaw", 2.4f } }, new GDict { { "offset", new Vector2(21.2f, -25.8f) }, { "arch", 6 }, { "scale", 0.98f }, { "yaw", 0.7f } }, new GDict { { "offset", new Vector2(-19.5f, 25.5f) }, { "arch", 0 }, { "scale", 1.02f }, { "yaw", 3.7f } }, new GDict { { "offset", new Vector2(19.5f, 25.5f) }, { "arch", 4 }, { "scale", 0.96f }, { "yaw", 1.9f } }, new GDict { { "offset", new Vector2(-34.5f, -39.2f) }, { "arch", 6 }, { "scale", 1.08f }, { "yaw", 4.6f } }, new GDict { { "offset", new Vector2(34.5f, -39.2f) }, { "arch", 0 }, { "scale", 1.04f }, { "yaw", 2.1f } }, new GDict { { "offset", new Vector2(-34.5f, 39.2f) }, { "arch", 4 }, { "scale", 1.00f }, { "yaw", 0.8f } }, new GDict { { "offset", new Vector2(34.5f, 39.2f) }, { "arch", 6 }, { "scale", 1.06f }, { "yaw", 3.4f } }, new GDict { { "offset", new Vector2(-42.5f, -32.0f) }, { "arch", 0 }, { "scale", 1.02f }, { "yaw", 5.2f } }, new GDict { { "offset", new Vector2(42.5f, -32.0f) }, { "arch", 4 }, { "scale", 0.98f }, { "yaw", 1.5f } }, new GDict { { "offset", new Vector2(-42.5f, 32.0f) }, { "arch", 6 }, { "scale", 1.04f }, { "yaw", 2.7f } }, new GDict { { "offset", new Vector2(42.5f, 32.0f) }, { "arch", 0 }, { "scale", 1.00f }, { "yaw", 4.1f } } };
    public static readonly List<GDict> CRATE_CLUSTERS = new List<GDict> { new GDict { { "offset", new Vector2(-6.8f, -48.5f) }, { "count", 2 }, { "yaw", 0.25f } }, new GDict { { "offset", new Vector2(6.8f, -48.5f) }, { "count", 2 }, { "yaw", -0.30f } }, new GDict { { "offset", new Vector2(-14.2f, -14.8f) }, { "count", 2 }, { "yaw", 0.40f } }, new GDict { { "offset", new Vector2(14.2f, -14.8f) }, { "count", 1 }, { "yaw", 0.10f } }, new GDict { { "offset", new Vector2(-25.8f, -4.5f) }, { "count", 3 }, { "yaw", 0.55f } }, new GDict { { "offset", new Vector2(-32.8f, 4.4f) }, { "count", 2 }, { "yaw", -0.20f } }, new GDict { { "offset", new Vector2(25.8f, -4.5f) }, { "count", 3 }, { "yaw", 0.35f } }, new GDict { { "offset", new Vector2(25.8f, 4.5f) }, { "count", 2 }, { "yaw", -0.45f } }, new GDict { { "offset", new Vector2(5.2f, 48.0f) }, { "count", 2 }, { "yaw", 0.20f } }, new GDict { { "offset", new Vector2(-15.5f, 28.2f) }, { "count", 2 }, { "yaw", 0.15f } }, new GDict { { "offset", new Vector2(-40.2f, -14.2f) }, { "count", 2 }, { "yaw", -0.35f } }, new GDict { { "offset", new Vector2(40.2f, 14.2f) }, { "count", 2 }, { "yaw", 0.42f } } };
    public static readonly List<GDict> FENCE_RUNS = new List<GDict> { new GDict { { "a", new Vector2(-41.5f, -36.5f) }, { "b", new Vector2(-28.5f, -36.5f) } }, new GDict { { "a", new Vector2(28.5f, -36.5f) }, { "b", new Vector2(41.5f, -36.5f) } }, new GDict { { "a", new Vector2(-41.5f, 36.5f) }, { "b", new Vector2(-28.5f, 36.5f) } }, new GDict { { "a", new Vector2(28.5f, 36.5f) }, { "b", new Vector2(41.5f, 36.5f) } }, new GDict { { "a", new Vector2(-24.5f, -28.0f) }, { "b", new Vector2(-17.5f, -28.0f) } }, new GDict { { "a", new Vector2(17.5f, -28.0f) }, { "b", new Vector2(24.5f, -28.0f) } }, new GDict { { "a", new Vector2(-24.5f, 28.0f) }, { "b", new Vector2(-16.5f, 28.0f) } }, new GDict { { "a", new Vector2(16.5f, 28.0f) }, { "b", new Vector2(24.5f, 28.0f) } } };
    public GDict _mesh_cache = new GDict();
    public GDict _roof_mesh_cache = new GDict();
    public GDict _roof_mat_cache = new GDict();
    public GDict _mat_cache = new GDict();
    public GDict _mat_sig_cache = new GDict();
    public GDict _tex_sig_cache = new GDict();
    public GDict _ext_scene_cache = new GDict();
    public GDict _color_mat_cache = new GDict();
    public QuadMesh _smoke_mesh = null;
    public ParticleProcessMaterial _smoke_pmat = null;
    public Texture2D _gray_tile_tex = null;
    public StandardMaterial3D _mat_stone_foundation;
    public StandardMaterial3D _mat_cobble;
    public StandardMaterial3D _mat_plaza_brick;
    public StandardMaterial3D _mat_packed_mud;
    public StandardMaterial3D _mat_wood_trim;
    public StandardMaterial3D _mat_wood_dark;
    public StandardMaterial3D _mat_dock_oak;
    public StandardMaterial3D _mat_rope;
    public StandardMaterial3D _mat_iron;
    public StandardMaterial3D _mat_lantern_glow;
    public StandardMaterial3D _mat_window_glow;
    public StandardMaterial3D _mat_well_water;
    public StandardMaterial3D _mat_coastal_rock;
    public List<GDict> _night_lights = new List<GDict>();
    public string _occluder_target_name = "";
    public Vector2 _dock_shore_xy = Vector2.Zero;
    public Vector2 _dock_cottage_xy = Vector2.Zero;
    public float _dock_yaw = 0.0f;
    public static bool _cached_dock_ready = false;
    public static Vector2 _cached_gate_xy = new Vector2(VILLAGE_CENTER.X, (VILLAGE_CENTER.Z + (55.0f * V_SCALE)));
    public static Vector2 _cached_ctrl_xy = new Vector2(637.4f, 2376.6f);
    public static Vector2 _cached_entry_xy = new Vector2(654.0f, 2438.0f);
    public static Vector2 _cached_shore_xy = new Vector2(656.6f, 2448.0f);
    public static Vector2 _cached_cottage_xy = new Vector2(633.0f, 2402.0f);
    public static Vector2 _cached_spur_a = new Vector2(648.5f, 2418.0f);
    public static Vector2 _cached_spur_b = new Vector2(628.0f, 2403.5f);

    public static float _sample_h_static(Node3D terrain, float wx, float wz)
    {
        if ((terrain == null))
        {
            return 20.0f;
        }
        if (terrain.HasMethod("sample_surface_exact"))
        {
            Vector4 res = (Vector4)terrain.Call("sample_surface_exact", wx, wz);
            return (float)(res.W);
        }
        if (terrain.HasMethod("sample_height"))
        {
            return VFloat(terrain.Call("sample_height", wx, wz));
        }
        return 20.0f;
    }

    public static void ensure_dock_layout(Node3D terrain)
    {
        if ((terrain == null))
        {
            return;
        }
        Vector2 v_xz = new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z);
        Vector2 shore_guess = (v_xz + (v_xz.Normalized() * 257.0f));
        float eps = 18.0f;
        float hL = _sample_h_static(terrain, (shore_guess.X - eps), shore_guess.Y);
        float hR = _sample_h_static(terrain, (shore_guess.X + eps), shore_guess.Y);
        float hU = _sample_h_static(terrain, shore_guess.X, (shore_guess.Y - eps));
        float hD = _sample_h_static(terrain, shore_guess.X, (shore_guess.Y + eps));
        Vector2 sea_normal = new Vector2((hL - hR), (hU - hD));
        if ((sea_normal.LengthSquared() < 0.0001f))
        {
            sea_normal = v_xz.Normalized();
        }
        else
        {
            sea_normal = sea_normal.Normalized();
        }
        Vector2 shore_xy = shore_guess;
        for (int step_i = 0; step_i < 56; step_i++)
        {
            Vector2 cand = ((shore_guess - (sea_normal * 40.0f)) + (sea_normal * (((float)(step_i) * 2.0f))));
            if ((_sample_h_static(terrain, cand.X, cand.Y) <= 0.0f))
            {
                shore_xy = cand;
                break;
            }
        }
        float dock_yaw = atan2(sea_normal.X, sea_normal.Y);
        Vector2 tangent = new Vector2(-sea_normal.Y, sea_normal.X);
        Basis d_basis = new Basis(Vector3.Up, dock_yaw);
        Vector2 cottage_xy = ((shore_xy - (sea_normal * 44.0f)) + (tangent * 12.0f));
        Vector2 gate_xy = new Vector2(VILLAGE_CENTER.X, (VILLAGE_CENTER.Z + (55.0f * V_SCALE)));
        Vector3 entry_w = (new Vector3(shore_xy.X, 0.0f, shore_xy.Y) + (d_basis * new Vector3(0.0f, 0.0f, -10.35f)));
        Vector2 entry_xy = new Vector2(entry_w.X, entry_w.Z);
        Vector2 ctrl_xy = (entry_xy - (sea_normal * 64.0f));
        float t_spur = ((float)(40) / 48.0f);
        float omt_spur = (1.0f - t_spur);
        Vector2 spur_a = ((((omt_spur * omt_spur) * gate_xy) + (((2.0f * omt_spur) * t_spur) * ctrl_xy)) + ((t_spur * t_spur) * entry_xy));
        Vector2 spur_b = (cottage_xy - (tangent * ((3.8f * V_SCALE))));
        _cached_gate_xy = gate_xy;
        _cached_ctrl_xy = ctrl_xy;
        _cached_entry_xy = entry_xy;
        _cached_shore_xy = shore_xy;
        _cached_cottage_xy = cottage_xy;
        _cached_spur_a = spur_a;
        _cached_spur_b = spur_b;
        _cached_dock_ready = true;
    }

    public static bool is_in_village_exclusion(float x, float z, bool is_grass = false)
    {
        float dx = (x - VILLAGE_CENTER.X);
        float dz = (z - VILLAGE_CENTER.Z);
        if (((((dz > 50.0f) && (dz < 350.0f)) && (dx > -65.0f)) && (dx < 165.0f)))
        {
            Vector2 pt = new Vector2(x, z);
            Vector2 b0 = _cached_gate_xy;
            Vector2 b1 = _cached_ctrl_xy;
            Vector2 b2 = _cached_entry_xy;
            float min_path_d = 1e9f;
            Vector2 q_prev = b0;
            const int PATH_SEGS = 24;
            for (int si = 1; si < (PATH_SEGS + 1); si++)
            {
                float ta = ((float)(si) / (float)(PATH_SEGS));
                float omta = (1.0f - ta);
                Vector2 q = ((((omta * omta) * b0) + (((2.0f * omta) * ta) * b1)) + ((ta * ta) * b2));
                Vector2 c_pt = Geometry2D.GetClosestPointToSegment(pt, q_prev, q);
                min_path_d = minf(min_path_d, pt.DistanceTo(c_pt));
                q_prev = q;
            }
            if ((min_path_d <= ((is_grass ? 4.8f : 10.5f))))
            {
                return true;
            }
            Vector2 spur_c = Geometry2D.GetClosestPointToSegment(pt, _cached_spur_a, _cached_spur_b);
            if ((pt.DistanceTo(spur_c) <= ((is_grass ? 3.6f : 8.0f))))
            {
                return true;
            }
            if ((pt.DistanceTo(_cached_shore_xy) <= ((is_grass ? 24.0f : 32.0f))))
            {
                return true;
            }
            if ((pt.DistanceTo(new Vector2((VILLAGE_CENTER.X + 80.0f), (VILLAGE_CENTER.Z + 247.0f))) <= ((is_grass ? 24.0f : 32.0f))))
            {
                return true;
            }
            if ((pt.DistanceTo(_cached_cottage_xy) <= ((is_grass ? 15.0f : 22.0f))))
            {
                return true;
            }
            if ((pt.DistanceTo(new Vector2((VILLAGE_CENTER.X + 38.0f), (VILLAGE_CENTER.Z + 263.0f))) <= ((is_grass ? 15.0f : 22.0f))))
            {
                return true;
            }
        }
        if (((absf(dx) > (VILLAGE_RADIUS_X + 6.0f)) || (absf(dz) > (VILLAGE_RADIUS_Z + 6.0f))))
        {
            return false;
        }
        if (!(is_grass))
        {
            float nx = (dx / VILLAGE_RADIUS_X);
            float nz = (dz / VILLAGE_RADIUS_Z);
            return (((nx * nx) + (nz * nz)) <= 1.0f);
        }
        if (((absf(dx) <= (22.5f * V_SCALE)) && (absf(dz) <= (22.0f * V_SCALE))))
        {
            return true;
        }
        if (((absf(dx) <= (64.5f * V_SCALE)) && (absf(dz) <= (10.8f * V_SCALE))))
        {
            return true;
        }
        if (((absf(dx) <= (11.8f * V_SCALE)) && (absf(dz) <= (58.5f * V_SCALE))))
        {
            return true;
        }
        if (((absf((absf(dx) - (36.0f * V_SCALE))) <= (7.8f * V_SCALE)) && (absf(dz) <= (38.2f * V_SCALE))))
        {
            return true;
        }
        if (((absf((absf(dz) - (32.0f * V_SCALE))) <= (7.8f * V_SCALE)) && (absf(dx) <= (40.8f * V_SCALE))))
        {
            return true;
        }
        foreach (GDict spec in HOUSE_SPECS)
        {
            Vector2 off = (VVec2(spec["offset"]) * V_SCALE);
            float yaw = VFloat(spec["yaw"]);
            float px = (dx - off.X);
            float pz = (dz - off.Y);
            float c = cos(yaw);
            float s = sin(yaw);
            float lx = ((px * c) - (pz * s));
            float lz = ((px * s) + (pz * c));
            float hw = (((VFloat(spec["w"]) * V_SCALE) * 0.5f) + 1.8f);
            float hd = (((VFloat(spec["d"]) * V_SCALE) * 0.5f) + 2.4f);
            if (((absf(lx) <= hw) && (absf(lz) <= hd)))
            {
                return true;
            }
            if (spec.ContainsKey("wing"))
            {
                GDict wing = VDict(spec["wing"]);
                Vector2 loff = (VVec2(wing["local_off"]) * V_SCALE);
                float w_hw = ((((float)(DInt(wing, "w", 4)) * V_SCALE) * 0.5f) + 1.2f);
                float w_hd = ((((float)(DInt(wing, "d", 4)) * V_SCALE) * 0.5f) + 1.2f);
                if (((absf((lx - loff.X)) <= w_hw) && (absf((lz - loff.Y)) <= w_hd)))
                {
                    return true;
                }
            }
        }
        foreach (GDict stall in STALL_SPECS)
        {
            Vector2 soff = (VVec2(stall["offset"]) * V_SCALE);
            if (((absf((dx - soff.X)) <= (2.2f * V_SCALE)) && (absf((dz - soff.Y)) <= (2.2f * V_SCALE))))
            {
                return true;
            }
        }
        foreach (GDict wag in WAGON_SPECS)
        {
            Vector2 woff = (VVec2(wag["offset"]) * V_SCALE);
            if ((new Vector2((dx - woff.X), (dz - woff.Y)).LengthSquared() <= ((10.24f * V_SCALE) * V_SCALE)))
            {
                return true;
            }
        }
        return false;
    }

    public static string _compute_village_sig(Node3D terrain)
    {
        int tseed = (((terrain != null) && (terrain.Get("terrain_seed").VariantType != Variant.Type.Nil)) ? VInt(terrain.Get("terrain_seed")) : 0);
        string script_md5 = FileAccess.GetMd5("res://terrain/VillageBuilder.cs");
        return FormatArgs("v2|%s|%d|%d|%s", str(VILLAGE_CENTER), HOUSE_SPECS.Count, tseed, script_md5);
    }

    public static void _set_owner_recursive(Node node, Node owner_root)
    {
        foreach (Node ch in node.GetChildren())
        {
            // This is a flat, post-batch snapshot. Re-instancing an imported GLB
            // here would resurrect the geometry we just merged, and replace its
            // still-owned children (notably chest animations) on every warm start.
            if (!string.IsNullOrEmpty(ch.SceneFilePath)) ch.SceneFilePath = "";
            ch.Owner = owner_root;
            _set_owner_recursive(ch, owner_root);
        }
    }

    public static void _restore_cached_village_refs(Node3D root)
    {
        GArray lights = new GArray();
        StandardMaterial3D lantern_mat = null;
        StandardMaterial3D window_mat = null;
        StandardMaterial3D mat_cobble = null;
        StandardMaterial3D mat_plaza = null;
        StandardMaterial3D mat_mud = null;
        List<Node> stack = new List<Node> { root };
        while (!((stack.Count == 0)))
        {
            Node cur = PopBack(stack);
            if (((cur is OmniLight3D) && ((OmniLight3D)cur).HasMeta("night_base_e")))
            {
                lights.Add(new GDict { { "light", ((OmniLight3D)cur) }, { "base", VFloat(((OmniLight3D)cur).GetMeta("night_base_e")) } });
            }
            else if ((cur is MeshInstance3D))
            {
                MeshInstance3D mi = (((MeshInstance3D)cur) as MeshInstance3D);
                List<Material> mats = new List<Material>();
                if ((mi.MaterialOverride != null))
                {
                    mats.Add(mi.MaterialOverride);
                }
                if ((mi.Mesh != null))
                {
                    for (int si = 0; si < mi.Mesh.GetSurfaceCount(); si++)
                    {
                        Material sm = mi.GetActiveMaterial(si);
                        if ((sm != null))
                        {
                            mats.Add(sm);
                        }
                    }
                }
                foreach (Material m in mats)
                {
                    if ((m is StandardMaterial3D))
                    {
                        string _m1 = ((StandardMaterial3D)m).ResourceName;
                        if (_m1 == "VillageLanternGlow")
                        {
                            lantern_mat = (((StandardMaterial3D)m) as StandardMaterial3D);
                        }
                        else if (_m1 == "VillageWindowGlow")
                        {
                            window_mat = (((StandardMaterial3D)m) as StandardMaterial3D);
                        }
                        else if (_m1 == "VillageCobble")
                        {
                            mat_cobble = (((StandardMaterial3D)m) as StandardMaterial3D);
                        }
                        else if (_m1 == "VillagePlazaBrick")
                        {
                            mat_plaza = (((StandardMaterial3D)m) as StandardMaterial3D);
                        }
                        else if (_m1 == "VillagePackedMud")
                        {
                            mat_mud = (((StandardMaterial3D)m) as StandardMaterial3D);
                        }
                    }
                }
            }
            foreach (Node gc in cur.GetChildren())
            {
                stack.Add(gc);
            }
        }
        root.SetMeta("village_lights", lights);
        if ((lantern_mat != null))
        {
            root.SetMeta("lantern_mat", lantern_mat);
        }
        if ((window_mat != null))
        {
            root.SetMeta("window_mat", window_mat);
        }
        GArray cobbles = new GArray();
        if ((mat_cobble != null))
        {
            cobbles.Add(mat_cobble);
        }
        if ((mat_plaza != null))
        {
            cobbles.Add(mat_plaza);
        }
        if ((mat_mud != null))
        {
            cobbles.Add(mat_mud);
        }
        root.SetMeta("cobble_mats", cobbles);
    }

    private static bool MatchesVillageBake(PackedScene scene, string signature)
    {
        if (scene == null) return false;
        var state = scene.GetState();
        if (state.GetNodeCount() == 0) return false;
        for (int i = 0; i < state.GetNodePropertyCount(0); i++)
            if (state.GetNodePropertyName(0, i) == "metadata/vb_sig")
                return state.GetNodePropertyValue(0, i).AsString() == signature;
        return false;
    }

    public static Node3D build_village(Node3D terrain, Node village_region = null)
    {
        return BuildVillagePhased(terrain, village_region, null).GetAwaiter().GetResult();
    }

    internal static async System.Threading.Tasks.Task<Node3D> BuildVillagePhased(Node3D terrain, Node village_region, DesktopWorldBoot boot)
    {
        string sig = _compute_village_sig(terrain);
        Node3D root = null;
        if (ResourceLoader.Exists(VILLAGE_CACHE_PATH))
        {
            var saved = ResourceLoader.Load<PackedScene>(VILLAGE_CACHE_PATH, "", ResourceLoader.CacheMode.Ignore);
            // Reject an obsolete bake *before* instantiation. Loading and then
            // freeing the old nested GLBs can already orphan children.
            if (MatchesVillageBake(saved, sig) && saved.Instantiate() is Node3D inst)
            {
                Node old = terrain.GetNodeOrNull("Village");
                if (old != null)
                {
                    old.Name = "Village_Old";
                    old.QueueFree();
                }
                inst.Name = "Village";
                terrain.AddChild(inst);
                _restore_cached_village_refs(inst);
                update_night_lights(inst, 0.0f, 0.0f);
                root = inst;
            }
        }
        if ((root == null))
        {
            VillageBuilder builder = new VillageBuilder();
            root = await builder.BuildIntoPhased(terrain, boot);
            if ((root != null))
            {
                root.SetMeta("vb_sig", sig);
                string dir_abs = ProjectSettings.GlobalizePath(VILLAGE_CACHE_PATH.GetBaseDir());
                DirAccess.MakeDirRecursiveAbsolute(dir_abs);
                if (DirAccess.DirExistsAbsolute(dir_abs))
                {
                    if (boot != null) await boot.PaintPhase("Saving the prepared village for future starts…");
                    _set_owner_recursive(root, root);
                    PackedScene ps = new PackedScene();
                    // Night lights contain runtime node references, not assets.
                    // They are collected again by _restore_cached_village_refs.
                    var lights = root.GetMeta("village_lights");
                    root.RemoveMeta("village_lights");
                    Error packed;
                    try { packed = ps.Pack(root); }
                    finally { root.SetMeta("village_lights", lights); }
                    if (packed == Error.Ok)
                    {
                        // This is a disposable local cache, not a shipped asset. Avoid
                        // compressing the whole scene on the startup/render thread.
                        if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
                        ResourceSaver.Save(ps, VILLAGE_CACHE_PATH, boot == null
                            ? ResourceSaver.SaverFlags.Compress : (ResourceSaver.SaverFlags)0);
                    }
                }
            }
        }
        if (root != null) ShadePlaza(root);
        if ((((root != null) && (village_region != null)) && village_region.HasMethod("get_profile")))
        {
            Variant vp = village_region.Call("get_profile");
            if ((vp.VariantType != Variant.Type.Nil))
            {
                root.SetMeta("harbor_ropes_decorative_only", VBool(CallMethod(vp.AsGodotObject(), "get", "harbor_ropes_decorative_only")));
            }
        }
        return root;
    }

    public static void update_night_lights(Node village_root, float strength, float wetness = 0.0f)
    {
        if (((village_root == null) || !(is_instance_valid(village_root))))
        {
            return;
        }
        float s = clampf(strength, 0.0f, 1.0f);
        float w = clampf(wetness, 0.0f, 1.0f);
        GArray lights = VArr(village_root.GetMeta("village_lights", new GArray()));
        foreach (Variant item in lights)
        {
            GDict d = VDict(item);
            OmniLight3D omni = VObj<OmniLight3D>(DGet(d, "light"));
            if (((omni != null) && is_instance_valid(omni)))
            {
                float base_e = (float)(DFloat(d, "base", 1.25f));
                omni.Visible = (s > 0.02f);
                omni.LightEnergy = (base_e * s);
            }
        }
        StandardMaterial3D l_mat = VObj<StandardMaterial3D>(village_root.GetMeta("lantern_mat", default(Variant)));
        if ((l_mat != null))
        {
            l_mat.AlbedoColor = new Color(.63f,.445f,.215f).Lerp(new Color(1f,.9f,.65f),s);
            l_mat.EmissionEnergyMultiplier = lerpf(.025f, 3.8f, s);
        }
        StandardMaterial3D w_mat = VObj<StandardMaterial3D>(village_root.GetMeta("window_mat", default(Variant)));
        if ((w_mat != null))
        {
            w_mat.AlbedoColor = new Color(.52f,.455f,.36f).Lerp(new Color(.95f,.76f,.44f),s);
            w_mat.EmissionEnergyMultiplier = lerpf(.018f, 1.55f, s);
        }
        GArray cobbles = VArr(village_root.GetMeta("cobble_mats", new GArray()));
        foreach (Variant cm in cobbles)
        {
            StandardMaterial3D sm = VObj<StandardMaterial3D>(cm);
            if ((sm != null))
            {
                sm.Roughness = lerpf(0.92f, 0.36f, w);
                sm.MetallicSpecular = lerpf(0.08f, 0.30f, w);
            }
        }
    }

    public void _register_night_light(OmniLight3D light, float base_energy)
    {
        light.SetMeta("night_base_e", base_energy);
        _night_lights.Add(new GDict { { "light", light }, { "base", base_energy } });
    }

    public Node3D _build_into(Node3D terrain)
    {
        return BuildIntoPhased(terrain, null).GetAwaiter().GetResult();
    }

    private async Task<Node3D> BuildIntoPhased(Node3D terrain, DesktopWorldBoot boot)
    {
        try { return await AssembleVillage(terrain, boot); }
        finally
        {
            // Detached templates are Nodes, not reference-counted resources.
            foreach (Variant value in _ext_scene_cache.Values)
                if (value.AsGodotObject() is Node template && IsInstanceValid(template) && template.GetParent() == null)
                    template.Free();
            _ext_scene_cache.Clear();
        }
    }

    private async Task<Node3D> AssembleVillage(Node3D terrain, DesktopWorldBoot boot)
    {
        Node old = terrain.GetNodeOrNull("Village");
        if ((old != null))
        {
            old.Name = "Village_Old";
            old.QueueFree();
        }
        _night_lights.Clear();
        _init_shared_materials();
        Node3D root = new Node3D();
        root.Name = "Village";
        terrain.AddChild(root);
        StaticBody3D colliders = new StaticBody3D();
        colliders.Name = "VillageColliders";
        colliders.CollisionLayer = (uint)(LAYER_OBSTACLES);
        colliders.CollisionMask = (uint)(0);
        root.AddChild(colliders);
        if (boot != null) await boot.PaintPhase("Laying village roads and the plaza…");
        float plaza_center_top = _build_plaza_and_roads(root, colliders, terrain);
        GDict floor_heights = new GDict();
        if (boot != null) await boot.PaintPhase("Assembling village buildings…");
        foreach (GDict spec in HOUSE_SPECS)
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            float fy = _build_house(root, colliders, terrain, spec);
            floor_heights[str(spec["name"])] = fy;
        }
        if (boot != null) await boot.PaintPhase("Connecting bridges, streets and markets…");
        float north_y = maxf((float)(DFloat(floor_heights, "GateTowerWest", VILLAGE_CENTER.Y)), (float)(DFloat(floor_heights, "GateTowerEast", VILLAGE_CENTER.Y)));
        _build_gatehouse_bridge(root, colliders, "NorthGateBridge", (new Vector2(0.0f, -52.5f) * V_SCALE), 0.0f, north_y);
        float south_y = maxf((float)(DFloat(floor_heights, "SouthGateWest", VILLAGE_CENTER.Y)), (float)(DFloat(floor_heights, "SouthGateEast", VILLAGE_CENTER.Y)));
        _build_gatehouse_bridge(root, colliders, "SouthGateBridge", (new Vector2(0.0f, 52.5f) * V_SCALE), PI, south_y);
        float west_y = maxf((float)(DFloat(floor_heights, "WestGateTowerNorth", VILLAGE_CENTER.Y)), (float)(DFloat(floor_heights, "WestGateTowerSouth", VILLAGE_CENTER.Y)));
        _build_gatehouse_bridge(root, colliders, "WestGateBridge", (new Vector2(-58.5f, 0.0f) * V_SCALE), (-PI * 0.5f), west_y);
        float east_y = maxf((float)(DFloat(floor_heights, "EastGatehouseTower", VILLAGE_CENTER.Y)), (float)(DFloat(floor_heights, "EastGateSouthTower", VILLAGE_CENTER.Y)));
        _build_gatehouse_bridge(root, colliders, "EastGateBridge", (new Vector2(58.5f, 0.0f) * V_SCALE), (PI * 0.5f), east_y);
        _build_well(root, colliders, terrain, plaza_center_top);
        _build_market_stalls(root, colliders, terrain);
        _build_street_lanterns(root, colliders, terrain);
        _build_town_trees(root, colliders, terrain);
        _build_props_and_fences(root, colliders, terrain);
        _build_plaza_bunting(root, terrain, plaza_center_top);
        _build_plaza_ambiance(root, plaza_center_top);
        if (boot != null) await boot.PaintPhase("Building the fishing harbor…");
        _build_fishing_dock(root, colliders, terrain);
        if (boot != null) await boot.PaintPhase("Combining village scenery meshes…");
        await BatchVillageMeshesPhased(root, boot);
        root.SetMeta("village_lights", ToGArray(new List<GDict>(_night_lights)));
        root.SetMeta("lantern_mat", _mat_lantern_glow);
        root.SetMeta("window_mat", _mat_window_glow);
        root.SetMeta("cobble_mats", new GArray { _mat_cobble, _mat_plaza_brick, _mat_packed_mud });
        root.SetMeta("dock_shore_xy", _dock_shore_xy);
        root.SetMeta("dock_cottage_xy", _dock_cottage_xy);
        root.SetMeta("dock_yaw", _dock_yaw);
        update_night_lights(root, 0.0f, 0.0f);
        return root;
    }

    public void _init_shared_materials()
    {
        _mat_stone_foundation = _extract_floor_material("Prop_ExteriorBorder_Straight1.gltf", new Color(0.78f, 0.77f, 0.74f), new Color(0.36f, 0.35f, 0.33f));
        _mat_wood_trim = _extract_floor_material("Wall_Arch.gltf", new Color(0.95f, 0.92f, 0.88f), new Color(0.46f, 0.34f, 0.22f));
        _mat_wood_dark = _extract_floor_material("Wall_Arch.gltf", new Color(0.68f, 0.60f, 0.52f), new Color(0.31f, 0.21f, 0.14f));
        _mat_dock_oak = _make_matte_mat(new Color(0.42f, 0.28f, 0.18f), 0.92f);
        _mat_rope = _make_matte_mat(new Color(0.74f, 0.61f, 0.39f), 0.96f);
        _mat_iron = _make_matte_mat(new Color(0.20f, 0.21f, 0.23f), 0.88f);
        _mat_well_water = _make_matte_mat(new Color(0.14f, 0.24f, 0.28f), 0.32f);
        _mat_cobble = _extract_floor_material("Floor_UnevenBrick.gltf", new Color(0.86f, 0.85f, 0.83f), new Color(0.45f, 0.43f, 0.40f));
        _mat_cobble.ResourceName = "VillageCobble";
        _mat_plaza_brick = _extract_floor_material("Floor_RedBrick.gltf", new Color(0.90f, 0.84f, 0.80f), new Color(0.54f, 0.38f, 0.32f));
        _mat_plaza_brick.ResourceName = "VillagePlazaBrick";
        _mat_packed_mud = _make_matte_mat(new Color(0.38f, 0.30f, 0.22f), 0.96f);
        _mat_packed_mud.ResourceName = "VillagePackedMud";
        _mat_coastal_rock = _make_matte_mat(new Color(0.62f, 0.59f, 0.53f), 0.94f);
        _mat_coastal_rock.MetallicSpecular = 0.06f;
        _mat_lantern_glow = new StandardMaterial3D();
        _mat_lantern_glow.ResourceName = "VillageLanternGlow";
        _mat_lantern_glow.AlbedoColor = new Color(1.0f, 0.90f, 0.65f);
        _mat_lantern_glow.Roughness = 0.85f;
        _mat_lantern_glow.Metallic = 0.0f;
        _mat_lantern_glow.MetallicSpecular = 0.08f;
        _mat_lantern_glow.EmissionEnabled = true;
        _mat_lantern_glow.Emission = new Color(1.0f, 0.74f, 0.32f);
        _mat_lantern_glow.EmissionEnergyMultiplier = 3.8f;
        _mat_window_glow = new StandardMaterial3D();
        _mat_window_glow.ResourceName = "VillageWindowGlow";
        _mat_window_glow.AlbedoColor = new Color(0.95f, 0.76f, 0.44f);
        _mat_window_glow.Roughness = 0.45f;
        _mat_window_glow.Metallic = 0.0f;
        _mat_window_glow.MetallicSpecular = 0.12f;
        _mat_window_glow.EmissionEnabled = true;
        _mat_window_glow.Emission = new Color(1.0f, 0.68f, 0.28f);
        _mat_window_glow.EmissionEnergyMultiplier = 1.55f;
        Image simg = Image.Create(24, 24, false, Image.Format.Rgba8);
        for (int py = 0; py < 24; py++)
        {
            for (int px = 0; px < 24; px++)
            {
                float d = new Vector2((((((float)(px) + 0.5f)) / 12.0f) - 1.0f), (((((float)(py) + 0.5f)) / 12.0f) - 1.0f)).Length();
                float a = pow(clampf((1.0f - d), 0.0f, 1.0f), 1.7f);
                simg.SetPixel(px, py, new Color(1.0f, 1.0f, 1.0f, a));
            }
        }
        ImageTexture stex = ImageTexture.CreateFromImage(simg);
        StandardMaterial3D smat = new StandardMaterial3D();
        smat.AlbedoTexture = stex;
        smat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        smat.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        smat.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
        smat.BillboardKeepScale = true;
        smat.VertexColorUseAsAlbedo = true;
        smat.NoDepthTest = false;
        _smoke_mesh = new QuadMesh();
        _smoke_mesh.Size = new Vector2(0.85f, 0.85f);
        _smoke_mesh.Material = smat;
        _smoke_pmat = new ParticleProcessMaterial();
        _smoke_pmat.Direction = new Vector3(0.32f, 1.0f, 0.14f);
        _smoke_pmat.Spread = 16.0f;
        _smoke_pmat.InitialVelocityMin = 0.85f;
        _smoke_pmat.InitialVelocityMax = 1.35f;
        _smoke_pmat.Gravity = new Vector3(0.16f, 0.14f, 0.06f);
        _smoke_pmat.ScaleMin = 0.55f;
        _smoke_pmat.ScaleMax = 1.35f;
        Gradient grad = new Gradient();
        grad.Offsets = new float[] { 0.0f, 0.22f, 0.72f, 1.0f };
        grad.Colors = new Color[] { new Color(0.95f, 0.92f, 0.88f, 0.0f), new Color(0.92f, 0.90f, 0.87f, 0.34f), new Color(0.88f, 0.88f, 0.90f, 0.18f), new Color(0.86f, 0.86f, 0.90f, 0.0f) };
        GradientTexture1D gtex = new GradientTexture1D();
        gtex.Gradient = grad;
        _smoke_pmat.ColorRamp = gtex;
    }

    public StandardMaterial3D _extract_floor_material(string rel_path, Color tint, Color fallback_col)
    {
        Mesh mesh = _get_mesh(rel_path);
        if (((mesh != null) && (mesh.GetSurfaceCount() > 0)))
        {
            StandardMaterial3D @base = (mesh.SurfaceGetMaterial(0) as StandardMaterial3D);
            if (((@base != null) && (@base.AlbedoTexture != null)))
            {
                StandardMaterial3D mat = new StandardMaterial3D();
                mat.AlbedoTexture = @base.AlbedoTexture;
                mat.AlbedoColor = tint;
                mat.Roughness = 0.92f;
                mat.Metallic = 0.0f;
                mat.MetallicSpecular = 0.08f;
                mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
                mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
                return mat;
            }
        }
        return _make_matte_mat(fallback_col, 0.92f);
    }

    public StandardMaterial3D _make_matte_mat(Color col, float rough = 0.90f)
    {
        StandardMaterial3D mat = new StandardMaterial3D();
        mat.AlbedoColor = col;
        mat.Roughness = rough;
        mat.Metallic = 0.0f;
        mat.MetallicSpecular = 0.08f;
        mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
        return mat;
    }

    public float _sample_h(Node3D terrain, float wx, float wz)
    {
        if (terrain.HasMethod("sample_surface_exact"))
        {
            Vector4 res = (Vector4)terrain.Call("sample_surface_exact", wx, wz);
            return (float)(res.W);
        }
        return VFloat(terrain.Call("sample_height", wx, wz));
    }

    public Vector2 _sample_patch_minmax(Node3D terrain, float cx, float cz, float hx, float hz, float yaw = 0.0f)
    {
        float min_h = INF;
        float max_h = -INF;
        float c = cos(yaw);
        float s = sin(yaw);
        foreach (Variant ix in new GArray { -1.0f, 0.0f, 1.0f })
        {
            foreach (Variant iz in new GArray { -1.0f, 0.0f, 1.0f })
            {
                float lx = (VFloat(ix) * hx);
                float lz = (VFloat(iz) * hz);
                float wx = ((cx + (lx * c)) + (lz * s));
                float wz = ((cz - (lx * s)) + (lz * c));
                float h = _sample_h(terrain, wx, wz);
                min_h = minf(min_h, h);
                max_h = maxf(max_h, h);
            }
        }
        return new Vector2(min_h, max_h);
    }

    public bool _is_runtime_animated_mat(Material mat)
    {
        return (((((mat == _mat_window_glow) || (mat == _mat_lantern_glow)) || (mat == _mat_cobble)) || (mat == _mat_plaza_brick)) || (mat == _mat_packed_mud));
    }

    public string _texture_signature(Texture2D tex)
    {
        if ((tex == null))
        {
            return "none";
        }
        int tid = (int)(tex.GetInstanceId());
        if (_tex_sig_cache.ContainsKey(tid))
        {
            return str(_tex_sig_cache[tid]);
        }
        string sig = "";
        if ((tex.ResourcePath != ""))
        {
            sig = ("p:" + tex.ResourcePath);
        }
        else
        {
            Image img = tex.GetImage();
            if (((img != null) && !(img.IsEmpty())))
            {
                HashingContext hc = new HashingContext();
                hc.Start(HashingContext.HashType.Md5);
                hc.Update(img.GetData());
                sig = FormatArgs("i:%dx%d:%d:%s", img.GetWidth(), img.GetHeight(), (int)(img.GetFormat()), hc.Finish().hex_encode());
            }
            else
            {
                sig = Format("id:%d", tid);
            }
        }
        _tex_sig_cache[tid] = sig;
        return sig;
    }

    public string _material_signature(StandardMaterial3D mat)
    {
        int em_c = (mat.EmissionEnabled ? (int)(mat.Emission.ToRgba32()) : 0);
        int em_e = (mat.EmissionEnabled ? (int)(round((mat.EmissionEnergyMultiplier * 100.0f))) : 0);
        return FormatArgs("%s|%x|%d|%d|%d|%d|%d|%s|%s|%d|%x|%d|%s|%d", _texture_signature(mat.AlbedoTexture), mat.AlbedoColor.ToRgba32(), (int)(round((mat.Roughness * 100.0f))), (int)(mat.Transparency), (int)(round((mat.AlphaScissorThreshold * 100.0f))), (int)(mat.CullMode), (int)(mat.ShadingMode), str(mat.Uv1Scale), str(mat.Uv1Offset), (mat.EmissionEnabled ? 1 : 0), em_c, em_e, (mat.NormalEnabled ? _texture_signature(mat.NormalTexture) : "none"), (mat.VertexColorUseAsAlbedo ? 1 : 0));
    }

    public Material _normalize_matte_material(Material src)
    {
        if (((src == null) || !(((src is StandardMaterial3D)))))
        {
            return src;
        }
        if (_is_runtime_animated_mat(src))
        {
            return src;
        }
        int rid = (int)(src.GetInstanceId());
        if (_mat_cache.ContainsKey(rid))
        {
            return VObj<Material>(_mat_cache[rid]);
        }
        StandardMaterial3D mat = (src.Duplicate() as StandardMaterial3D);
        mat.Metallic = 0.0f;
        mat.MetallicSpecular = 0.08f;
        mat.Roughness = maxf(mat.Roughness, 0.88f);
        mat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        if ((mat.Transparency == BaseMaterial3D.TransparencyEnum.Disabled))
        {
            mat.CullMode = BaseMaterial3D.CullModeEnum.Back;
        }
        else
        {
            mat.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        }
        string sig = _material_signature(mat);
        if (_mat_sig_cache.ContainsKey(sig))
        {
            Material shared = VObj<Material>(_mat_sig_cache[sig]);
            _mat_cache[rid] = shared;
            return shared;
        }
        _mat_sig_cache[sig] = mat;
        _mat_cache[rid] = mat;
        return mat;
    }

    public Mesh _get_mesh(string rel_path)
    {
        if (_mesh_cache.ContainsKey(rel_path))
        {
            return VObj<Mesh>(_mesh_cache[rel_path]);
        }
        string full_path = (ASSET_DIR + rel_path);
        PackedScene scene = (GD.Load(full_path) as PackedScene);
        if ((scene == null))
        {
            push_error(("VillageBuilder: failed to load glTF scene: " + full_path));
            return null;
        }
        Node inst = scene.Instantiate();
        MeshInstance3D mi = _find_first_mesh_instance(inst);
        Mesh normalized_mesh = null;
        if (((mi != null) && (mi.Mesh != null)))
        {
            normalized_mesh = (mi.Mesh.Duplicate() as Mesh);
            for (int si = 0; si < normalized_mesh.GetSurfaceCount(); si++)
            {
                Material smat = normalized_mesh.SurfaceGetMaterial(si);
                if ((smat != null))
                {
                    normalized_mesh.SurfaceSetMaterial(si, _normalize_matte_material(smat));
                }
            }
        }
        inst.Free();
        _mesh_cache[rel_path] = normalized_mesh;
        return normalized_mesh;
    }

    public MeshInstance3D _find_first_mesh_instance(Node node)
    {
        if ((node is MeshInstance3D))
        {
            return (((MeshInstance3D)node) as MeshInstance3D);
        }
        foreach (Node child in node.GetChildren())
        {
            MeshInstance3D found = _find_first_mesh_instance(child);
            if ((found != null))
            {
                return found;
            }
        }
        return null;
    }

    public Texture2D _get_gray_tile_texture(Texture2D src_tex)
    {
        if ((_gray_tile_tex != null))
        {
            return _gray_tile_tex;
        }
        if (ResourceLoader.Exists(GRAY_TILE_TEX_PATH))
        {
            ImageTexture loaded = (GD.Load(GRAY_TILE_TEX_PATH) as ImageTexture);
            if ((loaded != null))
            {
                _gray_tile_tex = loaded;
                return _gray_tile_tex;
            }
        }
        Image img = null;
        Texture2D disk_tex = (GD.Load((ASSET_DIR + "T_RoundTiles_BaseColor.png")) as Texture2D);
        if ((disk_tex != null))
        {
            img = disk_tex.GetImage();
        }
        if (((((img == null) || img.IsEmpty())) && (src_tex != null)))
        {
            img = src_tex.GetImage();
        }
        if (((img == null) || img.IsEmpty()))
        {
            string abs_p = ProjectSettings.GlobalizePath((ASSET_DIR + "T_RoundTiles_BaseColor.png"));
            img = Image.LoadFromFile(abs_p);
        }
        if (((img == null) || img.IsEmpty()))
        {
            return src_tex;
        }
        Image gimg = (img.Duplicate() as Image);
        if (gimg.IsCompressed())
        {
            gimg.Decompress();
        }
        gimg.ClearMipmaps();
        gimg.Convert(Image.Format.Rgba8);
        for (int py = 0; py < gimg.GetHeight(); py++)
        {
            for (int px = 0; px < gimg.GetWidth(); px++)
            {
                Color c = gimg.GetPixel(px, py);
                float lum = clampf((((((c.R * 0.30f) + (c.G * 0.59f)) + (c.B * 0.11f))) * 1.08f), 0.0f, 1.0f);
                gimg.SetPixel(px, py, new Color(lum, lum, lum, c.A));
            }
        }
        gimg.GenerateMipmaps();
        _gray_tile_tex = ImageTexture.CreateFromImage(gimg);
        string dir_abs = ProjectSettings.GlobalizePath(GRAY_TILE_TEX_PATH.GetBaseDir());
        DirAccess.MakeDirRecursiveAbsolute(dir_abs);
        if (DirAccess.DirExistsAbsolute(dir_abs))
        {
            ResourceSaver.Save(_gray_tile_tex, GRAY_TILE_TEX_PATH, ResourceSaver.SaverFlags.Compress);
        }
        return _gray_tile_tex;
    }

    public Mesh _get_roof_mesh(string rel_path, string palette_name)
    {
        if (!(ROOF_PALETTES.ContainsKey(palette_name)))
        {
            return _get_mesh(rel_path);
        }
        string cache_key = ((rel_path + "::") + palette_name);
        if (_roof_mesh_cache.ContainsKey(cache_key))
        {
            return VObj<Mesh>(_roof_mesh_cache[cache_key]);
        }
        Mesh base_mesh = _get_mesh(rel_path);
        if ((base_mesh == null))
        {
            return null;
        }
        Color tint = VColor(ROOF_PALETTES[palette_name]);
        Mesh dup = (base_mesh.Duplicate() as Mesh);
        for (int si = 0; si < dup.GetSurfaceCount(); si++)
        {
            StandardMaterial3D mat = (dup.SurfaceGetMaterial(si) as StandardMaterial3D);
            if (((mat != null) && ((mat.ResourceName.Contains("RoundTiles") || (((mat.AlbedoTexture != null) && mat.AlbedoTexture.ResourcePath.Contains("RoundTiles")))))))
            {
                StandardMaterial3D tmat = (mat.Duplicate() as StandardMaterial3D);
                Texture2D gtex = _get_gray_tile_texture(mat.AlbedoTexture);
                if ((gtex != null))
                {
                    tmat.AlbedoTexture = gtex;
                }
                tmat.AlbedoColor = tint;
                string rsig = ((palette_name + "|") + _material_signature(tmat));
                if (_roof_mat_cache.ContainsKey(rsig))
                {
                    tmat = VObj<StandardMaterial3D>(_roof_mat_cache[rsig]);
                }
                else
                {
                    _roof_mat_cache[rsig] = tmat;
                }
                dup.SurfaceSetMaterial(si, tmat);
            }
        }
        _roof_mesh_cache[cache_key] = dup;
        return dup;
    }

    public MeshInstance3D _spawn_tinted_part(Node3D parent, string rel_path, string palette_name, Vector3 pos, float rot_y = 0.0f, Vector3 scale_vec = default)
    {
        Mesh mesh = _get_roof_mesh(rel_path, palette_name);
        if ((mesh == null))
        {
            return null;
        }
        if (scale_vec == Vector3.Zero)
        {
            scale_vec = Vector3.One;
        }
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = mesh;
        mi.Position = pos;
        mi.Rotation = new Vector3(0.0f, rot_y, 0.0f);
        mi.Scale = (scale_vec * V_SCALE);
        parent.AddChild(mi);
        return mi;
    }

    public MeshInstance3D _spawn_part(Node3D parent, string rel_path, Vector3 pos, float rot_y = 0.0f, Vector3 rot_euler = default, Vector3 scale_vec = default)
    {
        Mesh mesh = _get_mesh(rel_path);
        if ((mesh == null))
        {
            return null;
        }
        if (scale_vec == Vector3.Zero)
        {
            scale_vec = Vector3.One;
        }
        MeshInstance3D mi = new MeshInstance3D();
        mi.Mesh = mesh;
        mi.Position = pos;
        if ((rot_euler != Vector3.Inf) && (rot_euler != Vector3.Zero))
        {
            mi.Rotation = rot_euler;
        }
        else
        {
            mi.Rotation = new Vector3(0.0f, rot_y, 0.0f);
        }
        mi.Scale = (scale_vec * V_SCALE);
        parent.AddChild(mi);
        return mi;
    }

    public MeshInstance3D _add_box_visual(Node3D parent, string box_name, Vector3 pos, Vector3 size, Material mat, Vector3 rot = default)
    {
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = box_name;
        BoxMesh bm = new BoxMesh();
        bm.Size = size;
        mi.Mesh = bm;
        mi.MaterialOverride = mat;
        mi.Position = pos;
        mi.Rotation = rot;
        parent.AddChild(mi);
        return mi;
    }

    public MeshInstance3D _add_cylinder_visual(Node3D parent, string cyl_name, Vector3 pos, float top_r, float bottom_r, float height, Material mat, Vector3 rot = default, int radial_segs = 10)
    {
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = cyl_name;
        CylinderMesh cm = new CylinderMesh();
        cm.TopRadius = top_r;
        cm.BottomRadius = bottom_r;
        cm.Height = height;
        cm.RadialSegments = radial_segs;
        cm.Rings = 1;
        mi.Mesh = cm;
        mi.MaterialOverride = mat;
        mi.Position = pos;
        mi.Rotation = rot;
        parent.AddChild(mi);
        return mi;
    }

    public MeshInstance3D _add_rope_ring_visual(Node3D parent, string ring_name, Vector3 pos, float inner_r, float outer_r, Material mat)
    {
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = ring_name;
        TorusMesh tm = new TorusMesh();
        tm.InnerRadius = inner_r;
        tm.OuterRadius = outer_r;
        tm.Rings = 10;
        tm.RingSegments = 6;
        mi.Mesh = tm;
        mi.MaterialOverride = mat;
        mi.Position = pos;
        parent.AddChild(mi);
        return mi;
    }

    public void _spawn_rope_span(Node3D parent, string span_name, Vector3 p_a, Vector3 p_b, float radius, Material mat)
    {
        Vector3 delta = (p_b - p_a);
        float dist = delta.Length();
        if ((dist < 0.05f))
        {
            return;
        }
        Vector3 mid = (((p_a + p_b)) * 0.5f);
        Vector3 dir = (delta / dist);
        float yaw = atan2(dir.X, dir.Z);
        float horiz = new Vector2(dir.X, dir.Z).Length();
        float pitch = (-atan2(dir.Y, maxf(horiz, 0.0001f)) + (PI * 0.5f));
        _add_cylinder_visual(parent, span_name, mid, radius, radius, dist, mat, new Vector3(pitch, yaw, 0.0f), 6);
    }

    public void _spawn_mooring_dolphin(Node3D dock, StaticBody3D colliders, Basis d_basis, Vector2 local_xz, float bottom_y, float top_y)
    {
        float height = (top_y - bottom_y);
        float cy = (((top_y + bottom_y)) * 0.5f);
        List<Vector2> offsets = new List<Vector2> { new Vector2(0.0f, 0.20f), new Vector2(-0.18f, -0.12f), new Vector2(0.18f, -0.12f) };
        List<Vector3> tilts = new List<Vector3> { new Vector3(0.04f, 0.0f, 0.0f), new Vector3(-0.03f, 0.0f, 0.04f), new Vector3(-0.03f, 0.0f, -0.04f) };
        for (int i = 0; i < 3; i++)
        {
            float ox = (local_xz.X + offsets[i].X);
            float oz = (local_xz.Y + offsets[i].Y);
            float post_h = (height + (((i == 0) ? 0.28f : (-0.12f * (float)(i)))));
            float post_cy = (bottom_y + (post_h * 0.5f));
            _add_cylinder_visual(dock, Format("DolphinPost_%d", i), new Vector3(ox, post_cy, oz), 0.12f, 0.16f, post_h, _mat_dock_oak, tilts[i]);
        }
        _add_rope_ring_visual(dock, "DolphinRopeHi", new Vector3(local_xz.X, (top_y - 0.52f), local_xz.Y), 0.25f, 0.37f, _mat_rope);
        _add_rope_ring_visual(dock, "DolphinRopeLo", new Vector3(local_xz.X, (top_y - 0.72f), local_xz.Y), 0.26f, 0.38f, _mat_rope);
        Vector3 dw = (dock.Position + (d_basis * new Vector3(local_xz.X, cy, local_xz.Y)));
        _add_cylinder_collider(colliders, dw, 0.42f, height);
    }

    public void _add_box_collider(StaticBody3D colliders, Transform3D xform, Vector3 size)
    {
        if ((((size.X <= 0.02f) || (size.Y <= 0.02f)) || (size.Z <= 0.02f)))
        {
            return;
        }
        CollisionShape3D cs = new CollisionShape3D();
        BoxShape3D shape = new BoxShape3D();
        shape.Size = size;
        cs.Shape = shape;
        cs.Transform = xform;
        if (!(string.IsNullOrEmpty(_occluder_target_name)))
        {
            cs.SetMeta(new StringName("occluder_node"), _occluder_target_name);
        }
        colliders.AddChild(cs);
    }

    public void _add_cylinder_collider(StaticBody3D colliders, Vector3 pos, float radius, float height)
    {
        CollisionShape3D cs = new CollisionShape3D();
        CylinderShape3D shape = new CylinderShape3D();
        shape.Radius = radius;
        shape.Height = height;
        cs.Shape = shape;
        cs.Position = pos;
        if (!(string.IsNullOrEmpty(_occluder_target_name)))
        {
            cs.SetMeta(new StringName("occluder_node"), _occluder_target_name);
        }
        colliders.AddChild(cs);
    }

    public float _build_plaza_and_roads(Node3D root, StaticBody3D colliders, Node3D terrain)
    {
        Node3D roads_node = new Node3D();
        roads_node.Name = "CobblestoneNetwork";
        root.AddChild(roads_node);
        _add_draped_surface(roads_node, colliders, terrain, "PlazaOuterRing", (-13.2f * V_SCALE), (13.2f * V_SCALE), (-13.2f * V_SCALE), (13.2f * V_SCALE), 1.0f, 0.040f, _mat_plaza_brick);
        _add_draped_surface(roads_node, colliders, terrain, "PlazaInnerCobble", (-10.2f * V_SCALE), (10.2f * V_SCALE), (-10.2f * V_SCALE), (10.2f * V_SCALE), 1.0f, 0.055f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "PlazaCenterApron", (-3.4f * V_SCALE), (3.4f * V_SCALE), (-3.4f * V_SCALE), (3.4f * V_SCALE), 1.0f, 0.070f, _mat_plaza_brick);
        _add_draped_surface(roads_node, colliders, terrain, "GuildhallForecourt", (-12.5f * V_SCALE), (-4.5f * V_SCALE), (-16.0f * V_SCALE), (-12.8f * V_SCALE), 1.0f, 0.038f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "AbbeyForecourt", (4.5f * V_SCALE), (12.5f * V_SCALE), (-16.0f * V_SCALE), (-12.8f * V_SCALE), 1.0f, 0.038f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "NorthHighStreet", (-2.5f * V_SCALE), (2.5f * V_SCALE), (-56.5f * V_SCALE), (-12.8f * V_SCALE), 1.0f, 0.048f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "SouthHighStreet", (-2.5f * V_SCALE), (2.5f * V_SCALE), (12.8f * V_SCALE), (56.5f * V_SCALE), 1.0f, 0.048f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "WestArtisanAve", (-62.5f * V_SCALE), (-12.8f * V_SCALE), (-2.5f * V_SCALE), (2.5f * V_SCALE), 1.0f, 0.048f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "EastMarketStreet", (12.8f * V_SCALE), (62.5f * V_SCALE), (-2.5f * V_SCALE), (2.5f * V_SCALE), 1.0f, 0.048f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "NorthRingLane", (-37.8f * V_SCALE), (37.8f * V_SCALE), (-33.8f * V_SCALE), (-30.2f * V_SCALE), 1.0f, 0.044f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "SouthRingLane", (-37.8f * V_SCALE), (37.8f * V_SCALE), (30.2f * V_SCALE), (33.8f * V_SCALE), 1.0f, 0.044f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "WestRingLane", (-37.8f * V_SCALE), (-34.2f * V_SCALE), (-30.2f * V_SCALE), (30.2f * V_SCALE), 1.0f, 0.044f, _mat_cobble);
        _add_draped_surface(roads_node, colliders, terrain, "EastRingLane", (34.2f * V_SCALE), (37.8f * V_SCALE), (-30.2f * V_SCALE), (30.2f * V_SCALE), 1.0f, 0.044f, _mat_cobble);
        foreach (Variant side_x in new GArray { -11.0f, -9.0f, -7.0f, -5.0f, 5.0f, 7.0f, 9.0f, 11.0f })
        {
            float nx_n = (VILLAGE_CENTER.X + (VFloat(side_x) * V_SCALE));
            _spawn_part(roads_node, "Prop_ExteriorBorder_Straight1.gltf", new Vector3(nx_n, (_sample_h(terrain, nx_n, (VILLAGE_CENTER.Z + (13.2f * V_SCALE))) - 0.02f), (VILLAGE_CENTER.Z + (13.2f * V_SCALE))), 0.0f);
        }
        foreach (Variant side_z in new GArray { -11.0f, -9.0f, -7.0f, -5.0f, 5.0f, 7.0f, 9.0f, 11.0f })
        {
            float nz_n = (VILLAGE_CENTER.Z + (VFloat(side_z) * V_SCALE));
            _spawn_part(roads_node, "Prop_ExteriorBorder_Straight1.gltf", new Vector3((VILLAGE_CENTER.X - (13.2f * V_SCALE)), (_sample_h(terrain, (VILLAGE_CENTER.X - (13.2f * V_SCALE)), nz_n) - 0.02f), nz_n), (-PI * 0.5f));
            _spawn_part(roads_node, "Prop_ExteriorBorder_Straight1.gltf", new Vector3((VILLAGE_CENTER.X + (13.2f * V_SCALE)), (_sample_h(terrain, (VILLAGE_CENTER.X + (13.2f * V_SCALE)), nz_n) - 0.02f), nz_n), (PI * 0.5f));
        }
        return (_sample_h(terrain, VILLAGE_CENTER.X, VILLAGE_CENTER.Z) + 0.070f);
    }

    public void _add_draped_surface(Node3D parent, StaticBody3D colliders, Node3D terrain, string surf_name, float off_x0, float off_x1, float off_z0, float off_z1, float step, float lift_y, Material mat)
    {
        int nx = maxi(1, (int)(round((((off_x1 - off_x0)) / step))));
        int nz = maxi(1, (int)(round((((off_z1 - off_z0)) / step))));
        float dx = (((off_x1 - off_x0)) / (float)(nx));
        float dz = (((off_z1 - off_z0)) / (float)(nz));
        List<Vector3> grid = new List<Vector3>();
        ResizeList(grid, (((nx + 1)) * ((nz + 1))));
        for (int ix = 0; ix < (nx + 1); ix++)
        {
            float wx = ((VILLAGE_CENTER.X + off_x0) + ((float)(ix) * dx));
            for (int iz = 0; iz < (nz + 1); iz++)
            {
                float wz = ((VILLAGE_CENTER.Z + off_z0) + ((float)(iz) * dz));
                float h = _sample_h(terrain, wx, wz);
                h = maxf(h, _sample_h(terrain, (wx - (dx * 0.5f)), wz));
                h = maxf(h, _sample_h(terrain, (wx + (dx * 0.5f)), wz));
                h = maxf(h, _sample_h(terrain, wx, (wz - (dz * 0.5f))));
                h = maxf(h, _sample_h(terrain, wx, (wz + (dz * 0.5f))));
                grid[((ix * ((nz + 1))) + iz)] = new Vector3(wx, (h + lift_y), wz);
            }
        }
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var col_faces = new List<Vector3>();
        float uv_scale = 0.5f;
        for (int idx = 0; idx < grid.Count; idx++)
        {
            Vector3 p = grid[idx];
            st.SetUV(new Vector2((p.X * uv_scale), (p.Z * uv_scale)));
            st.AddVertex(p);
        }
        int stride = (nz + 1);
        for (int ix = 0; ix < nx; ix++)
        {
            for (int iz = 0; iz < nz; iz++)
            {
                int i00 = ((ix * stride) + iz);
                int i10 = ((((ix + 1)) * stride) + iz);
                int i01 = ((ix * stride) + ((iz + 1)));
                int i11 = ((((ix + 1)) * stride) + ((iz + 1)));
                st.AddIndex(i00);
                st.AddIndex(i10);
                st.AddIndex(i11);
                st.AddIndex(i00);
                st.AddIndex(i11);
                st.AddIndex(i01);
                Vector3 p00 = grid[i00];
                Vector3 p10 = grid[i10];
                Vector3 p01 = grid[i01];
                Vector3 p11 = grid[i11];
                col_faces.Add(p00);
                col_faces.Add(p10);
                col_faces.Add(p11);
                col_faces.Add(p00);
                col_faces.Add(p11);
                col_faces.Add(p01);
            }
        }
        float skirt_drop = 0.85f;
        int next_v = grid.Count;
        void add_skirt_quad(Vector3 a, Vector3 b, Vector3 abot, Vector3 bbot)
        {
            st.SetUV(new Vector2((a.X * uv_scale), (a.Z * uv_scale)));
            st.AddVertex(a);
            st.SetUV(new Vector2((b.X * uv_scale), (b.Z * uv_scale)));
            st.AddVertex(b);
            st.SetUV(new Vector2((bbot.X * uv_scale), (bbot.Z * uv_scale)));
            st.AddVertex(bbot);
            st.SetUV(new Vector2((abot.X * uv_scale), (abot.Z * uv_scale)));
            st.AddVertex(abot);
            st.AddIndex(next_v);
            st.AddIndex((next_v + 3));
            st.AddIndex((next_v + 2));
            st.AddIndex(next_v);
            st.AddIndex((next_v + 2));
            st.AddIndex((next_v + 1));
            next_v += 4;
        }
        Vector3 drop_v = new Vector3(0.0f, skirt_drop, 0.0f);
        for (int ix = 0; ix < nx; ix++)
        {
            Vector3 a0 = grid[(ix * stride)];
            Vector3 b0 = grid[(((ix + 1)) * stride)];
            add_skirt_quad(a0, b0, (a0 - drop_v), (b0 - drop_v));
            Vector3 a1 = grid[((ix * stride) + nz)];
            Vector3 b1 = grid[((((ix + 1)) * stride) + nz)];
            add_skirt_quad(b1, a1, (b1 - drop_v), (a1 - drop_v));
        }
        for (int iz = 0; iz < nz; iz++)
        {
            Vector3 c0 = grid[iz];
            Vector3 d0 = grid[(iz + 1)];
            add_skirt_quad(d0, c0, (d0 - drop_v), (c0 - drop_v));
            Vector3 c1 = grid[((nx * stride) + iz)];
            Vector3 d1 = grid[((nx * stride) + ((iz + 1)))];
            add_skirt_quad(c1, d1, (c1 - drop_v), (d1 - drop_v));
        }
        st.GenerateNormals();
        ArrayMesh mesh = st.Commit();
        MeshInstance3D mi = new MeshInstance3D();
        mi.Name = surf_name;
        mi.Mesh = mesh;
        mi.MaterialOverride = mat;
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        parent.AddChild(mi);
        if (!((col_faces.Count == 0)))
        {
            ConcavePolygonShape3D col_shape = new ConcavePolygonShape3D();
            col_shape.SetFaces(col_faces.ToArray());
            CollisionShape3D cs = new CollisionShape3D();
            cs.Shape = col_shape;
            colliders.AddChild(cs);
        }
    }

    private static void MapGateMasonry(MeshInstance3D gallery)
    {
        // Match Wall_UnevenBrick_Straight's texture density (1 × 1.423 tiles
        // per wall cell). A default box squeezes all six faces onto one tile.
        using var faces = gallery.Mesh.SurfaceGetArrays(0);
        Vector3[] positions = faces[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        Vector3[] normals = faces[(int)Mesh.ArrayType.Normal].AsVector3Array();
        var uv = new Vector2[positions.Length];
        for (int i = 0; i < positions.Length; ++i)
        {
            Vector3 p = positions[i];
            Vector3 n = normals[i];
            if (Mathf.Abs(n.Y) > 0.5f)
                uv[i] = new Vector2(p.X, p.Z) / CELL;
            else
                uv[i] = new Vector2((p.X * n.Z - p.Z * n.X) / CELL, -p.Y * 1.42321f / STORY_H);
        }
        faces[(int)Mesh.ArrayType.TexUV] = uv;
        var mapped = new ArrayMesh();
        mapped.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, faces);
        gallery.Mesh = mapped;
    }

    private void FrameGateFrieze(Node3D bridge, float faceZ)
    {
        float z = faceZ + Mathf.Sign(faceZ) * 0.061f * V_SCALE;
        _add_box_visual(bridge, "FriezeSill", new Vector3(0f, 4.53f * V_SCALE, z),
            new Vector3(5.28f, 0.12f, 0.12f) * V_SCALE, _mat_wood_trim);
        foreach (float side in new[] { -1f, 1f })
        {
            _add_box_visual(bridge, "FriezePost", new Vector3(side * 0.79f * V_SCALE, 5f * V_SCALE, z),
                new Vector3(0.13f, 0.86f, 0.105f) * V_SCALE, _mat_wood_trim);
            _add_box_visual(bridge, "FriezeBrace", new Vector3(side * 1.32f * V_SCALE, 5f * V_SCALE, z),
                new Vector3(1.28f, 0.11f, 0.09f) * V_SCALE, _mat_wood_trim, new Vector3(0f, 0f, side * 0.685f));
        }
    }

    public void _build_gatehouse_bridge(Node3D root, StaticBody3D colliders, string bridge_name, Vector2 center_off, float rot_y, float bridge_base_y)
    {
        Node3D bridge = new Node3D();
        bridge.Name = bridge_name;
        bridge.Position = new Vector3((VILLAGE_CENTER.X + center_off.X), bridge_base_y, (VILLAGE_CENTER.Z + center_off.Y));
        bridge.Rotation = new Vector3(0.0f, rot_y, 0.0f);
        root.AddChild(bridge);
        Basis b_basis = new Basis(Vector3.Up, rot_y);
        // This kit floor and the towers use the same untinted uneven brick.
        // Keep the animated road material and its UVs untouched.
        Material bridge_stone_mat = _get_mesh("Floor_UnevenBrick.gltf")?.SurfaceGetMaterial(0) ?? _mat_cobble;
        Vector3 gallery_size = (new Vector3(5.3f, 2.35f, 3.6f) * V_SCALE);
        Vector3 gallery_pos = new Vector3(0.0f, ((3.25f * V_SCALE) + (gallery_size.Y * 0.5f)), 0.0f);
        MapGateMasonry(_add_box_visual(bridge, "BridgeGallery", gallery_pos, gallery_size, bridge_stone_mat));
        _add_box_collider(colliders, new Transform3D(b_basis, (bridge.Position + (b_basis * gallery_pos))), gallery_size);
        StandardMaterial3D plaster_mat = _make_matte_mat(new Color(0.76f, 0.72f, 0.64f), 0.90f);
        foreach (Variant sz in new GArray { (-1.82f * V_SCALE), (1.82f * V_SCALE) })
        {
            _add_box_visual(bridge, "BridgeFrieze", new Vector3(0.0f, (4.95f * V_SCALE), VFloat(sz)), (new Vector3(5.2f, 0.85f, 0.08f) * V_SCALE), plaster_mat);
            _add_box_visual(bridge, "BridgeTrim", new Vector3(0.0f, (3.32f * V_SCALE), VFloat(sz)), (new Vector3(5.35f, 0.24f, 0.22f) * V_SCALE), _mat_wood_trim);
            _add_box_visual(bridge, "BridgeCornice", new Vector3(0.0f, (5.52f * V_SCALE), VFloat(sz)), (new Vector3(5.40f, 0.22f, 0.28f) * V_SCALE), _mat_wood_trim);
            FrameGateFrieze(bridge, VFloat(sz));
        }
        foreach (Variant sx in new GArray { (-2.15f * V_SCALE), (2.15f * V_SCALE) })
        {
            _add_box_visual(bridge, "ArchCorbel", new Vector3(VFloat(sx), (3.05f * V_SCALE), 0.0f), (new Vector3(0.85f, 0.55f, 3.5f) * V_SCALE), _mat_stone_foundation);
        }
        foreach (Variant mx in new GArray { -1.8f, -0.6f, 0.6f, 1.8f })
        {
            foreach (Variant sz in new GArray { -1.62f, 1.62f })
            {
                _add_box_visual(bridge, "Merlon", new Vector3((VFloat(mx) * V_SCALE), (5.82f * V_SCALE), (VFloat(sz) * V_SCALE)), (new Vector3(0.65f, 0.55f, 0.36f) * V_SCALE), _mat_stone_foundation);
            }
        }
        foreach (Variant arch_pair in new GArray { new GArray { (1.62f * V_SCALE), 0.0f }, new GArray { (-1.62f * V_SCALE), PI } })
        {
            _spawn_part(bridge, "Wall_Arch.gltf", new Vector3(0.0f, 0.02f, VFloat(VArr(arch_pair)[0])), VFloat(VArr(arch_pair)[1]), Vector3.Inf, new Vector3(2.45f, 1.12f, 2.2f));
        }
        foreach (Variant sx in new GArray { (-2.05f * V_SCALE), (2.05f * V_SCALE) })
        {
            _spawn_wall_sconce(bridge, new Vector3(VFloat(sx), (2.65f * V_SCALE), (1.88f * V_SCALE)), 0.0f, false);
            _spawn_wall_sconce(bridge, new Vector3(VFloat(sx), (2.65f * V_SCALE), (-1.88f * V_SCALE)), PI, false);
        }
        OmniLight3D gate_light = new OmniLight3D();
        gate_light.Position = new Vector3(0.0f, (3.1f * V_SCALE), 0.0f);
        gate_light.LightColor = new Color(1.0f, 0.76f, 0.40f);
        gate_light.LightEnergy = 1.45f;
        gate_light.OmniRange = (14.0f * V_SCALE);
        gate_light.ShadowEnabled = false;
        gate_light.DistanceFadeEnabled = true;
        gate_light.DistanceFadeBegin = 110.0f;
        gate_light.DistanceFadeLength = 35.0f;
        bridge.AddChild(gate_light);
        _register_night_light(gate_light, 1.45f);
        _spawn_tinted_part(bridge, "Roof_RoundTiles_4x6.gltf", "slate", new Vector3(0.0f, (5.55f * V_SCALE), 0.0f), (PI * 0.5f));
    }

    public float _build_house(Node3D root, StaticBody3D colliders, Node3D terrain, GDict spec)
    {
        string hname = VStr(spec["name"]);
        Vector2 raw_off = VVec2(spec["offset"]);
        Vector2 off = (DBool(spec, "unscaled_offset", false) ? raw_off : (raw_off * V_SCALE));
        int w = VInt(spec["w"]);
        int d = VInt(spec["d"]);
        float ws = ((float)(w) * V_SCALE);
        float ds = ((float)(d) * V_SCALE);
        int stories = VInt(spec["stories"]);
        string style = VStr(spec["style"]);
        string roof_palette = str(DStr(spec, "roof", "terracotta"));
        float yaw = VFloat(spec["yaw"]);
        bool is_tower = VBool(spec["is_tower"]);
        bool open_door = VBool(spec["open_door"]);
        bool civic = VBool(spec["civic"]);
        Node3D house = new Node3D();
        house.Name = hname;
        _occluder_target_name = hname;
        float wx = (VILLAGE_CENTER.X + off.X);
        float wz = (VILLAGE_CENTER.Z + off.Y);
        Vector2 mm = _sample_patch_minmax(terrain, wx, wz, ((ws * 0.5f) + (0.5f * V_SCALE)), ((ds * 0.5f) + (1.0f * V_SCALE)), yaw);
        float min_h = mm.X;
        float max_h = mm.Y;
        float floor_y = (max_h + 0.14f);
        float found_bot = (min_h - 1.5f);
        float found_h = (floor_y - found_bot);
        house.Position = new Vector3(wx, 0.0f, wz);
        house.Rotation = new Vector3(0.0f, yaw, 0.0f);
        root.AddChild(house);
        Basis house_basis = new Basis(Vector3.Up, yaw);
        Vector3 house_origin = new Vector3(wx, 0.0f, wz);
        Vector3 found_pos = new Vector3(0.0f, (found_bot + (found_h * 0.5f)), 0.0f);
        Vector3 found_size = new Vector3((ws + (0.22f * V_SCALE)), found_h, (ds + (0.22f * V_SCALE)));
        _add_box_visual(house, "Foundation", found_pos, found_size, _mat_stone_foundation);
        _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * found_pos))), new Vector3((ws + (0.16f * V_SCALE)), maxf((found_h - 0.04f), 0.2f), (ds + (0.16f * V_SCALE))));
        int nx = (w / 2);
        int nz = (d / 2);
        float hw = (ws * 0.5f);
        float hd = (ds * 0.5f);
        int door_idx = (nx / 2);
        if (!(is_tower))
        {
            float door_local_x_p = ((-hw + (CELL * 0.5f)) + ((float)(door_idx) * CELL));
            Vector3 apron_front = (house_origin + (house_basis * new Vector3(door_local_x_p, 0.0f, (hd + (1.1f * V_SCALE)))));
            Vector3 apron_far = (house_origin + (house_basis * new Vector3(door_local_x_p, 0.0f, (hd + (1.9f * V_SCALE)))));
            float apron_min_h = minf(_sample_h(terrain, apron_front.X, apron_front.Z), _sample_h(terrain, apron_far.X, apron_far.Z));
            float step_bot = minf((apron_min_h - 1.0f), found_bot);
            float sub_top = (floor_y - (0.78f * V_SCALE));
            float sub_h = maxf((sub_top - step_bot), 0.35f);
            Vector3 sub_pos = new Vector3(door_local_x_p, (step_bot + (sub_h * 0.5f)), (hd + (0.95f * V_SCALE)));
            Vector3 sub_size = new Vector3((1.82f * V_SCALE), sub_h, (1.80f * V_SCALE));
            _add_box_visual(house, "PorchSubBase", sub_pos, sub_size, _mat_stone_foundation);
            _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * new Vector3(door_local_x_p, ((((floor_y - 0.16f) + step_bot)) * 0.5f), (hd + (0.65f * V_SCALE)))))), new Vector3((1.90f * V_SCALE), maxf(((floor_y - 0.16f) - step_bot), 0.4f), (1.35f * V_SCALE)));
            _spawn_part(house, "Stairs_Exterior_Straight.gltf", new Vector3(door_local_x_p, (floor_y - (0.82f * V_SCALE)), (hd + (0.96f * V_SCALE))), 0.0f, Vector3.Inf, new Vector3(1.02f, 0.98f, 0.94f));
        }
        float door_local_x = ((-hw + (CELL * 0.5f)) + ((float)(door_idx) * CELL));
        bool use_wood_grid = ((hname == "GranaryBarn"));
        string floor0_rel = (civic ? "Floor_RedBrick.gltf" : "Floor_UnevenBrick.gltf");
        for (int s = 0; s < stories; s++)
        {
            float sy = (floor_y + ((float)(s) * STORY_H));
            string story_style = ((((style == "brick") || (((stories >= 2) && (s == 0))))) ? "brick" : "plaster");
            string wall_prefix = ((story_style == "brick") ? "Wall_UnevenBrick_" : "Wall_Plaster_");
            string tile_rel = ((s == 0) ? floor0_rel : "Floor_WoodLight.gltf");
            float tile_y = ((s == 0) ? (sy + 0.01f) : sy);
            for (int ix = 0; ix < nx; ix++)
            {
                float fx = ((-hw + (CELL * 0.5f)) + ((float)(ix) * CELL));
                for (int iz = 0; iz < nz; iz++)
                {
                    float fz = ((-hd + (CELL * 0.5f)) + ((float)(iz) * CELL));
                    _spawn_part(house, tile_rel, new Vector3(fx, tile_y, fz));
                }
            }
            for (int ix = 0; ix < nx; ix++)
            {
                float bx = ((-hw + (CELL * 0.5f)) + ((float)(ix) * CELL));
                Vector3 fpos = new Vector3(bx, sy, hd);
                if (((s == 0) && (ix == door_idx)))
                {
                    _spawn_part(house, (wall_prefix + "Door_Round.gltf"), fpos, 0.0f);
                    string frame_rel = ((story_style == "brick") ? "DoorFrame_Round_Brick.gltf" : "DoorFrame_Round_WoodDark.gltf");
                    _spawn_part(house, frame_rel, fpos, 0.0f);
                    Node3D door_pivot = new Node3D();
                    door_pivot.Name = "DoorPivot";
                    door_pivot.Position = (fpos + new Vector3((-0.514f * V_SCALE), 0.0f, 0.0f));
                    door_pivot.Rotation = new Vector3(0.0f, (open_door ? 1.65f : 0.0f), 0.0f);
                    house.AddChild(door_pivot);
                    string door_rel = (civic ? "Door_2_Round.gltf" : (((story_style == "brick") ? "Door_4_Round.gltf" : "Door_1_Round.gltf")));
                    _spawn_part(door_pivot, door_rel, Vector3.Zero, 0.0f);
                }
                else
                {
                    if ((s == 0))
                    {
                        _spawn_part(house, "Wall_BottomCover.gltf", fpos, 0.0f);
                    }
                    bool want_win = (((!(is_tower) && ((((((ix + s)) % 2) == 0) || (((nx == 3) && (ix == 1))))))) || (((is_tower && (s >= 1)) && (ix == 0))));
                    if (want_win)
                    {
                        bool allow_shutters = (((nx >= 3)) && ((((absf(bx) + (1.25f * V_SCALE))) <= (hw - (0.15f * V_SCALE)))));
                        _spawn_window_bay(house, wall_prefix, fpos, 0.0f, allow_shutters, false, is_tower, (s < 2));
                    }
                    else
                    {
                        string solid_rel = ((((story_style == "plaster") && use_wood_grid)) ? "Wall_Plaster_WoodGrid.gltf" : (wall_prefix + "Straight.gltf"));
                        _spawn_part(house, solid_rel, fpos, 0.0f);
                        if (((is_tower && (s == 0)) && (ix == 1)))
                        {
                            _spawn_part(house, "Prop_Vine2.gltf", new Vector3(bx, (sy + (2.45f * V_SCALE)), (hd + (0.06f * V_SCALE))), 0.0f);
                        }
                    }
                }
                if ((((s == 1) && !(is_tower)) && (((w < 6) || (ix != door_idx)))))
                {
                    _spawn_part(house, "Prop_ExteriorBorder_Straight1.gltf", fpos, 0.0f);
                }
            }
            for (int ix = 0; ix < nx; ix++)
            {
                float bx = ((-hw + (CELL * 0.5f)) + ((float)(ix) * CELL));
                Vector3 bpos = new Vector3(bx, sy, -hd);
                if ((s == 0))
                {
                    _spawn_part(house, "Wall_BottomCover.gltf", bpos, PI);
                }
                bool want_back_win = ((((!(is_tower) && (nx >= 3)) && (((ix == 1) || (((nx == 5) && (ix == 3))))))) || (((is_tower && (s >= 1)) && (ix == 1))));
                if (want_back_win)
                {
                    bool allow_shutters = (((nx >= 3)) && ((((absf(bx) + (1.25f * V_SCALE))) <= (hw - (0.15f * V_SCALE)))));
                    bool closed_sh = ((!(civic) && ((((ix + s)) % 2) == 1)));
                    _spawn_window_bay(house, wall_prefix, bpos, PI, allow_shutters, closed_sh, is_tower, (s < 2));
                }
                else
                {
                    string solid_back = ((((story_style == "plaster") && use_wood_grid)) ? "Wall_Plaster_WoodGrid.gltf" : (wall_prefix + "Straight.gltf"));
                    _spawn_part(house, solid_back, bpos, PI);
                    if ((((story_style == "brick") && (s == 0)) && (ix == 0)))
                    {
                        _spawn_part(house, "Prop_Vine1.gltf", new Vector3(bx, (sy + (2.42f * V_SCALE)), (-hd - (0.06f * V_SCALE))), PI);
                    }
                }
                if (((s == 1) && !(is_tower)))
                {
                    _spawn_part(house, "Prop_ExteriorBorder_Straight1.gltf", bpos, PI);
                }
            }
            for (int iz = 0; iz < nz; iz++)
            {
                float bz = ((-hd + (CELL * 0.5f)) + ((float)(iz) * CELL));
                bool allow_side_win = ((((!(is_tower) && (nz >= 3)) && ((((((nz == 3) && (iz == 1))) || (((nz == 4) && (iz == 1)))) || (((nz == 5) && (((iz == 1) || (iz == 3))))))))) || (((is_tower && (s >= 1)) && (iz == 0))));
                bool allow_side_shutters = (((nz >= 3)) && ((((absf(bz) + (1.25f * V_SCALE))) <= (hd - (0.15f * V_SCALE)))));
                string solid_side = ((((story_style == "plaster") && use_wood_grid)) ? "Wall_Plaster_WoodGrid.gltf" : (wall_prefix + "Straight.gltf"));
                Vector3 rpos = new Vector3(hw, sy, bz);
                if (allow_side_win)
                {
                    _spawn_window_bay(house, wall_prefix, rpos, (PI * 0.5f), allow_side_shutters, (!(civic) && ((iz % 2) == 0)), is_tower, (s < 2));
                }
                else
                {
                    _spawn_part(house, solid_side, rpos, (PI * 0.5f));
                    if (((((s == 0) && (story_style == "brick")) && (iz == (nz - 1))) && ((civic || is_tower))))
                    {
                        _spawn_part(house, "Prop_Vine4.gltf", new Vector3((hw + (0.06f * V_SCALE)), (sy + (2.35f * V_SCALE)), bz), (PI * 0.5f));
                    }
                }
                Vector3 lpos = new Vector3(-hw, sy, bz);
                if (allow_side_win)
                {
                    _spawn_window_bay(house, wall_prefix, lpos, (-PI * 0.5f), allow_side_shutters, false, is_tower, (s < 2));
                }
                else
                {
                    _spawn_part(house, solid_side, lpos, (-PI * 0.5f));
                }
                if (((s == 1) && !(is_tower)))
                {
                    _spawn_part(house, "Prop_ExteriorBorder_Straight1.gltf", rpos, (PI * 0.5f));
                    _spawn_part(house, "Prop_ExteriorBorder_Straight1.gltf", lpos, (-PI * 0.5f));
                }
            }
            if ((story_style == "brick"))
            {
                _spawn_part(house, "Corner_Exterior_Brick.gltf", new Vector3(-hw, sy, -hd), (PI * 0.5f));
                _spawn_part(house, "Corner_Exterior_Brick.gltf", new Vector3(hw, sy, -hd), 0.0f);
                _spawn_part(house, "Corner_Exterior_Brick.gltf", new Vector3(hw, sy, hd), (-PI * 0.5f));
                _spawn_part(house, "Corner_Exterior_Brick.gltf", new Vector3(-hw, sy, hd), PI);
            }
            else
            {
                _spawn_part(house, "Corner_Exterior_Wood.gltf", new Vector3(-hw, sy, -hd), 0.0f);
                _spawn_part(house, "Corner_Exterior_Wood.gltf", new Vector3(hw, sy, -hd), 0.0f);
                _spawn_part(house, "Corner_Exterior_Wood.gltf", new Vector3(hw, sy, hd), 0.0f);
                _spawn_part(house, "Corner_Exterior_Wood.gltf", new Vector3(-hw, sy, hd), 0.0f);
            }
            if (((s == (stories - 1)) && !(is_tower)))
            {
                foreach (Variant cx in new GArray { (-hw + (0.28f * V_SCALE)), (hw - (0.28f * V_SCALE)) })
                {
                    _spawn_part(house, "Prop_Support.gltf", new Vector3(VFloat(cx), sy, hd), 0.0f, Vector3.Inf, new Vector3(0.85f, 1.0f, 0.52f));
                    _spawn_part(house, "Prop_Support.gltf", new Vector3(VFloat(cx), sy, -hd), PI, Vector3.Inf, new Vector3(0.85f, 1.0f, 0.52f));
                }
            }
        }
        if (!(is_tower))
        {
            _spawn_wall_sconce(house, new Vector3((door_local_x - (0.78f * V_SCALE)), (floor_y + (2.08f * V_SCALE)), (hd + (0.14f * V_SCALE))), 0.0f, false);
            _spawn_wall_sconce(house, new Vector3((door_local_x + (0.78f * V_SCALE)), (floor_y + (2.08f * V_SCALE)), (hd + (0.14f * V_SCALE))), 0.0f, false);
        }
        if ((((stories >= 2) && !(is_tower)) && (w >= 6)))
        {
            float bal_y = (floor_y + STORY_H);
            string bal_rel = (civic ? "Balcony_Cross_Straight.gltf" : "Balcony_Simple_Straight.gltf");
            _spawn_part(house, bal_rel, new Vector3(door_local_x, bal_y, hd), 0.0f);
            _spawn_part(house, bal_rel, new Vector3(door_local_x, bal_y, (hd + (0.50f * V_SCALE))), (PI * 0.5f), Vector3.Inf, new Vector3(0.50f, 1.0f, 1.0f));
            _spawn_part(house, bal_rel, new Vector3(door_local_x, bal_y, (hd + (0.50f * V_SCALE))), (-PI * 0.5f), Vector3.Inf, new Vector3(0.50f, 1.0f, 1.0f));
            _spawn_part(house, "Floor_WoodLight.gltf", new Vector3(door_local_x, bal_y, (hd + (0.50f * V_SCALE))), 0.0f, Vector3.Inf, new Vector3(1.0f, 1.0f, 0.56f));
            _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * new Vector3(door_local_x, (bal_y - (0.04f * V_SCALE)), (hd + (0.50f * V_SCALE)))))), (new Vector3(2.05f, 0.18f, 1.06f) * V_SCALE));
            foreach (Variant bx_side in new GArray { (-0.88f * V_SCALE), (0.88f * V_SCALE) })
            {
                _spawn_part(house, "Prop_Support.gltf", new Vector3((door_local_x + VFloat(bx_side)), floor_y, hd), 0.0f, Vector3.Inf, new Vector3(1.0f, 1.0f, 0.52f));
            }
        }
        float top_y = (floor_y + ((float)(stories) * STORY_H));
        for (int ix = 0; ix < nx; ix++)
        {
            float fx = ((-hw + (CELL * 0.5f)) + ((float)(ix) * CELL));
            for (int iz = 0; iz < nz; iz++)
            {
                float fz = ((-hd + (CELL * 0.5f)) + ((float)(iz) * CELL));
                _spawn_part(house, "Floor_WoodLight.gltf", new Vector3(fx, top_y, fz));
            }
        }
        if (is_tower)
        {
            _spawn_tinted_part(house, "Roof_Tower_RoundTiles.gltf", roof_palette, new Vector3(0.0f, top_y, 0.0f), 0.0f);
        }
        else
        {
            string roof_file = FormatArgs("Roof_RoundTiles_%dx%d.gltf", w, d);
            _spawn_tinted_part(house, roof_file, roof_palette, new Vector3(0.0f, top_y, 0.0f), 0.0f);
            string front_gable = Format("Roof_Front_Brick%d.gltf", w);
            _spawn_part(house, front_gable, new Vector3(0.0f, top_y, hd), 0.0f);
            _spawn_part(house, front_gable, new Vector3(0.0f, top_y, -hd), PI);
            if ((((w >= 6) && (d >= 6)) && (stories >= 2)))
            {
                float dormer_x = ((((w >= 8) ? 1.15f : 0.55f)) * V_SCALE);
                float dormer_y = (top_y + ((((w >= 8) ? 1.72f : 1.12f)) * V_SCALE));
                _spawn_tinted_part(house, "Roof_Dormer_RoundTile.gltf", roof_palette, new Vector3(dormer_x, dormer_y, ((((d >= 8) ? -1.0f : 0.0f)) * V_SCALE)), 0.0f);
                if ((d >= 8))
                {
                    _spawn_tinted_part(house, "Roof_Dormer_RoundTile.gltf", roof_palette, new Vector3(-dormer_x, dormer_y, (1.0f * V_SCALE)), PI);
                }
            }
            else if ((w >= 6))
            {
                _spawn_part(house, "Window_Roof_Wide.gltf", new Vector3((1.35f * V_SCALE), (top_y + (0.45f * V_SCALE)), 0.0f), (PI * 0.5f));
            }
            string chim_file = (((w >= 8)) ? "Prop_Chimney2.gltf" : "Prop_Chimney.gltf");
            float chim_x = (hw - ((((w >= 8) ? 1.25f : 0.75f)) * V_SCALE));
            float chim_y = (top_y + ((((w >= 8) ? 2.05f : (((w == 6) ? 1.55f : 1.05f)))) * V_SCALE));
            _spawn_part(house, chim_file, new Vector3(chim_x, chim_y, (-hd + (1.15f * V_SCALE))), 0.0f);
            string bname = str(DStr(spec, "name", ""));
            if (new GArray { "GoldenSlimeInn", "Bakery", "Blacksmith", "BreweryHall", "PotteryCottage", "InnKitchenWing", "MarketHall" }.Contains(bname))
            {
                GpuParticles3D smoke = new GpuParticles3D();
                smoke.Name = "ChimneySmoke";
                smoke.Position = new Vector3(chim_x, (chim_y + (1.45f * V_SCALE)), (-hd + (1.15f * V_SCALE)));
                smoke.Amount = 7;
                smoke.Lifetime = 3.8f;
                smoke.Preprocess = 2.5f;
                smoke.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                smoke.VisibilityRangeEnd = 145.0f;
                smoke.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
                smoke.ProcessMaterial = _smoke_pmat;
                smoke.DrawPass1 = _smoke_mesh;
                house.AddChild(smoke);
            }
        }
        if (spec.ContainsKey("wing"))
        {
            _build_attached_wing(house, colliders, terrain, house_origin, house_basis, floor_y, roof_palette, VDict(spec["wing"]));
        }
        float wall_h = ((float)(stories) * STORY_H);
        float wall_cy = (floor_y + (wall_h * 0.5f));
        float wall_thick = (0.38f * V_SCALE);
        Vector3 slab_pos = new Vector3(0.0f, (floor_y - (0.08f * V_SCALE)), 0.0f);
        _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * slab_pos))), new Vector3(ws, (0.16f * V_SCALE), ds));
        Vector3 back_c = new Vector3(0.0f, wall_cy, (-hd - (0.08f * V_SCALE)));
        _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * back_c))), new Vector3((ws + (0.3f * V_SCALE)), wall_h, wall_thick));
        Vector3 left_c = new Vector3((-hw - (0.08f * V_SCALE)), wall_cy, 0.0f);
        _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * left_c))), new Vector3(wall_thick, wall_h, (ds + (0.3f * V_SCALE))));
        Vector3 right_c = new Vector3((hw + (0.08f * V_SCALE)), wall_cy, 0.0f);
        _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * right_c))), new Vector3(wall_thick, wall_h, (ds + (0.3f * V_SCALE))));
        float door_left_edge = (door_local_x - (0.70f * V_SCALE));
        float door_right_edge = (door_local_x + (0.70f * V_SCALE));
        float front_left_w = (door_left_edge - ((-hw - (0.15f * V_SCALE))));
        if ((front_left_w > 0.05f))
        {
            Vector3 fl_pos = new Vector3(((-hw - (0.15f * V_SCALE)) + (front_left_w * 0.5f)), wall_cy, (hd + (0.08f * V_SCALE)));
            _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * fl_pos))), new Vector3(front_left_w, wall_h, wall_thick));
        }
        float front_right_w = (((hw + (0.15f * V_SCALE))) - door_right_edge);
        if ((front_right_w > 0.05f))
        {
            Vector3 fr_pos = new Vector3((door_right_edge + (front_right_w * 0.5f)), wall_cy, (hd + (0.08f * V_SCALE)));
            _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * fr_pos))), new Vector3(front_right_w, wall_h, wall_thick));
        }
        float door_clear_h = (2.40f * V_SCALE);
        if ((wall_h > (door_clear_h + 0.1f)))
        {
            float hdr_h = (wall_h - door_clear_h);
            Vector3 hdr_pos = new Vector3(door_local_x, ((floor_y + door_clear_h) + (hdr_h * 0.5f)), (hd + (0.08f * V_SCALE)));
            _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * hdr_pos))), new Vector3((1.40f * V_SCALE), hdr_h, wall_thick));
        }
        if (!(open_door))
        {
            Vector3 closed_pos = new Vector3(door_local_x, (floor_y + (door_clear_h * 0.5f)), hd);
            _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * closed_pos))), new Vector3((1.36f * V_SCALE), door_clear_h, (0.24f * V_SCALE)));
        }
        float roof_cap_h = (((!(is_tower) ? 2.6f : 3.8f)) * V_SCALE);
        Vector3 roof_cap_pos = new Vector3(0.0f, ((top_y + (roof_cap_h * 0.5f)) - (0.1f * V_SCALE)), 0.0f);
        _add_box_collider(colliders, new Transform3D(house_basis, (house_origin + (house_basis * roof_cap_pos))), new Vector3((ws + (0.6f * V_SCALE)), roof_cap_h, (ds + (0.6f * V_SCALE))));
        _occluder_target_name = "";
        return floor_y;
    }

    public void _build_attached_wing(Node3D house, StaticBody3D colliders, Node3D terrain, Vector3 house_origin, Basis house_basis, float floor_y, string roof_palette, GDict wing)
    {
        Vector2 loff = (VVec2(wing["local_off"]) * V_SCALE);
        int w = (int)(DInt(wing, "w", 4));
        int d = (int)(DInt(wing, "d", 4));
        float ws = ((float)(w) * V_SCALE);
        float ds = ((float)(d) * V_SCALE);
        string w_style = str(DStr(wing, "style", "brick"));
        int stories = (int)(DInt(wing, "stories", 1));
        float hw = (ws * 0.5f);
        float hd = (ds * 0.5f);
        Node3D w_root = new Node3D();
        w_root.Name = "AttachedWing";
        w_root.Position = new Vector3(loff.X, 0.0f, loff.Y);
        house.AddChild(w_root);
        Vector3 wing_world = (house_origin + (house_basis * new Vector3(loff.X, 0.0f, loff.Y)));
        Vector2 wing_mm = _sample_patch_minmax(terrain, wing_world.X, wing_world.Z, (hw + (0.3f * V_SCALE)), (hd + (0.3f * V_SCALE)), 0.0f);
        float wing_bot = (wing_mm.X - 1.5f);
        float wing_fh = (floor_y - wing_bot);
        Vector3 found_pos = new Vector3(0.0f, (wing_bot + (wing_fh * 0.5f)), 0.0f);
        _add_box_visual(w_root, "WingFoundation", found_pos, new Vector3((ws + (0.16f * V_SCALE)), wing_fh, (ds + (0.16f * V_SCALE))), _mat_stone_foundation);
        _add_box_collider(colliders, new Transform3D(house_basis, (wing_world + (house_basis * new Vector3(0.0f, (floor_y + (((float)(stories) * STORY_H) * 0.5f)), 0.0f)))), new Vector3((ws + (0.25f * V_SCALE)), (((float)(stories) * STORY_H) + wing_fh), (ds + (0.25f * V_SCALE))));
        int nx = (w / 2);
        int nz = (d / 2);
        for (int s = 0; s < stories; s++)
        {
            float sy = (floor_y + ((float)(s) * STORY_H));
            string st_style = ((((w_style == "brick") || (((stories >= 2) && (s == 0))))) ? "brick" : "plaster");
            string wprefix = ((st_style == "brick") ? "Wall_UnevenBrick_" : "Wall_Plaster_");
            string solid_rel = (wprefix + "Straight.gltf");
            for (int ix = 0; ix < nx; ix++)
            {
                float bx = ((-hw + (CELL * 0.5f)) + ((float)(ix) * CELL));
                Vector3 bpos = new Vector3(bx, sy, -hd);
                if ((s == 0))
                {
                    _spawn_part(w_root, "Wall_BottomCover.gltf", bpos, PI);
                }
                if ((ix == 0))
                {
                    _spawn_window_bay(w_root, wprefix, bpos, PI, false, false, true, (s < 2));
                }
                else
                {
                    _spawn_part(w_root, solid_rel, bpos, PI);
                }
            }
            for (int iz = 0; iz < nz; iz++)
            {
                float bz = ((-hd + (CELL * 0.5f)) + ((float)(iz) * CELL));
                _spawn_part(w_root, solid_rel, new Vector3(hw, sy, bz), (PI * 0.5f));
                _spawn_part(w_root, solid_rel, new Vector3(-hw, sy, bz), (-PI * 0.5f));
            }
            if ((st_style == "brick"))
            {
                _spawn_part(w_root, "Corner_Exterior_Brick.gltf", new Vector3(-hw, sy, -hd), (PI * 0.5f));
                _spawn_part(w_root, "Corner_Exterior_Brick.gltf", new Vector3(hw, sy, -hd), 0.0f);
                _spawn_part(w_root, "Corner_Exterior_Brick.gltf", new Vector3(hw, sy, hd), (-PI * 0.5f));
                _spawn_part(w_root, "Corner_Exterior_Brick.gltf", new Vector3(-hw, sy, hd), PI);
            }
            else
            {
                _spawn_part(w_root, "Corner_Exterior_Wood.gltf", new Vector3(-hw, sy, -hd), 0.0f);
                _spawn_part(w_root, "Corner_Exterior_Wood.gltf", new Vector3(hw, sy, -hd), 0.0f);
                _spawn_part(w_root, "Corner_Exterior_Wood.gltf", new Vector3(hw, sy, hd), 0.0f);
                _spawn_part(w_root, "Corner_Exterior_Wood.gltf", new Vector3(-hw, sy, hd), 0.0f);
            }
        }
        float top_y = (floor_y + ((float)(stories) * STORY_H));
        _spawn_tinted_part(w_root, "Roof_RoundTiles_4x4.gltf", roof_palette, new Vector3(0.0f, top_y, 0.0f), (PI * 0.5f));
        _spawn_part(w_root, "Roof_Front_Brick4.gltf", new Vector3(-hw, top_y, 0.0f), (-PI * 0.5f));
        _spawn_part(w_root, "Roof_Front_Brick4.gltf", new Vector3(hw, top_y, 0.0f), (PI * 0.5f));
        _spawn_part(w_root, "Prop_Chimney.gltf", new Vector3((-hw + (0.85f * V_SCALE)), (top_y + (1.05f * V_SCALE)), 0.0f), 0.0f);
    }

    public void _spawn_wall_sconce(Node3D parent, Vector3 pos, float rot_y, bool add_light = false)
    {
        Node3D sconce = new Node3D();
        sconce.Name = "WallSconce";
        sconce.Position = pos;
        sconce.Rotation = new Vector3(0.0f, rot_y, 0.0f);
        parent.AddChild(sconce);
        _add_box_visual(sconce, "SconceBackplate", (new Vector3(0.0f, 0.0f, -0.04f) * V_SCALE), (new Vector3(0.14f, 0.32f, 0.06f) * V_SCALE), _mat_iron).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _add_box_visual(sconce, "SconceArm", (new Vector3(0.0f, 0.06f, 0.12f) * V_SCALE), (new Vector3(0.07f, 0.07f, 0.30f) * V_SCALE), _mat_iron).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        MeshInstance3D glow = _add_box_visual(sconce, "SconceGlow", (new Vector3(0.0f, -0.10f, 0.22f) * V_SCALE), (new Vector3(0.18f, 0.26f, 0.18f) * V_SCALE), _mat_lantern_glow);
        glow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _add_box_visual(sconce, "SconceCap", (new Vector3(0.0f, 0.06f, 0.22f) * V_SCALE), (new Vector3(0.24f, 0.08f, 0.24f) * V_SCALE), _mat_iron).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        if (add_light)
        {
            OmniLight3D light = new OmniLight3D();
            light.Position = (new Vector3(0.0f, -0.12f, 0.34f) * V_SCALE);
            light.LightColor = new Color(1.0f, 0.78f, 0.42f);
            light.LightEnergy = 1.25f;
            light.OmniRange = (10.5f * V_SCALE);
            light.ShadowEnabled = false;
            light.DistanceFadeEnabled = true;
            light.DistanceFadeBegin = 95.0f;
            light.DistanceFadeLength = 30.0f;
            sconce.AddChild(light);
            _register_night_light(light, 1.25f);
        }
    }

    public void _spawn_window_bay(Node3D house, string wall_prefix, Vector3 pos, float rot_y, bool add_shutters, bool closed_shutters = false, bool thin_bay = false, bool add_glow = true)
    {
        if (thin_bay)
        {
            _spawn_part(house, (wall_prefix + "Window_Thin_Round.gltf"), pos, rot_y);
            _spawn_part(house, "Window_Thin_Round1.gltf", pos, rot_y);
            if (add_shutters)
            {
                _spawn_part(house, "WindowShutters_Thin_Round_Open.gltf", pos, rot_y);
            }
        }
        else
        {
            _spawn_part(house, (wall_prefix + "Window_Wide_Round.gltf"), pos, rot_y);
            _spawn_part(house, "Window_Wide_Round1.gltf", pos, rot_y);
            if (add_shutters)
            {
                string shut_rel = (closed_shutters ? "WindowShutters_Wide_Round_Closed.gltf" : "WindowShutters_Wide_Round_Open.gltf");
                _spawn_part(house, shut_rel, pos, rot_y);
            }
        }
        if (add_glow)
        {
            Vector3 glow_pos = (pos + (new Basis(Vector3.Up, rot_y) * new Vector3(0.0f, (1.48f * V_SCALE), (-0.12f * V_SCALE))));
            Vector3 glow_size = new Vector3((((thin_bay ? 0.56f : 1.02f)) * V_SCALE), (1.08f * V_SCALE), (0.04f * V_SCALE));
            MeshInstance3D gw = _add_box_visual(house, "WindowGlow", glow_pos, glow_size, _mat_window_glow, new Vector3(0.0f, rot_y, 0.0f));
            gw.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    public void _build_well(Node3D root, StaticBody3D colliders, Node3D terrain, float plaza_top_y)
    {
        Node3D well = new Node3D();
        well.Name = "VillageWell";
        float wx = VILLAGE_CENTER.X;
        float wz = VILLAGE_CENTER.Z;
        float ground_y = maxf(_sample_h(terrain, wx, wz), plaza_top_y);
        well.Position = new Vector3(wx, ground_y, wz);
        root.AddChild(well);
        MeshInstance3D rim = new MeshInstance3D();
        CylinderMesh rim_mesh = new CylinderMesh();
        rim_mesh.TopRadius = (1.24f * V_SCALE);
        rim_mesh.BottomRadius = (1.32f * V_SCALE);
        rim_mesh.Height = (1.00f * V_SCALE);
        rim_mesh.RadialSegments = 16;
        rim.Mesh = rim_mesh;
        rim.MaterialOverride = _mat_stone_foundation;
        rim.Position = new Vector3(0.0f, (0.34f * V_SCALE), 0.0f);
        well.AddChild(rim);
        MeshInstance3D water = new MeshInstance3D();
        CylinderMesh water_mesh = new CylinderMesh();
        water_mesh.TopRadius = (0.96f * V_SCALE);
        water_mesh.BottomRadius = (0.96f * V_SCALE);
        water_mesh.Height = (0.12f * V_SCALE);
        water_mesh.RadialSegments = 16;
        water.Mesh = water_mesh;
        water.MaterialOverride = _mat_well_water;
        water.Position = new Vector3(0.0f, (0.72f * V_SCALE), 0.0f);
        well.AddChild(water);
        foreach (Variant edge_rot in new GArray { 0.0f, (PI * 0.5f), PI, (-PI * 0.5f) })
        {
            Vector3 dir = new Vector3(sin(VFloat(edge_rot)), 0.0f, cos(VFloat(edge_rot)));
            _spawn_part(well, "Prop_ExteriorBorder_Straight1.gltf", ((dir * ((1.18f * V_SCALE))) + new Vector3(0.0f, (0.72f * V_SCALE), 0.0f)), VFloat(edge_rot), Vector3.Inf, new Vector3(1.10f, 1.25f, 0.55f));
        }
        foreach (Variant px in new GArray { (-1.14f * V_SCALE), (1.14f * V_SCALE) })
        {
            foreach (Variant pz in new GArray { (-1.14f * V_SCALE), (1.14f * V_SCALE) })
            {
                _add_box_visual(well, "WellPostBase", new Vector3(VFloat(px), (0.28f * V_SCALE), VFloat(pz)), (new Vector3(0.32f, 0.62f, 0.32f) * V_SCALE), _mat_stone_foundation);
                _add_box_visual(well, "WellPost", new Vector3(VFloat(px), (1.48f * V_SCALE), VFloat(pz)), (new Vector3(0.20f, 2.15f, 0.20f) * V_SCALE), _mat_wood_trim);
            }
        }
        _add_box_visual(well, "WellWinchBeam", new Vector3(0.0f, (1.72f * V_SCALE), 0.0f), (new Vector3(2.20f, 0.14f, 0.14f) * V_SCALE), _mat_wood_trim);
        _add_box_visual(well, "WellPulley", new Vector3(0.0f, (1.72f * V_SCALE), 0.0f), (new Vector3(0.72f, 0.28f, 0.28f) * V_SCALE), _mat_wood_dark);
        _add_box_visual(well, "WellRope", new Vector3(0.0f, (1.38f * V_SCALE), 0.0f), (new Vector3(0.05f, 0.62f, 0.05f) * V_SCALE), _get_color_mat("hemp", new Color(0.76f, 0.64f, 0.44f)));
        _add_box_visual(well, "WellBucket", new Vector3(0.0f, (1.08f * V_SCALE), 0.0f), (new Vector3(0.36f, 0.34f, 0.36f) * V_SCALE), _mat_wood_trim);
        _add_box_visual(well, "WellBucketBand", new Vector3(0.0f, (1.12f * V_SCALE), 0.0f), (new Vector3(0.38f, 0.07f, 0.38f) * V_SCALE), _mat_iron);
        _spawn_tinted_part(well, "Roof_Tower_RoundTiles.gltf", "slate", new Vector3(0.0f, (2.52f * V_SCALE), 0.0f), 0.0f, new Vector3(0.58f, 0.56f, 0.58f));
        foreach (Variant _it2 in new GArray { new Vector2(-1.42f, -1.42f), new Vector2(1.42f, -1.42f), new Vector2(-1.42f, 1.42f), new Vector2(1.42f, 1.42f) })
        {
            Vector2 corner_sign = VVec2(_it2);
            Vector2 cs_pos = (corner_sign * V_SCALE);
            _add_box_visual(well, "WellPlanterBox", new Vector3(cs_pos.X, (0.22f * V_SCALE), cs_pos.Y), (new Vector3(0.58f, 0.40f, 0.58f) * V_SCALE), _mat_wood_dark);
            _spawn_ext_prop(well, "res://assets/nature/Flower_4_Group.gltf", new Vector3(cs_pos.X, (0.42f * V_SCALE), cs_pos.Y), corner_sign.X, (Vector3.One * ((0.72f * V_SCALE))), false);
        }
        OmniLight3D well_light = new OmniLight3D();
        well_light.Position = new Vector3(0.0f, (2.25f * V_SCALE), 0.0f);
        well_light.LightColor = new Color(1.0f, 0.80f, 0.44f);
        well_light.LightEnergy = 1.45f;
        well_light.OmniRange = (12.0f * V_SCALE);
        well_light.ShadowEnabled = false;
        well_light.DistanceFadeEnabled = true;
        well_light.DistanceFadeBegin = 110.0f;
        well_light.DistanceFadeLength = 35.0f;
        well.AddChild(well_light);
        _register_night_light(well_light, 1.45f);
        _add_cylinder_collider(colliders, new Vector3(wx, (ground_y + (1.3f * V_SCALE)), wz), (1.38f * V_SCALE), (2.9f * V_SCALE));
    }

    public void _build_market_stalls(Node3D root, StaticBody3D colliders, Node3D terrain)
    {
        Node3D group = new Node3D();
        group.Name = "MarketStalls";
        root.AddChild(group);
        for (int i = 0; i < STALL_SPECS.Count; i++)
        {
            GDict spec = STALL_SPECS[i];
            Vector2 off = (VVec2(spec["offset"]) * V_SCALE);
            float yaw = VFloat(spec["yaw"]);
            Color canopy_col = VColor(spec["canopy"]);
            float wx = (VILLAGE_CENTER.X + off.X);
            float wz = (VILLAGE_CENTER.Z + off.Y);
            Vector2 mm = _sample_patch_minmax(terrain, wx, wz, (1.65f * V_SCALE), (0.95f * V_SCALE), yaw);
            float bot_y = (mm.X - 0.8f);
            float top_y = maxf(mm.Y + 0.07f, bot_y + 0.90f);
            float plinth_h = top_y - bot_y;
            Node3D stall = new Node3D();
            stall.Name = Format("MarketStall_%d", i);
            stall.Position = new Vector3(wx, 0.0f, wz);
            stall.Rotation = new Vector3(0.0f, yaw, 0.0f);
            group.AddChild(stall);
            Vector3 plinth_pos = new Vector3(0.0f, (bot_y + (plinth_h * 0.5f)), 0.0f);
            Vector3 plinth_size = new Vector3((3.2f * V_SCALE), plinth_h, (1.8f * V_SCALE));
            _add_box_visual(stall, "Plinth", plinth_pos, plinth_size, _mat_stone_foundation);
            Node3D stall_body = new Node3D();
            stall_body.Name = "StallBody";
            stall_body.Position = new Vector3(0.0f, top_y, 0.0f);
            stall_body.Scale = (Vector3.One * V_SCALE);
            stall.AddChild(stall_body);
            _add_box_visual(stall_body, "Counter", new Vector3(0.0f, 0.46f, 0.25f), new Vector3(2.85f, 0.92f, 0.78f), _mat_wood_dark);
            _add_box_visual(stall_body, "CounterTop", new Vector3(0.0f, 0.96f, 0.25f), new Vector3(2.96f, 0.12f, 0.92f), _mat_wood_trim);
            foreach (Variant px in new GArray { -1.36f, 1.36f })
            {
                _add_box_visual(stall_body, "BackPost", new Vector3(VFloat(px), 1.25f, -0.68f), new Vector3(0.16f, 2.50f, 0.16f), _mat_wood_trim);
                _add_box_visual(stall_body, "FrontPost", new Vector3(VFloat(px), 1.25f, 0.68f), new Vector3(0.16f, 2.50f, 0.16f), _mat_wood_trim);
            }
            Mesh roof_mesh = _get_mesh("Roof_2x4_RoundTile.gltf");
            if ((roof_mesh != null))
            {
                Mesh dup_roof = (roof_mesh.Duplicate() as Mesh);
                Color tile_tint = new Color(0.90f, 0.90f, 0.90f).Lerp((canopy_col * 1.15f), 0.78f);
                for (int si = 0; si < dup_roof.GetSurfaceCount(); si++)
                {
                    StandardMaterial3D sm = (dup_roof.SurfaceGetMaterial(si) as StandardMaterial3D);
                    if (((sm != null) && ((sm.ResourceName.Contains("RoundTiles") || (((sm.AlbedoTexture != null) && sm.AlbedoTexture.ResourcePath.Contains("RoundTiles")))))))
                    {
                        StandardMaterial3D tsm = (sm.Duplicate() as StandardMaterial3D);
                        Texture2D gtex = _get_gray_tile_texture(sm.AlbedoTexture);
                        if ((gtex != null))
                        {
                            tsm.AlbedoTexture = gtex;
                        }
                        tsm.AlbedoColor = tile_tint;
                        tsm.Metallic = 0.0f;
                        tsm.MetallicSpecular = 0.08f;
                        tsm.Roughness = maxf(tsm.Roughness, 0.88f);
                        tsm.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
                        tsm.CullMode = BaseMaterial3D.CullModeEnum.Back;
                        dup_roof.SurfaceSetMaterial(si, tsm);
                    }
                }
                MeshInstance3D rmi = new MeshInstance3D();
                rmi.Name = "TiledAwning";
                rmi.Mesh = dup_roof;
                rmi.Position = new Vector3(0.0f, 2.38f, 0.0f);
                rmi.Rotation = new Vector3(0.0f, (PI * 0.5f), 0.0f);
                rmi.Scale = new Vector3(0.66f, 0.64f, 0.88f);
                stall_body.AddChild(rmi);
            }
            _populate_stall_wares(stall_body, i, 0.0f);
            _add_box_visual(stall_body, "StallLintel", new Vector3(0f, 2.34f, 0.68f), new Vector3(2.72f, 0.14f, 0.14f), _mat_wood_trim);
            _add_box_visual(stall_body, "StallLanternMount", new Vector3(0f, 2.26f, 0.66f), new Vector3(0.06f, 0.12f, 0.06f), _mat_iron);
            _add_box_visual(stall_body, "StallLanternCap", new Vector3(0f, 2.22f, 0.66f), new Vector3(0.24f, 0.04f, 0.24f), _mat_iron);
            _add_box_visual(stall_body, "StallLanternBase", new Vector3(0f, 1.98f, 0.66f), new Vector3(0.22f, 0.035f, 0.22f), _mat_iron);
            MeshInstance3D sl_glass = _add_box_visual(stall_body, "StallLanternGlow", new Vector3(0.0f, 2.10f, 0.66f), new Vector3(0.20f, 0.24f, 0.20f), _mat_lantern_glow);
            if ((sl_glass != null))
            {
                sl_glass.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
            Basis stall_basis = new Basis(Vector3.Up, yaw);
            Vector3 col_local = new Vector3(0.0f, (bot_y + (((plinth_h + (2.4f * V_SCALE))) * 0.5f)), 0.0f);
            _add_box_collider(colliders, new Transform3D(stall_basis, (new Vector3(wx, 0.0f, wz) + (stall_basis * col_local))), new Vector3((3.2f * V_SCALE), (plinth_h + (2.4f * V_SCALE)), (1.8f * V_SCALE)));
        }
    }

    public void _build_street_lanterns(Node3D root, StaticBody3D colliders, Node3D terrain)
    {
        Node3D group = new Node3D();
        group.Name = "StreetLanterns";
        root.AddChild(group);
        for (int i = 0; i < LANTERN_OFFSETS.Count; i++)
        {
            Vector2 off = (LANTERN_OFFSETS[i] * V_SCALE);
            float wx = (VILLAGE_CENTER.X + off.X);
            float wz = (VILLAGE_CENTER.Z + off.Y);
            float gy = _sample_h(terrain, wx, wz);
            Vector2 aim = new Vector2(1.0f, 0.0f);
            if (((absf(off.X) < (5.0f * V_SCALE)) && (absf(off.Y) > (8.0f * V_SCALE))))
            {
                aim = new Vector2(-signf(off.X), 0.0f);
            }
            else if (((absf(off.Y) < (5.0f * V_SCALE)) && (absf(off.X) > (8.0f * V_SCALE))))
            {
                aim = new Vector2(0.0f, -signf(off.Y));
            }
            else
            {
                aim = (-off).Normalized();
            }
            Node3D post = new Node3D();
            post.Name = Format("StreetLantern_%d", i);
            post.Position = new Vector3(wx, gy, wz);
            post.Rotation = post.Rotation with { Y = atan2(-aim.Y, aim.X) };
            post.Scale = (Vector3.One * V_SCALE);
            group.AddChild(post);
            _add_box_visual(post, "Socket", new Vector3(0.0f, 0.05f, 0.0f), new Vector3(0.56f, 0.90f, 0.56f), _mat_stone_foundation);
            _add_box_visual(post, "StoneCollar", new Vector3(0.0f, 0.54f, 0.0f), new Vector3(0.42f, 0.16f, 0.42f), _mat_stone_foundation);
            _add_box_visual(post, "TimberPost", new Vector3(0.0f, 1.85f, 0.0f), new Vector3(0.20f, 3.10f, 0.20f), _mat_wood_dark);
            _add_box_visual(post, "PostCap", new Vector3(0.0f, 3.44f, 0.0f), new Vector3(0.28f, 0.10f, 0.28f), _mat_iron);
            _add_box_visual(post, "IronArm", new Vector3(0.32f, 3.16f, 0.0f), new Vector3(0.66f, 0.10f, 0.10f), _mat_iron);
            _add_box_visual(post, "KneeBrace", new Vector3(0.22f, 2.94f, 0.0f), new Vector3(0.46f, 0.07f, 0.07f), _mat_iron, new Vector3(0.0f, 0.0f, 0.78f));
            _add_box_visual(post, "Chain", new Vector3(0.58f, 3.05f, 0.0f), new Vector3(0.06f, 0.16f, 0.06f), _mat_iron);
            _add_box_visual(post, "LanternCap", new Vector3(0.58f, 2.95f, 0.0f), new Vector3(0.36f, 0.10f, 0.36f), _mat_iron);
            _add_box_visual(post, "LanternSpire", new Vector3(0.58f, 3.02f, 0.0f), new Vector3(0.16f, 0.08f, 0.16f), _mat_iron);
            MeshInstance3D lglow = _add_box_visual(post, "LanternGlow", new Vector3(0.58f, 2.74f, 0.0f), new Vector3(0.24f, 0.34f, 0.24f), _mat_lantern_glow);
            lglow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            foreach (Variant cx_bar in new GArray { -0.12f, 0.12f })
            {
                foreach (Variant cz_bar in new GArray { -0.12f, 0.12f })
                {
                    _add_box_visual(post, "CageBar", new Vector3((0.58f + VFloat(cx_bar)), 2.74f, VFloat(cz_bar)), new Vector3(0.035f, 0.36f, 0.035f), _mat_iron);
                }
            }
            _add_box_visual(post, "LanternBase", new Vector3(0.58f, 2.54f, 0.0f), new Vector3(0.30f, 0.08f, 0.30f), _mat_iron);
            if (((i < 24) && ((i % 4) == 0)))
            {
                OmniLight3D light = new OmniLight3D();
                light.Position = new Vector3(0.58f, 2.70f, 0.0f);
                light.LightColor = new Color(1.0f, 0.79f, 0.44f);
                light.LightEnergy = 1.45f;
                light.OmniRange = (16.0f * V_SCALE);
                light.ShadowEnabled = false;
                light.DistanceFadeEnabled = true;
                light.DistanceFadeBegin = 110.0f;
                light.DistanceFadeLength = 35.0f;
                post.AddChild(light);
                _register_night_light(light, 1.45f);
            }
            _add_cylinder_collider(colliders, new Vector3(wx, (gy + (1.5f * V_SCALE)), wz), (0.28f * V_SCALE), (3.2f * V_SCALE));
        }
    }

    public void _build_town_trees(Node3D root, StaticBody3D colliders, Node3D terrain)
    {
        Node3D group = new Node3D();
        group.Name = "TownTrees";
        root.AddChild(group);
        for (int i = 0; i < TREE_SPECS.Count; i++)
        {
            GDict spec = TREE_SPECS[i];
            Vector2 off = (VVec2(spec["offset"]) * V_SCALE);
            int arch = VInt(spec["arch"]);
            float sc = (VFloat(spec["scale"]) * 1.18f);
            float yaw = VFloat(spec["yaw"]);
            Mesh tree_mesh = VObj<Mesh>(terrain.Call("_get_tree_mesh", arch));
            if ((tree_mesh == null))
            {
                continue;
            }
            float wx = (VILLAGE_CENTER.X + off.X);
            float wz = (VILLAGE_CENTER.Z + off.Y);
            float gy = (_sample_h(terrain, wx, wz) - 0.25f);
            MeshInstance3D mi = new MeshInstance3D();
            mi.Name = Format("TownTree_%d", i);
            mi.Mesh = tree_mesh;
            mi.Position = new Vector3(wx, gy, wz);
            mi.Rotation = new Vector3(0.0f, yaw, 0.0f);
            mi.Scale = new Vector3(sc, sc, sc);
            group.AddChild(mi);
            _add_cylinder_collider(colliders, new Vector3(wx, (gy + (2.2f * sc)), wz), (0.42f * sc), (4.4f * sc));
        }
    }

    public void _build_props_and_fences(Node3D root, StaticBody3D colliders, Node3D terrain)
    {
        Node3D group = new Node3D();
        group.Name = "TownProps";
        root.AddChild(group);
        for (int i = 0; i < WAGON_SPECS.Count; i++)
        {
            GDict spec = WAGON_SPECS[i];
            Vector2 off = (VVec2(spec["offset"]) * V_SCALE);
            float yaw = VFloat(spec["yaw"]);
            float wx = (VILLAGE_CENTER.X + off.X);
            float wz = (VILLAGE_CENTER.Z + off.Y);
            float plaza_lift = ((((absf(off.X) <= (13.2f * V_SCALE)) && (absf(off.Y) <= (13.2f * V_SCALE)))) ? 0.048f : 0.0f);
            Vector2 dir_z = new Vector2(sin(yaw), cos(yaw));
            Vector2 p_front = (new Vector2(wx, wz) - ((dir_z * 2.1f) * V_SCALE));
            Vector2 p_back = (new Vector2(wx, wz) + ((dir_z * 0.6f) * V_SCALE));
            float h_front = (_sample_h(terrain, p_front.X, p_front.Y) + plaza_lift);
            float h_back = (_sample_h(terrain, p_back.X, p_back.Y) + plaza_lift);
            float h_mid = (_sample_h(terrain, wx, wz) + plaza_lift);
            float wag_y = (minf(h_mid, (((h_front + h_back)) * 0.5f)) - 0.02f);
            float slope_x = clampf(atan2((h_front - h_back), (2.7f * V_SCALE)), -0.25f, 0.25f);
            Node3D wag_node = new Node3D();
            wag_node.Name = Format("Wagon_%d", i);
            wag_node.Position = new Vector3(wx, wag_y, wz);
            wag_node.Rotation = new Vector3(slope_x, yaw, 0.0f);
            group.AddChild(wag_node);
            _spawn_part(wag_node, "Prop_Wagon.gltf", Vector3.Zero, 0.0f);
            Basis wb = Basis.FromEuler(new Vector3(slope_x, yaw, 0.0f));
            _add_box_collider(colliders, new Transform3D(wb, (wag_node.Position + (wb * ((new Vector3(0.0f, 0.78f, -1.14f) * V_SCALE))))), (new Vector3(1.92f, 1.48f, 3.85f) * V_SCALE));
        }
        for (int ci = 0; ci < CRATE_CLUSTERS.Count; ci++)
        {
            GDict cspec = CRATE_CLUSTERS[ci];
            Vector2 off = (VVec2(cspec["offset"]) * V_SCALE);
            int cnt = VInt(cspec["count"]);
            float base_yaw = VFloat(cspec["yaw"]);
            float wx = (VILLAGE_CENTER.X + off.X);
            float wz = (VILLAGE_CENTER.Z + off.Y);
            GArray offsets_local = new GArray { Vector2.Zero, (new Vector2(1.16f, 0.14f) * V_SCALE), (new Vector2(0.55f, 0.0f) * V_SCALE) };
            for (int k = 0; k < cnt; k++)
            {
                float oy = 0.0f;
                Vector2 ox_off = Vector2.Zero;
                if ((k == 1))
                {
                    ox_off = VVec2(CallMethod(offsets_local[1].AsGodotObject(), "rotated", base_yaw));
                }
                else if ((k == 2))
                {
                    ox_off = ((new Vector2(0.45f, 0.06f) * V_SCALE)).Rotated(base_yaw);
                    oy = (1.04f * V_SCALE);
                }
                float cx = (wx + ox_off.X);
                float cz = (wz + ox_off.Y);
                float rdx = (cx - VILLAGE_CENTER.X);
                float rdz = (cz - VILLAGE_CENTER.Z);
                bool on_cobble = (((((absf(rdx) <= (13.2f * V_SCALE)) && (absf(rdz) <= (13.2f * V_SCALE)))) || (((absf(rdx) <= (2.5f * V_SCALE)) && (absf(rdz) <= (56.5f * V_SCALE))))) || (((absf(rdz) <= (2.5f * V_SCALE)) && (absf(rdx) <= (62.5f * V_SCALE)))));
                float road_lift = (on_cobble ? 0.048f : 0.0f);
                float cy = (((_sample_h(terrain, cx, cz) + road_lift) - 0.03f) + oy);
                Vector3 pos = new Vector3(cx, cy, cz);
                float cyaw = (base_yaw + ((float)(k) * 0.35f));
                _spawn_part(group, "Prop_Crate.gltf", pos, cyaw);
                _add_box_collider(colliders, new Transform3D(new Basis(Vector3.Up, cyaw), (pos + new Vector3(0.0f, (0.53f * V_SCALE), 0.0f))), (new Vector3(1.06f, 1.04f, 1.06f) * V_SCALE));
            }
        }
        GArray octant_spans = new GArray { new GArray { new Vector2(-4.5f, -52.5f), new Vector2(-45.0f, -41.0f) }, new GArray { new Vector2(45.0f, -41.0f), new Vector2(4.5f, -52.5f) }, new GArray { new Vector2(58.5f, -4.5f), new Vector2(45.0f, -41.0f) }, new GArray { new Vector2(45.0f, 41.0f), new Vector2(58.5f, 4.5f) }, new GArray { new Vector2(4.5f, 52.5f), new Vector2(45.0f, 41.0f) }, new GArray { new Vector2(-45.0f, 41.0f), new Vector2(-4.5f, 52.5f) }, new GArray { new Vector2(-58.5f, 4.5f), new Vector2(-45.0f, 41.0f) }, new GArray { new Vector2(-45.0f, -41.0f), new Vector2(-58.5f, -4.5f) } };
        List<GDict> stone_wall_runs = new List<GDict>();
        for (int s_idx = 0; s_idx < octant_spans.Count; s_idx++)
        {
            GArray span = VArr(octant_spans[s_idx]);
            Vector2 t0 = (VVec2(span[0]) * V_SCALE);
            Vector2 t1 = (VVec2(span[1]) * V_SCALE);
            Vector2 s_vec = ((t1 - t0)).Normalized();
            Vector2 wa = (t0 + (s_vec * ((1.85f * V_SCALE))));
            Vector2 wb = (t1 - (s_vec * ((1.85f * V_SCALE))));
            Vector2 wmid = (((wa + wb)) * 0.5f);
            stone_wall_runs.Add(new GDict { { "a", wa }, { "b", wmid }, { "pier", true }, { "span_idx", s_idx } });
            stone_wall_runs.Add(new GDict { { "a", wmid }, { "b", wb }, { "pier", false }, { "span_idx", s_idx } });
        }
        Vector2 bridge_center_2d = new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z);
        int turret_idx = 0;
        foreach (GDict srun in stone_wall_runs)
        {
            Vector2 sa = (VVec2(srun["a"]) + bridge_center_2d);
            Vector2 sb = (VVec2(srun["b"]) + bridge_center_2d);
            float slen = sa.DistanceTo(sb);
            int segs = maxi(1, (int)(round((slen / CELL))));
            Vector2 sdir = (((sb - sa)) / (float)(segs));
            float seg_w = sdir.Length();
            Vector2 sdir_n = sdir.Normalized();
            for (int si = 0; si < segs; si++)
            {
                Vector2 pa = (sa + (sdir * (float)(si)));
                Vector2 pb = (pa + sdir);
                Vector2 mid = (((pa + pb)) * 0.5f);
                Vector2 wall_mid_rel = (mid - bridge_center_2d);
                Vector2 outward_n = new Vector2(-sdir_n.Y, sdir_n.X);
                if ((outward_n.Dot(wall_mid_rel) < 0.0f))
                {
                    outward_n = -outward_n;
                }
                float wall_yaw = atan2(outward_n.X, outward_n.Y);
                float ha = _sample_h(terrain, pa.X, pa.Y);
                float hb = _sample_h(terrain, pb.X, pb.Y);
                float hin = _sample_h(terrain, (mid.X - ((outward_n.X * 0.80f) * V_SCALE)), (mid.Y - ((outward_n.Y * 0.80f) * V_SCALE)));
                float hout = _sample_h(terrain, (mid.X + ((outward_n.X * 0.80f) * V_SCALE)), (mid.Y + ((outward_n.Y * 0.80f) * V_SCALE)));
                float min_h = minf(minf(ha, hb), minf(hin, hout));
                float avg_h = (((ha + hb)) * 0.5f);
                Node3D wall_seg = new Node3D();
                wall_seg.Name = "StoneWallSeg";
                wall_seg.Position = new Vector3(mid.X, avg_h, mid.Y);
                wall_seg.Rotation = wall_seg.Rotation with { Y = wall_yaw };
                group.AddChild(wall_seg);
                float plinth_bot = (((min_h - avg_h)) - 1.80f);
                float plinth_top = (0.72f * V_SCALE);
                float plinth_h = (plinth_top - plinth_bot);
                _add_box_visual(wall_seg, "WallPlinth", new Vector3(0.0f, (plinth_bot + (plinth_h * 0.5f)), 0.0f), new Vector3((seg_w + (0.08f * V_SCALE)), plinth_h, (1.72f * V_SCALE)), _mat_stone_foundation);
                _add_box_visual(wall_seg, "WallCore", new Vector3(0.0f, (2.08f * V_SCALE), 0.0f), new Vector3((seg_w + (0.04f * V_SCALE)), (2.96f * V_SCALE), (1.18f * V_SCALE)), _mat_stone_foundation);
                _spawn_part(wall_seg, "Wall_UnevenBrick_Straight.gltf", new Vector3(0.0f, (0.60f * V_SCALE), (0.70f * V_SCALE)), 0.0f, Vector3.Inf, new Vector3((seg_w / CELL), 1.0f, 1.0f));
                _spawn_part(wall_seg, "Wall_UnevenBrick_Straight.gltf", new Vector3(0.0f, (0.60f * V_SCALE), (-0.70f * V_SCALE)), PI, Vector3.Inf, new Vector3((seg_w / CELL), 1.0f, 1.0f));
                _add_box_visual(wall_seg, "RampartWalk", new Vector3(0.0f, (3.52f * V_SCALE), 0.0f), new Vector3((seg_w + (0.08f * V_SCALE)), (0.22f * V_SCALE), (1.70f * V_SCALE)), _mat_cobble);
                _add_box_visual(wall_seg, "OuterCornice", new Vector3(0.0f, (3.46f * V_SCALE), (0.86f * V_SCALE)), new Vector3((seg_w + (0.10f * V_SCALE)), (0.18f * V_SCALE), (0.16f * V_SCALE)), _mat_stone_foundation);
                _add_box_visual(wall_seg, "InnerCornice", new Vector3(0.0f, (3.46f * V_SCALE), (-0.86f * V_SCALE)), new Vector3((seg_w + (0.10f * V_SCALE)), (0.18f * V_SCALE), (0.16f * V_SCALE)), _mat_stone_foundation);
                _add_box_visual(wall_seg, "OuterBreastwork", new Vector3(0.0f, (3.74f * V_SCALE), (0.72f * V_SCALE)), new Vector3((seg_w + (0.06f * V_SCALE)), (0.28f * V_SCALE), (0.28f * V_SCALE)), _mat_stone_foundation);
                foreach (Variant mx_sign in new GArray { -0.25f, 0.25f })
                {
                    float mx = (seg_w * VFloat(mx_sign));
                    _add_box_visual(wall_seg, "Merlon", new Vector3(mx, (4.10f * V_SCALE), (0.72f * V_SCALE)), (new Vector3(0.56f, 0.52f, 0.28f) * V_SCALE), _mat_stone_foundation);
                    _add_box_visual(wall_seg, "MerlonCap", new Vector3(mx, (4.40f * V_SCALE), (0.72f * V_SCALE)), (new Vector3(0.64f, 0.09f, 0.34f) * V_SCALE), _mat_stone_foundation);
                }
                _add_box_visual(wall_seg, "InnerParapet", new Vector3(0.0f, (3.82f * V_SCALE), (-0.74f * V_SCALE)), new Vector3((seg_w + (0.06f * V_SCALE)), (0.44f * V_SCALE), (0.22f * V_SCALE)), _mat_stone_foundation);
                _add_box_collider(colliders, new Transform3D(new Basis(Vector3.Up, wall_yaw), new Vector3(mid.X, (avg_h + (2.15f * V_SCALE)), mid.Y)), new Vector3(seg_w, (4.6f * V_SCALE), (1.68f * V_SCALE)));
            }
            if (DBool(srun, "pier", false))
            {
                Vector2 pier_rel = (sb - bridge_center_2d);
                Vector2 tw_out = new Vector2(-sdir_n.Y, sdir_n.X);
                if ((tw_out.Dot(pier_rel) < 0.0f))
                {
                    tw_out = -tw_out;
                }
                float tw_yaw = atan2(tw_out.X, tw_out.Y);
                float tw_h = _sample_h(terrain, sb.X, sb.Y);
                Node3D turret = new Node3D();
                turret.Name = Format("BastionTurret_%d", turret_idx);
                turret.Position = new Vector3(sb.X, tw_h, sb.Y);
                turret.Rotation = turret.Rotation with { Y = tw_yaw };
                group.AddChild(turret);
                turret_idx += 1;
                _add_box_visual(turret, "TurretPlinth", new Vector3(0.0f, (-0.675f * V_SCALE), 0.0f), (new Vector3(2.68f, 3.05f, 2.68f) * V_SCALE), _mat_stone_foundation);
                _add_box_visual(turret, "TurretCore", new Vector3(0.0f, (2.30f * V_SCALE), 0.0f), (new Vector3(2.26f, 3.00f, 2.26f) * V_SCALE), _mat_stone_foundation);
                _spawn_part(turret, "Wall_UnevenBrick_Straight.gltf", (new Vector3(0.0f, 0.80f, 1.25f) * V_SCALE), 0.0f, Vector3.Inf, new Vector3(1.25f, 1.0f, 1.0f));
                _spawn_part(turret, "Wall_UnevenBrick_Straight.gltf", (new Vector3(0.0f, 0.80f, -1.25f) * V_SCALE), PI, Vector3.Inf, new Vector3(1.25f, 1.0f, 1.0f));
                _spawn_part(turret, "Wall_UnevenBrick_Straight.gltf", (new Vector3(1.25f, 0.80f, 0.0f) * V_SCALE), (PI * 0.5f), Vector3.Inf, new Vector3(1.25f, 1.0f, 1.0f));
                _spawn_part(turret, "Wall_UnevenBrick_Straight.gltf", (new Vector3(-1.25f, 0.80f, 0.0f) * V_SCALE), (-PI * 0.5f), Vector3.Inf, new Vector3(1.25f, 1.0f, 1.0f));
                _spawn_part(turret, "Corner_Exterior_Brick.gltf", (new Vector3(-1.25f, 0.80f, -1.25f) * V_SCALE), (PI * 0.5f));
                _spawn_part(turret, "Corner_Exterior_Brick.gltf", (new Vector3(1.25f, 0.80f, -1.25f) * V_SCALE), 0.0f);
                _spawn_part(turret, "Corner_Exterior_Brick.gltf", (new Vector3(1.25f, 0.80f, 1.25f) * V_SCALE), (-PI * 0.5f));
                _spawn_part(turret, "Corner_Exterior_Brick.gltf", (new Vector3(-1.25f, 0.80f, 1.25f) * V_SCALE), PI);
                _add_box_visual(turret, "TurretCornice", new Vector3(0.0f, (3.86f * V_SCALE), 0.0f), (new Vector3(2.76f, 0.22f, 2.76f) * V_SCALE), _mat_stone_foundation);
                _add_box_visual(turret, "TurretDeck", new Vector3(0.0f, (3.98f * V_SCALE), 0.0f), (new Vector3(2.50f, 0.16f, 2.50f) * V_SCALE), _mat_cobble);
                foreach (Variant px in new GArray { -1.08f, 1.08f })
                {
                    foreach (Variant pz in new GArray { -1.08f, 1.08f })
                    {
                        _add_box_visual(turret, "TurretPier", (new Vector3(VFloat(px), 4.58f, VFloat(pz)) * V_SCALE), (new Vector3(0.42f, 1.24f, 0.42f) * V_SCALE), _mat_stone_foundation);
                    }
                }
                foreach (Variant pside in new GArray { -1.14f, 1.14f })
                {
                    _add_box_visual(turret, "TurretParapetZ", (new Vector3(0.0f, 4.20f, VFloat(pside)) * V_SCALE), (new Vector3(2.40f, 0.52f, 0.22f) * V_SCALE), _mat_stone_foundation);
                    _add_box_visual(turret, "TurretParapetX", (new Vector3(VFloat(pside), 4.20f, 0.0f) * V_SCALE), (new Vector3(0.22f, 0.52f, 2.40f) * V_SCALE), _mat_stone_foundation);
                }
                _add_box_visual(turret, "TurretEaves", new Vector3(0.0f, (5.18f * V_SCALE), 0.0f), (new Vector3(2.58f, 0.14f, 2.58f) * V_SCALE), _mat_wood_dark);
                _spawn_tinted_part(turret, "Roof_RoundTiles_4x4.gltf", "slate", new Vector3(0.0f, (5.22f * V_SCALE), 0.0f), 0.0f, new Vector3(0.70f, 0.70f, 0.70f));
                _spawn_wall_sconce(turret, (new Vector3(0.0f, 3.15f, -1.36f) * V_SCALE), PI, false);
                _add_box_collider(colliders, new Transform3D(new Basis(Vector3.Up, tw_yaw), new Vector3(sb.X, (tw_h + (2.6f * V_SCALE)), sb.Y)), (new Vector3(2.58f, 5.4f, 2.58f) * V_SCALE));
            }
        }
        for (int st_i = 0; st_i < 4; st_i++)
        {
            int st_span_idx = VInt(new GArray { 0, 1, 4, 5 }[st_i]);
            GArray sp = VArr(octant_spans[st_span_idx]);
            Vector2 corner_pt = (VVec2((((((st_span_idx == 0) || (st_span_idx == 4))) ? sp[1] : sp[0]))) * V_SCALE);
            Vector2 gate_pt = (VVec2((((((st_span_idx == 0) || (st_span_idx == 4))) ? sp[0] : sp[1]))) * V_SCALE);
            Vector2 stair_wall_rel = corner_pt.Lerp(gate_pt, 0.25f);
            Vector2 wall_tangent = ((gate_pt - corner_pt)).Normalized();
            Vector2 st_out = new Vector2(-wall_tangent.Y, wall_tangent.X);
            if ((st_out.Dot(stair_wall_rel) < 0.0f))
            {
                st_out = -st_out;
            }
            float st_yaw = atan2(st_out.X, st_out.Y);
            Vector2 wall_sample = (bridge_center_2d + stair_wall_rel);
            float wall_h = _sample_h(terrain, wall_sample.X, wall_sample.Y);
            Vector2 stair_pos_2d = (wall_sample - (st_out * ((1.45f * V_SCALE))));
            float st_h = _sample_h(terrain, stair_pos_2d.X, stair_pos_2d.Y);
            float top_rel_y = (((wall_h + (3.55f * V_SCALE))) - st_h);
            Node3D r_stair = new Node3D();
            r_stair.Name = Format("RampartStairs_%d", st_i);
            r_stair.Position = new Vector3(stair_pos_2d.X, st_h, stair_pos_2d.Y);
            r_stair.Rotation = r_stair.Rotation with { Y = st_yaw };
            group.AddChild(r_stair);
            float landing_h = (top_rel_y + 1.60f);
            _add_box_visual(r_stair, "LandingPier", new Vector3((2.10f * V_SCALE), (-1.60f + (landing_h * 0.5f)), 0.0f), new Vector3((1.50f * V_SCALE), landing_h, (1.25f * V_SCALE)), _mat_stone_foundation);
            _add_box_visual(r_stair, "LandingDeck", new Vector3((2.10f * V_SCALE), top_rel_y, 0.0f), (new Vector3(1.56f, 0.14f, 1.30f) * V_SCALE), _mat_cobble);
            float flight_step_y = (top_rel_y / 3.0f);
            List<float> flight_xs = new List<float> { (-1.35f * V_SCALE), (-0.30f * V_SCALE), (0.75f * V_SCALE) };
            for (int fi = 0; fi < 3; fi++)
            {
                float fy = ((float)(fi) * flight_step_y);
                float fx = flight_xs[fi];
                float plinth_fy_h = ((fy + 1.60f) + (flight_step_y * 0.45f));
                _add_box_visual(r_stair, "StairPlinth", new Vector3(fx, (-1.60f + (plinth_fy_h * 0.5f)), 0.0f), new Vector3((1.08f * V_SCALE), plinth_fy_h, (1.22f * V_SCALE)), _mat_stone_foundation);
                _spawn_part(r_stair, "Stairs_Exterior_Straight.gltf", new Vector3(fx, fy, 0.0f), (-PI * 0.5f), Vector3.Inf, new Vector3(0.68f, ((flight_step_y * 1.05f) / V_SCALE), 0.66f));
            }
            Basis st_basis = new Basis(Vector3.Up, st_yaw);
            _add_box_collider(colliders, new Transform3D(st_basis, (r_stair.Position + (st_basis * new Vector3((0.65f * V_SCALE), (top_rel_y * 0.5f), 0.0f)))), new Vector3((4.6f * V_SCALE), (top_rel_y + 0.4f), (1.26f * V_SCALE)));
        }
        List<GDict> iron_runs = new List<GDict> { new GDict { { "a", new Vector2(-12.5f, -13.8f) }, { "b", new Vector2(-10.2f, -13.8f) } }, new GDict { { "a", new Vector2(10.2f, -13.8f) }, { "b", new Vector2(12.5f, -13.8f) } }, new GDict { { "a", new Vector2(-4.0f, -24.0f) }, { "b", new Vector2(-4.0f, -16.5f) } }, new GDict { { "a", new Vector2(4.0f, -24.0f) }, { "b", new Vector2(4.0f, -16.5f) } } };
        foreach (GDict irun in iron_runs)
        {
            Vector2 ia = ((VVec2(irun["a"]) * V_SCALE) + new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z));
            Vector2 ib = ((VVec2(irun["b"]) * V_SCALE) + new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z));
            float ilen = ia.DistanceTo(ib);
            int ipanels = maxi(1, (int)(round((ilen / ((1.5f * V_SCALE))))));
            Vector2 idir = (((ib - ia)) / (float)(ipanels));
            float ipanel_w = idir.Length();
            float iyaw = atan2(-idir.Y, idir.X);
            for (int ipi = 0; ipi < ipanels; ipi++)
            {
                Vector2 ipa = (ia + (idir * (float)(ipi)));
                Vector2 ipb = (ipa + idir);
                Vector2 imid = (((ipa + ipb)) * 0.5f);
                float min_ground = minf(_sample_h(terrain, ipa.X, ipa.Y), _sample_h(terrain, ipb.X, ipb.Y));
                Vector3 ifpos = new Vector3(imid.X, (min_ground - (0.14f * V_SCALE)), imid.Y);
                _spawn_part(group, "Prop_MetalFence_Ornament.gltf", ifpos, iyaw, Vector3.Inf, new Vector3((ipanel_w / ((1.95f * V_SCALE))), 0.72f, 1.0f));
                _add_box_collider(colliders, new Transform3D(new Basis(Vector3.Up, iyaw), (ifpos + new Vector3(0.0f, (1.02f * V_SCALE), 0.0f))), new Vector3(ipanel_w, (2.04f * V_SCALE), (0.24f * V_SCALE)));
            }
        }
        for (int ri = 0; ri < FENCE_RUNS.Count; ri++)
        {
            GDict run = FENCE_RUNS[ri];
            Vector2 a = ((VVec2(run["a"]) * V_SCALE) + new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z));
            Vector2 b = ((VVec2(run["b"]) * V_SCALE) + new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z));
            float total_len = a.DistanceTo(b);
            int panels = maxi(1, (int)(round((total_len / CELL))));
            Vector2 dir2 = (((b - a)) / (float)(panels));
            float panel_len = dir2.Length();
            float yaw = atan2(-dir2.Y, dir2.X);
            for (int pi_idx = 0; pi_idx < panels; pi_idx++)
            {
                Vector2 pa = (a + (dir2 * (float)(pi_idx)));
                Vector2 pb = (pa + dir2);
                Vector2 mid = (((pa + pb)) * 0.5f);
                float ha = _sample_h(terrain, pa.X, pa.Y);
                float hb = _sample_h(terrain, pb.X, pb.Y);
                float slope_z = clampf(atan2((hb - ha), maxf(panel_len, 0.1f)), -0.45f, 0.45f);
                Vector3 fpos = new Vector3(mid.X, ((((ha + hb)) * 0.5f) - 0.04f), mid.Y);
                Vector3 rot_euler = new Vector3(0.0f, yaw, slope_z);
                _spawn_part(group, "Prop_WoodenFence_Single.gltf", fpos, 0.0f, rot_euler);
                Basis fb = Basis.FromEuler(rot_euler);
                _add_box_collider(colliders, new Transform3D(fb, (fpos + (fb * new Vector3(0.0f, (0.42f * V_SCALE), 0.0f)))), new Vector3(panel_len, (0.84f * V_SCALE), (0.24f * V_SCALE)));
            }
        }
        _populate_civic_life_props(group, colliders, terrain);
    }

    public StandardMaterial3D _get_color_mat(string key, Color col, float rough = 0.88f)
    {
        if (_color_mat_cache.ContainsKey(key))
        {
            return VObj<StandardMaterial3D>(_color_mat_cache[key]);
        }
        StandardMaterial3D mat = _make_matte_mat(col, rough);
        _color_mat_cache[key] = mat;
        return mat;
    }

    public Node3D _spawn_ext_prop(Node3D parent, string res_path, Vector3 pos, float rot_y = 0.0f, Vector3 scale_vec = default, bool shadow = true)
    {
        Node3D tmpl = VObj<Node3D>(DGet(_ext_scene_cache, res_path));
        if ((tmpl == null))
        {
            PackedScene ps = (GD.Load(res_path) as PackedScene);
            if ((ps == null))
            {
                return null;
            }
            tmpl = (ps.Instantiate() as Node3D);
            if ((tmpl == null))
            {
                return null;
            }
            _normalize_glb_materials(tmpl);
            _ext_scene_cache[res_path] = tmpl;
        }
        if (scale_vec == Vector3.Zero)
        {
            scale_vec = Vector3.One;
        }
        Node3D inst = (tmpl.Duplicate() as Node3D);
        inst.Position = pos;
        inst.Rotation = new Vector3(0.0f, rot_y, 0.0f);
        if ((scale_vec != Vector3.One))
        {
            inst.Scale = scale_vec;
        }
        if (!(shadow))
        {
            _disable_shadow_recursive(inst);
        }
        parent.AddChild(inst);
        return inst;
    }

    public void _disable_shadow_recursive(Node n)
    {
        if ((n is GeometryInstance3D))
        {
            ((((GeometryInstance3D)n) as GeometryInstance3D)).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (Node ch in n.GetChildren())
        {
            _disable_shadow_recursive(ch);
        }
    }

    public void _populate_stall_wares(Node3D stall, int idx, float fy)
    {
        float cy = (fy + 1.02f);
        // Rear bay: z = -0.90 … -0.14, inner post faces at x = ±1.28.
        // Both styles leave a clear center aisle, including the chest lid.
        _spawn_ext_prop(stall, "res://assets/fishing/barrel.glb", new Vector3(-0.91f, fy, -0.52f), 0.2f, Vector3.One * 0.51f);
        if (idx % 2 == 0)
            _spawn_ext_prop(stall, "res://assets/fishing/crate.glb", new Vector3(0.90f, fy, -0.52f), -0.09f, Vector3.One * 0.48f);
        else
            _spawn_ext_prop(stall, "res://assets/fishing/chest.glb", new Vector3(0.91f, fy, -0.52f), 0.065f, Vector3.One * 0.50f);
        int _m3 = (idx % 4);
        if (_m3 == 0)
        {
            StandardMaterial3D apples = _get_color_mat("apple_red", new Color(0.86f, 0.20f, 0.16f), 0.72f);
            StandardMaterial3D pumpkin = _get_color_mat("pumpkin_gold", new Color(0.92f, 0.52f, 0.14f), 0.78f);
            StandardMaterial3D cabbage = _get_color_mat("cabbage_green", new Color(0.32f, 0.62f, 0.26f), 0.82f);
            _add_box_visual(stall, "ProduceTrayL", new Vector3(-0.78f, (cy + 0.04f), 0.22f), new Vector3(0.76f, 0.08f, 0.54f), _mat_wood_trim).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            foreach (Variant ax in new GArray { -0.95f, -0.78f, -0.62f })
            {
                foreach (Variant az in new GArray { 0.12f, 0.30f })
                {
                    MeshInstance3D orb = new MeshInstance3D();
                    SphereMesh sm = new SphereMesh();
                    sm.Radius = 0.08f;
                    sm.Height = 0.16f;
                    sm.RadialSegments = 8;
                    sm.Rings = 4;
                    orb.Mesh = sm;
                    orb.MaterialOverride = ((idx < 4) ? apples : cabbage);
                    orb.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                    orb.Position = new Vector3(VFloat(ax), cy + 0.16f, VFloat(az));
                    stall.AddChild(orb);
                }
            }
            foreach (Variant px_off in new GArray { 0.12f, 0.42f })
            {
                MeshInstance3D mel = new MeshInstance3D();
                SphereMesh ms = new SphereMesh();
                ms.Radius = 0.15f;
                ms.Height = 0.26f;
                ms.RadialSegments = 8;
                ms.Rings = 4;
                mel.Mesh = ms;
                mel.MaterialOverride = pumpkin;
                mel.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                mel.Position = new Vector3(VFloat(px_off), (cy + 0.13f), 0.24f);
                stall.AddChild(mel);
            }
            _spawn_ext_prop(stall, "res://assets/fishing/crate-bottles.glb", new Vector3(0.94f, cy, 0.24f), 0.055f, Vector3.One * 0.58f, false);
        }
        else if (_m3 == 1)
        {
            // The wildflower meshes are field-sized and rooted below their origins.
            _add_box_visual(stall, "HerbTray", new Vector3(-0.62f, cy + 0.05f, 0.23f), new Vector3(1.29f, 0.10f, 0.56f), _mat_wood_dark);
            _spawn_ext_prop(stall, "res://assets/nature/Flower_3_Group.gltf", new Vector3(-0.97f, cy + 0.10f, 0.23f), 0.30f, Vector3.One * 0.36f, false);
            _spawn_ext_prop(stall, "res://assets/nature/Flower_4_Group.gltf", new Vector3(-0.26f, cy + 0.10f, 0.24f), -0.4f, Vector3.One * 0.31f, false);
            _spawn_ext_prop(stall, "res://assets/nature/Mushroom_Laetiporus.gltf", new Vector3(0.285f, cy + 0.064f, 0.18f), 0.5f, Vector3.One * 0.40f, false);
            _spawn_ext_prop(stall, "res://assets/fishing/crate-bottles.glb", new Vector3(0.94f, cy, 0.24f), -0.055f, Vector3.One * 0.58f, false);
        }
        else if (_m3 == 2)
        {
            StandardMaterial3D bread_mat = _get_color_mat("bread_crust", new Color(0.84f, 0.58f, 0.26f), 0.86f);
            StandardMaterial3D cheese_mat = _get_color_mat("cheese_gold", new Color(0.96f, 0.78f, 0.28f), 0.78f);
            foreach (Variant bx in new GArray { -0.95f, -0.58f, -0.22f })
            {
                MeshInstance3D loaf = _add_box_visual(stall, "BreadLoaf", new Vector3(VFloat(bx), cy + 0.07f, 0.22f), new Vector3(0.28f, 0.14f, 0.18f), bread_mat);
                if ((loaf != null))
                {
                    loaf.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                }
            }
            for (int layer = 0; layer < 2; layer++)
            {
                MeshInstance3D wheel = new MeshInstance3D();
                CylinderMesh cm = new CylinderMesh();
                cm.TopRadius = 0.18f;
                cm.BottomRadius = 0.18f;
                cm.Height = 0.11f;
                cm.RadialSegments = 10;
                wheel.Mesh = cm;
                wheel.MaterialOverride = cheese_mat;
                wheel.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                wheel.Position = new Vector3(0.34f, cy + (layer + 0.5f) * cm.Height, 0.22f);
                stall.AddChild(wheel);
            }
            _spawn_ext_prop(stall, "res://assets/npcs/mug_full.gltf", new Vector3(0.74f, cy + 0.142f, 0.22f), 0.4f, Vector3.One * 0.595f, false);
            _spawn_ext_prop(stall, "res://assets/npcs/mug_full.gltf", new Vector3(1.07f, cy + 0.142f, 0.24f), -0.3f, Vector3.One * 0.595f, false);
        }
        else
        {
            GArray cloth_cols = new GArray { new GArray { "cloth_crimson", new Color(0.76f, 0.22f, 0.22f) }, new GArray { "cloth_cobalt", new Color(0.22f, 0.38f, 0.72f) }, new GArray { "cloth_saffron", new Color(0.90f, 0.70f, 0.22f) } };
            for (int ci = 0; ci < cloth_cols.Count; ci++)
            {
                StandardMaterial3D cmat = _get_color_mat(VStr(VArr(cloth_cols[ci])[0]), VColor(VArr(cloth_cols[ci])[1]), 0.90f);
                MeshInstance3D bolt = _add_box_visual(stall, "ClothBolt", new Vector3((-0.92f + ((float)(ci) * 0.34f)), cy + 0.075f, 0.22f), new Vector3(0.28f, 0.15f, 0.46f), cmat);
                if ((bolt != null))
                {
                    bolt.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                }
            }
            var book = _spawn_ext_prop(stall, "res://assets/npcs/spellbook_open.gltf", new Vector3(0.25f, cy + 0.057f, 0.25f), 0.15f, Vector3.One * 0.65f, false);
            if (book != null) book.Rotation = new Vector3(-PI * 0.5f, 0.15f, 0f);
            _spawn_ext_prop(stall, "res://assets/fishing/chest.glb", new Vector3(0.93f, cy, 0.22f), -0.12f, Vector3.One * 0.48f, false);
        }
    }

    public void _populate_civic_life_props(Node3D group, StaticBody3D colliders, Node3D terrain)
    {
        GArray bench_specs = new GArray { new GDict { { "off", new Vector2(-4.8f, -4.8f) }, { "yaw", (PI * 0.25f) } }, new GDict { { "off", new Vector2(4.8f, -4.8f) }, { "yaw", (-PI * 0.25f) } }, new GDict { { "off", new Vector2(-4.8f, 4.8f) }, { "yaw", (PI * 0.75f) } }, new GDict { { "off", new Vector2(4.8f, 4.8f) }, { "yaw", (-PI * 0.75f) } }, new GDict { { "off", new Vector2(-5.2f, -14.8f) }, { "yaw", 0.0f } }, new GDict { { "off", new Vector2(5.2f, -14.8f) }, { "yaw", 0.0f } } };
        foreach (Variant bspec in bench_specs)
        {
            Vector2 boff = (VVec2(VDict(bspec)["off"]) * V_SCALE);
            float byaw = VFloat(VDict(bspec)["yaw"]);
            float bx = (VILLAGE_CENTER.X + boff.X);
            float bz = (VILLAGE_CENTER.Z + boff.Y);
            float by = (_sample_h(terrain, bx, bz) + 0.048f);
            Node3D bench = new Node3D();
            bench.Name = "PlazaBench";
            bench.Position = new Vector3(bx, by, bz);
            bench.Rotation = new Vector3(0.0f, byaw, 0.0f);
            bench.Scale = (Vector3.One * V_SCALE);
            group.AddChild(bench);
            _add_box_visual(bench, "Seat", new Vector3(0.0f, 0.42f, 0.0f), new Vector3(1.65f, 0.10f, 0.50f), _mat_wood_trim);
            _add_box_visual(bench, "LegL", new Vector3(-0.68f, 0.21f, 0.0f), new Vector3(0.14f, 0.42f, 0.44f), _mat_wood_dark);
            _add_box_visual(bench, "LegR", new Vector3(0.68f, 0.21f, 0.0f), new Vector3(0.14f, 0.42f, 0.44f), _mat_wood_dark);
            _add_box_visual(bench, "Back", new Vector3(0.0f, 0.74f, -0.20f), new Vector3(1.65f, 0.34f, 0.08f), _mat_wood_trim);
            _add_box_collider(colliders, new Transform3D(new Basis(Vector3.Up, byaw), new Vector3(bx, (by + (0.38f * V_SCALE)), bz)), (new Vector3(1.65f, 0.76f, 0.52f) * V_SCALE));
        }
        GArray inn_tables = new GArray { new Vector2(-14.2f, -9.8f), new Vector2(-14.2f, -5.8f), new Vector2(-14.2f, 6.2f) };
        for (int ti = 0; ti < inn_tables.Count; ti++)
        {
            Vector2 toff = (VVec2(inn_tables[ti]) * V_SCALE);
            float tx = (VILLAGE_CENTER.X + toff.X);
            float tz = (VILLAGE_CENTER.Z + toff.Y);
            float ty = (_sample_h(terrain, tx, tz) + 0.048f);
            Node3D tbl = new Node3D();
            tbl.Name = Format("InnTable_%d", ti);
            tbl.Position = new Vector3(tx, ty, tz);
            tbl.Scale = (Vector3.One * V_SCALE);
            group.AddChild(tbl);
            _add_box_visual(tbl, "TableTop", new Vector3(0.0f, 0.74f, 0.0f), new Vector3(1.60f, 0.10f, 0.92f), _mat_wood_trim);
            _add_box_visual(tbl, "TableLegL", new Vector3(-0.62f, 0.37f, 0.0f), new Vector3(0.14f, 0.74f, 0.72f), _mat_wood_dark);
            _add_box_visual(tbl, "TableLegR", new Vector3(0.62f, 0.37f, 0.0f), new Vector3(0.14f, 0.74f, 0.72f), _mat_wood_dark);
            _add_box_visual(tbl, "BenchN", new Vector3(0.0f, 0.40f, -0.78f), new Vector3(1.45f, 0.10f, 0.34f), _mat_wood_trim);
            _add_box_visual(tbl, "BenchS", new Vector3(0.0f, 0.40f, 0.78f), new Vector3(1.45f, 0.10f, 0.34f), _mat_wood_trim);
            if ((ti < 2))
            {
                _spawn_ext_prop(tbl, "res://assets/npcs/mug_full.gltf", new Vector3(-0.35f, 0.79f, 0.10f), 0.3f, (Vector3.One * 0.95f), false);
                _spawn_ext_prop(tbl, "res://assets/npcs/mug_full.gltf", new Vector3(0.32f, 0.79f, -0.14f), -0.6f, (Vector3.One * 0.95f), false);
            }
            else
            {
                StandardMaterial3D bread_m = _get_color_mat("bread_crust", new Color(0.84f, 0.58f, 0.26f), 0.86f);
                _add_box_visual(tbl, "BakeryLoaf1", new Vector3(-0.35f, 0.86f, 0.08f), new Vector3(0.30f, 0.14f, 0.18f), bread_m).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                _add_box_visual(tbl, "BakeryLoaf2", new Vector3(0.28f, 0.86f, -0.10f), new Vector3(0.28f, 0.14f, 0.18f), bread_m).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            }
            _add_box_collider(colliders, new Transform3D(Basis.Identity, new Vector3(tx, (ty + (0.44f * V_SCALE)), tz)), (new Vector3(1.65f, 0.88f, 1.85f) * V_SCALE));
        }
        GArray barrel_spots = new GArray { new Vector2(-15.5f, -12.4f), new Vector2(-15.5f, 11.4f), new Vector2(14.8f, -11.4f), new Vector2(14.8f, 11.2f), new Vector2(13.2f, 18.2f), new Vector2(-13.2f, 18.2f), new Vector2(6.5f, 36.2f), new Vector2(-24.8f, -35.8f) };
        for (int bi = 0; bi < barrel_spots.Count; bi++)
        {
            Vector2 bo = (VVec2(barrel_spots[bi]) * V_SCALE);
            float bx = (VILLAGE_CENTER.X + bo.X);
            float bz = (VILLAGE_CENTER.Z + bo.Y);
            float by = (_sample_h(terrain, bx, bz) + ((((absf(bo.X) <= (13.5f * V_SCALE)) && (absf(bo.Y) <= (13.5f * V_SCALE))) ? 0.048f : 0.0f)));
            _spawn_ext_prop(group, "res://assets/fishing/barrel.glb", new Vector3(bx, by, bz), ((float)(bi) * 0.6f), (Vector3.One * V_SCALE), true);
            _spawn_ext_prop(group, "res://assets/fishing/crate-bottles.glb", new Vector3((bx + (0.88f * V_SCALE)), by, (bz + (0.22f * V_SCALE))), ((float)(bi) * 0.4f), (Vector3.One * ((0.88f * V_SCALE))), true);
            _add_cylinder_collider(colliders, new Vector3(bx, (by + (0.55f * V_SCALE)), bz), (0.60f * V_SCALE), (1.15f * V_SCALE));
        }
        float fx = (VILLAGE_CENTER.X + (5.8f * V_SCALE));
        float fz = (VILLAGE_CENTER.Z + (14.8f * V_SCALE));
        float fy_smith = (_sample_h(terrain, fx, fz) + 0.048f);
        Node3D smith_yard = new Node3D();
        smith_yard.Name = "BlacksmithCourtyard";
        smith_yard.Position = new Vector3(fx, fy_smith, fz);
        smith_yard.Scale = (Vector3.One * V_SCALE);
        group.AddChild(smith_yard);
        _add_box_visual(smith_yard, "AnvilStump", new Vector3(0.0f, 0.34f, 0.0f), new Vector3(0.56f, 0.68f, 0.56f), _mat_wood_dark);
        _add_box_visual(smith_yard, "AnvilBase", new Vector3(0.0f, 0.76f, 0.0f), new Vector3(0.46f, 0.16f, 0.32f), _mat_iron);
        _add_box_visual(smith_yard, "AnvilHorn", new Vector3(0.0f, 0.90f, 0.0f), new Vector3(0.68f, 0.14f, 0.24f), _mat_iron);
        _spawn_ext_prop(smith_yard, "res://assets/fishing/barrel.glb", new Vector3(1.15f, 0.0f, 0.15f), 0.3f, Vector3.One, true);
        _spawn_ext_prop(smith_yard, "res://assets/npcs/sword_1handed.gltf", new Vector3(1.15f, 0.96f, 0.15f), 0.4f, Vector3.One, false);
        _add_box_collider(colliders, new Transform3D(Basis.Identity, new Vector3((fx + (0.45f * V_SCALE)), (fy_smith + (0.55f * V_SCALE)), fz)), (new Vector3(1.90f, 1.10f, 0.85f) * V_SCALE));
        foreach (Variant _it4 in new GArray { new Vector2(-12.2f, -12.2f), new Vector2(12.2f, -12.2f), new Vector2(-12.2f, 12.2f), new Vector2(12.2f, 12.2f), new Vector2(-7.8f, -14.8f), new Vector2(7.8f, -14.8f), new Vector2(-7.8f, 14.8f), new Vector2(7.8f, 14.8f) })
        {
            Vector2 poff = VVec2(_it4);
            Vector2 ps = (poff * V_SCALE);
            float px = (VILLAGE_CENTER.X + ps.X);
            float pz = (VILLAGE_CENTER.Z + ps.Y);
            float py = (_sample_h(terrain, px, pz) + 0.048f);
            _add_box_visual(group, "FlowerPlanter", new Vector3(px, (py + (0.20f * V_SCALE)), pz), (new Vector3(0.92f, 0.40f, 0.56f) * V_SCALE), _mat_wood_dark);
            _spawn_ext_prop(group, "res://assets/nature/Flower_3_Group.gltf", new Vector3((px - (0.18f * V_SCALE)), (py + (0.40f * V_SCALE)), pz), poff.X, (Vector3.One * ((0.78f * V_SCALE))), false);
            _spawn_ext_prop(group, "res://assets/nature/Flower_4_Group.gltf", new Vector3((px + (0.18f * V_SCALE)), (py + (0.40f * V_SCALE)), pz), poff.Y, (Vector3.One * ((0.78f * V_SCALE))), false);
        }
    }

    public void _build_plaza_bunting(Node3D root, Node3D terrain, float plaza_top_y)
    {
        Node3D holder = new Node3D();
        holder.Name = "PlazaBunting";
        root.AddChild(holder);
        GArray spans = new GArray { new GArray { new Vector2(-7.6f, -8.6f), new Vector2(-3.6f, -3.6f) }, new GArray { new Vector2(7.6f, -8.6f), new Vector2(3.6f, -3.6f) }, new GArray { new Vector2(-7.6f, 8.6f), new Vector2(-3.6f, 3.6f) }, new GArray { new Vector2(7.6f, 8.6f), new Vector2(3.6f, 3.6f) }, new GArray { new Vector2(-8.2f, -6.6f), new Vector2(-8.2f, -2.8f) }, new GArray { new Vector2(8.2f, -6.6f), new Vector2(8.2f, -2.8f) }, new GArray { new Vector2(-8.2f, 2.8f), new Vector2(-8.2f, 6.6f) }, new GArray { new Vector2(8.2f, 2.8f), new Vector2(8.2f, 6.6f) } };
        GArray flag_mats = new GArray { _get_color_mat("bunting_red", new Color(0.84f, 0.24f, 0.20f), 0.90f), _get_color_mat("bunting_gold", new Color(0.94f, 0.74f, 0.24f), 0.90f), _get_color_mat("bunting_blue", new Color(0.24f, 0.46f, 0.78f), 0.90f), _get_color_mat("bunting_green", new Color(0.28f, 0.62f, 0.34f), 0.90f) };
        StandardMaterial3D cord_mat = _get_color_mat("bunting_cord", new Color(0.32f, 0.24f, 0.16f), 0.92f);
        float base_y = maxf(_sample_h(terrain, VILLAGE_CENTER.X, VILLAGE_CENTER.Z), plaza_top_y);
        for (int s_idx = 0; s_idx < spans.Count; s_idx++)
        {
            Vector2 a2 = (new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z) + ((VVec2(VArr(spans[s_idx])[0])) * V_SCALE));
            Vector2 b2 = (new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z) + ((VVec2(VArr(spans[s_idx])[1])) * V_SCALE));
            float ha = (maxf(_sample_h(terrain, a2.X, a2.Y), base_y) + (3.85f * V_SCALE));
            float hb = (maxf(_sample_h(terrain, b2.X, b2.Y), base_y) + (3.85f * V_SCALE));
            Vector2 dvec = (b2 - a2);
            float len2 = dvec.Length();
            float yaw = atan2(dvec.X, dvec.Y);
            int n_flags = maxi(5, (int)(round((len2 / ((0.62f * V_SCALE))))));
            for (int fi = 0; fi < n_flags; fi++)
            {
                float t = ((((float)(fi) + 0.5f)) / (float)(n_flags));
                Vector2 p2 = a2.Lerp(b2, t);
                float sag = ((((4.0f * t) * ((1.0f - t))) * 0.45f) * V_SCALE);
                float py = (lerpf(ha, hb, t) - sag);
                Material fmat = VObj<Material>(flag_mats[(((fi + s_idx)) % flag_mats.Count)]);
                MeshInstance3D pennant = new MeshInstance3D();
                PrismMesh pm = new PrismMesh();
                pm.Size = (new Vector3(0.04f, 0.34f, 0.36f) * V_SCALE);
                pennant.Mesh = pm;
                pennant.MaterialOverride = fmat;
                pennant.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
                pennant.Position = new Vector3(p2.X, (py - (0.16f * V_SCALE)), p2.Y);
                pennant.Rotation = new Vector3(PI, yaw, 0.0f);
                holder.AddChild(pennant);
            }
            Vector2 mid2 = (((a2 + b2)) * 0.5f);
            MeshInstance3D cord = new MeshInstance3D();
            BoxMesh cm = new BoxMesh();
            cm.Size = new Vector3((0.03f * V_SCALE), (0.03f * V_SCALE), len2);
            cord.Mesh = cm;
            cord.MaterialOverride = cord_mat;
            cord.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            cord.Position = new Vector3(mid2.X, ((((ha + hb)) * 0.5f) - (0.22f * V_SCALE)), mid2.Y);
            cord.Rotation = new Vector3(0.0f, yaw, 0.0f);
            holder.AddChild(cord);
        }
    }

    public void _build_plaza_ambiance(Node3D root, float plaza_y)
    {
        GpuParticles3D motes = new GpuParticles3D();
        motes.Name = "PlazaBlossomMotes";
        motes.Position = new Vector3(VILLAGE_CENTER.X, (plaza_y + (2.4f * V_SCALE)), VILLAGE_CENTER.Z);
        motes.Amount = 24;
        motes.Lifetime = 4.6f;
        motes.Preprocess = 2.0f;
        motes.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        motes.VisibilityRangeEnd = 70.0f;
        motes.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
        ParticleProcessMaterial pmat = new ParticleProcessMaterial();
        pmat.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box;
        pmat.EmissionBoxExtents = (new Vector3(13.0f, 1.8f, 13.0f) * V_SCALE);
        pmat.Direction = new Vector3(0.45f, 0.18f, 0.25f);
        pmat.Spread = 45.0f;
        pmat.InitialVelocityMin = 0.25f;
        pmat.InitialVelocityMax = 0.65f;
        pmat.Gravity = new Vector3(0.04f, -0.04f, 0.02f);
        Gradient grad = new Gradient();
        grad.Offsets = new float[] { 0.0f, 0.2f, 0.8f, 1.0f };
        grad.Colors = new Color[] { new Color(1.0f, 0.94f, 0.72f, 0.0f), new Color(1.0f, 0.94f, 0.72f, 0.72f), new Color(1.0f, 0.86f, 0.76f, 0.65f), new Color(1.0f, 0.86f, 0.76f, 0.0f) };
        GradientTexture1D gtex = new GradientTexture1D();
        gtex.Gradient = grad;
        pmat.ColorRamp = gtex;
        motes.ProcessMaterial = pmat;
        QuadMesh q = new QuadMesh();
        q.Size = new Vector2(0.065f, 0.065f);
        StandardMaterial3D qmat = new StandardMaterial3D();
        if (((_smoke_mesh != null) && (_smoke_mesh.Material is StandardMaterial3D)))
        {
            qmat.AlbedoTexture = ((_smoke_mesh.Material as StandardMaterial3D)).AlbedoTexture;
        }
        qmat.DiffuseMode = BaseMaterial3D.DiffuseModeEnum.LambertWrap;
        qmat.Roughness = 0.92f;
        qmat.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
        qmat.BillboardKeepScale = true;
        qmat.VertexColorUseAsAlbedo = true;
        qmat.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        q.Material = qmat;
        motes.DrawPass1 = q;
        root.AddChild(motes);
    }

    public void _normalize_glb_materials(Node node)
    {
        if ((node is MeshInstance3D))
        {
            MeshInstance3D mi = (((MeshInstance3D)node) as MeshInstance3D);
            if ((mi.Mesh != null))
            {
                Mesh dup = (mi.Mesh.Duplicate() as Mesh);
                for (int si = 0; si < dup.GetSurfaceCount(); si++)
                {
                    Material smat = dup.SurfaceGetMaterial(si);
                    if ((smat != null))
                    {
                        dup.SurfaceSetMaterial(si, _normalize_matte_material(smat));
                    }
                }
                mi.Mesh = dup;
            }
        }
        foreach (Node ch in node.GetChildren())
        {
            _normalize_glb_materials(ch);
        }
    }

    public Node3D _spawn_glb_scene(Node3D parent, string res_path, Vector3 pos, float rot_y = 0.0f, Vector3 rot_euler = default, Vector3 scale_vec = default)
    {
        PackedScene ps = (GD.Load(res_path) as PackedScene);
        if ((ps == null))
        {
            push_error(("VillageBuilder: failed to load glb scene: " + res_path));
            return null;
        }
        Node3D inst = (ps.Instantiate() as Node3D);
        if ((inst == null))
        {
            return null;
        }
        if (scale_vec == Vector3.Zero)
        {
            scale_vec = Vector3.One;
        }
        _normalize_glb_materials(inst);
        inst.Position = pos;
        if ((rot_euler != Vector3.Inf) && (rot_euler != Vector3.Zero))
        {
            inst.Rotation = rot_euler;
        }
        else
        {
            inst.Rotation = new Vector3(0.0f, rot_y, 0.0f);
        }
        if ((scale_vec != Vector3.One))
        {
            inst.Scale = scale_vec;
        }
        parent.AddChild(inst);
        return inst;
    }

    public ArrayMesh _build_road_ribbon_mesh(List<Vector3> left_pts, List<Vector3> right_pts, float uv_step, float skirt_drop)
    {
        int n_seg = (left_pts.Count - 1);
        SurfaceTool st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (int si = 0; si < (n_seg + 1); si++)
        {
            float u_dist = ((float)(si) * uv_step);
            st.SetUV(new Vector2(0.15f, u_dist));
            st.AddVertex(left_pts[si]);
            st.SetUV(new Vector2(0.85f, u_dist));
            st.AddVertex(right_pts[si]);
        }
        for (int si = 0; si < n_seg; si++)
        {
            int b0 = (si * 2);
            int b1 = (((si + 1)) * 2);
            st.AddIndex(b0);
            st.AddIndex(b1);
            st.AddIndex((b0 + 1));
            st.AddIndex((b0 + 1));
            st.AddIndex(b1);
            st.AddIndex((b1 + 1));
        }
        Vector3 drop_v = new Vector3(0.0f, skirt_drop, 0.0f);
        int left_base = (((n_seg + 1)) * 2);
        for (int si = 0; si < (n_seg + 1); si++)
        {
            float u_dist = ((float)(si) * uv_step);
            st.SetUV(new Vector2(0.0f, u_dist));
            st.AddVertex(left_pts[si]);
            st.SetUV(new Vector2(0.15f, u_dist));
            st.AddVertex((left_pts[si] - drop_v));
        }
        for (int si = 0; si < n_seg; si++)
        {
            int b0 = (left_base + (si * 2));
            int b1 = (left_base + (((si + 1)) * 2));
            st.AddIndex(b0);
            st.AddIndex((b0 + 1));
            st.AddIndex((b1 + 1));
            st.AddIndex(b0);
            st.AddIndex((b1 + 1));
            st.AddIndex(b1);
        }
        int right_base = (left_base + (((n_seg + 1)) * 2));
        for (int si = 0; si < (n_seg + 1); si++)
        {
            float u_dist = ((float)(si) * uv_step);
            st.SetUV(new Vector2(0.85f, u_dist));
            st.AddVertex(right_pts[si]);
            st.SetUV(new Vector2(1.0f, u_dist));
            st.AddVertex((right_pts[si] - drop_v));
        }
        for (int si = 0; si < n_seg; si++)
        {
            int b0 = (right_base + (si * 2));
            int b1 = (right_base + (((si + 1)) * 2));
            st.AddIndex(b1);
            st.AddIndex((b1 + 1));
            st.AddIndex((b0 + 1));
            st.AddIndex(b1);
            st.AddIndex((b0 + 1));
            st.AddIndex(b0);
        }
        st.GenerateNormals();
        return st.Commit();
    }

    public void _override_glb_material(Node node, Material mat)
    {
        if ((node is MeshInstance3D))
        {
            MeshInstance3D mi = (((MeshInstance3D)node) as MeshInstance3D);
            if ((mi.Mesh != null))
            {
                Mesh dup = (mi.Mesh.Duplicate() as Mesh);
                for (int si = 0; si < dup.GetSurfaceCount(); si++)
                {
                    dup.SurfaceSetMaterial(si, mat);
                }
                mi.Mesh = dup;
            }
        }
        foreach (Node ch in node.GetChildren())
        {
            _override_glb_material(ch, mat);
        }
    }

    private void BuildWharfRails(Node3D dock, float deckY)
    {
        // One continuous return per side: no repeated corner posts, and no
        // Variant conversion of Vector2 endpoints to a zero Vector3.
        foreach (float side in new[] { -1f, 1f })
        {
            var anchors = new[]
            {
                new Vector3(side * 3.62f, deckY, -8.35f),
                new Vector3(side * 3.62f, deckY, -3.65f),
                new Vector3(side * 1.25f, deckY, -3.65f)
            };
            Vector3 high = Vector3.Up * 0.82f;
            Vector3 low = Vector3.Up * 0.46f;
            for (int i = 0; i < anchors.Length; ++i)
            {
                Vector3 anchor = anchors[i];
                _add_cylinder_visual(dock, "WharfGuardPost", anchor + low, 0.09f, 0.11f, 0.96f, _mat_dock_oak);
                _add_rope_ring_visual(dock, "WharfGuardRopeWrap", anchor + high, 0.09f, 0.13f, _mat_rope);
                if (i == 0) continue;
                _spawn_rope_span(dock, "WharfRopeTop", anchors[i - 1] + high, anchor + high, 0.036f, _mat_rope);
                _spawn_rope_span(dock, "WharfRopeMid", anchors[i - 1] + low, anchor + low, 0.030f, _mat_rope);
            }
        }
    }

    public void _build_fishing_dock(Node3D root, StaticBody3D colliders, Node3D terrain)
    {
        Vector2 v_xz = new Vector2(VILLAGE_CENTER.X, VILLAGE_CENTER.Z);
        Vector2 shore_guess = (v_xz + (v_xz.Normalized() * 257.0f));
        float eps = 18.0f;
        float hL = _sample_h(terrain, (shore_guess.X - eps), shore_guess.Y);
        float hR = _sample_h(terrain, (shore_guess.X + eps), shore_guess.Y);
        float hU = _sample_h(terrain, shore_guess.X, (shore_guess.Y - eps));
        float hD = _sample_h(terrain, shore_guess.X, (shore_guess.Y + eps));
        Vector2 sea_normal = new Vector2((hL - hR), (hU - hD));
        if ((sea_normal.LengthSquared() < 0.0001f))
        {
            sea_normal = v_xz.Normalized();
        }
        else
        {
            sea_normal = sea_normal.Normalized();
        }
        Vector2 shore_xy = shore_guess;
        for (int step_i = 0; step_i < 56; step_i++)
        {
            Vector2 cand = ((shore_guess - (sea_normal * 40.0f)) + (sea_normal * (((float)(step_i) * 2.0f))));
            if ((_sample_h(terrain, cand.X, cand.Y) <= 0.0f))
            {
                shore_xy = cand;
                break;
            }
        }
        float dock_yaw = atan2(sea_normal.X, sea_normal.Y);
        Vector2 tangent = new Vector2(-sea_normal.Y, sea_normal.X);
        _dock_shore_xy = shore_xy;
        _dock_yaw = dock_yaw;
        Node3D dock = new Node3D();
        dock.Name = "FishingDock";
        dock.Position = new Vector3(shore_xy.X, 0.0f, shore_xy.Y);
        dock.Rotation = dock.Rotation with { Y = dock_yaw };
        root.AddChild(dock);
        Basis d_basis = new Basis(Vector3.Up, dock_yaw);
        string fdir = "res://assets/fishing/";
        Vector2 cottage_xy = ((shore_xy - (sea_normal * 44.0f)) + (tangent * 12.0f));
        _dock_cottage_xy = cottage_xy;
        _build_house(root, colliders, terrain, new GDict { { "name", "FishermanCottage" }, { "offset", (cottage_xy - v_xz) }, { "unscaled_offset", true }, { "w", 4 }, { "d", 6 }, { "stories", 1 }, { "style", "plaster" }, { "roof", "slate" }, { "yaw", (dock_yaw + (PI * 0.45f)) }, { "is_tower", false }, { "open_door", true }, { "civic", false } });
        float cot_yaw = (dock_yaw + (PI * 0.45f));
        Basis cot_basis = new Basis(Vector3.Up, cot_yaw);
        Vector2 cot_side_a = ((cottage_xy + (tangent * ((-2.6f * V_SCALE)))) + (sea_normal * ((-1.4f * V_SCALE))));
        float cot_side_ay = _sample_h(terrain, cot_side_a.X, cot_side_a.Y);
        _spawn_glb_scene(root, (fdir + "barrel.glb"), new Vector3(cot_side_a.X, cot_side_ay, cot_side_a.Y), (cot_yaw + 0.3f), Vector3.Inf, (Vector3.One * V_SCALE));
        _spawn_glb_scene(root, (fdir + "crate.glb"), new Vector3((cot_side_a.X + (sea_normal.X * ((1.15f * V_SCALE)))), cot_side_ay, (cot_side_a.Y + (sea_normal.Y * ((1.15f * V_SCALE))))), (cot_yaw - 0.2f), Vector3.Inf, (Vector3.One * V_SCALE));
        _spawn_glb_scene(root, (fdir + "tool-paddle.glb"), new Vector3((cot_side_a.X - (sea_normal.X * ((0.85f * V_SCALE)))), (cot_side_ay + 0.08f), (cot_side_a.Y - (sea_normal.Y * ((0.85f * V_SCALE))))), 0.0f, new Vector3(0.25f, cot_yaw, 0.12f), (Vector3.One * V_SCALE));
        _add_box_collider(colliders, new Transform3D(cot_basis, new Vector3(cot_side_a.X, (cot_side_ay + (0.55f * V_SCALE)), cot_side_a.Y)), (new Vector3(2.2f, 1.1f, 1.4f) * V_SCALE));
        List<Vector3> fence_pts = new List<Vector3>();
        for (int fi = -2; fi < 3; fi++)
        {
            Vector2 fp2 = ((cottage_xy + (sea_normal * ((4.2f * V_SCALE)))) + (tangent * ((((float)(fi) * 2.2f) * V_SCALE))));
            float fy = _sample_h(terrain, fp2.X, fp2.Y);
            fence_pts.Add(new Vector3(fp2.X, fy, fp2.Y));
            _add_box_visual(root, Format("CottageFencePost_%d", fi), new Vector3(fp2.X, (fy + 0.64f), fp2.Y), new Vector3(0.20f, 1.48f, 0.20f), _mat_wood_dark);
            _add_cylinder_collider(colliders, new Vector3(fp2.X, (fy + 0.64f), fp2.Y), 0.18f, 1.48f);
        }
        for (int si_f = 0; si_f < (fence_pts.Count - 1); si_f++)
        {
            Vector3 a = fence_pts[si_f];
            Vector3 b = fence_pts[(si_f + 1)];
            Vector3 mid = (((a + b)) * 0.5f);
            Vector3 dvec = (b - a);
            float dlen = dvec.Length();
            float ry_yaw = atan2(dvec.X, dvec.Z);
            float rx_pitch = -atan2(dvec.Y, maxf(new Vector2(dvec.X, dvec.Z).Length(), 0.01f));
            _add_box_visual(root, Format("CottageFenceRailHi_%d", si_f), (mid + new Vector3(0.0f, 1.08f, 0.0f)), new Vector3(0.12f, 0.12f, dlen), _mat_wood_dark, new Vector3(rx_pitch, ry_yaw, 0.0f));
            _add_box_visual(root, Format("CottageFenceRailLo_%d", si_f), (mid + new Vector3(0.0f, 0.62f, 0.0f)), new Vector3(0.12f, 0.12f, dlen), _mat_wood_dark, new Vector3(rx_pitch, ry_yaw, 0.0f));
        }
        Vector2 gate_xy = new Vector2(VILLAGE_CENTER.X, (VILLAGE_CENTER.Z + (55.0f * V_SCALE)));
        Vector3 entry_w = (dock.Position + (d_basis * new Vector3(0.0f, 0.0f, -10.35f)));
        Vector2 entry_xy = new Vector2(entry_w.X, entry_w.Z);
        Vector2 ctrl_xy = (entry_xy - (sea_normal * 64.0f));
        List<Vector3> path_pts = new List<Vector3>();
        List<Vector2> path_dirs = new List<Vector2>();
        int n_seg = 48;
        for (int si = 0; si < (n_seg + 1); si++)
        {
            float t = ((float)(si) / (float)(n_seg));
            float omt = (1.0f - t);
            Vector2 p2 = ((((omt * omt) * gate_xy) + (((2.0f * omt) * t) * ctrl_xy)) + ((t * t) * entry_xy));
            Vector2 dp = (((2.0f * omt) * ((ctrl_xy - gate_xy))) + ((2.0f * t) * ((entry_xy - ctrl_xy))));
            if ((dp.LengthSquared() < 0.0001f))
            {
                dp = (entry_xy - gate_xy);
            }
            float py = _sample_h(terrain, p2.X, p2.Y);
            path_pts.Add(new Vector3(p2.X, py, p2.Y));
            path_dirs.Add(dp.Normalized());
        }
        float half_w = 1.75f;
        float y_lift = 0.09f;
        List<Vector3> p_left = new List<Vector3>();
        List<Vector3> p_right = new List<Vector3>();
        for (int si = 0; si < (n_seg + 1); si++)
        {
            Vector3 p = path_pts[si];
            Vector2 f2 = path_dirs[si];
            Vector2 r2 = new Vector2(-f2.Y, f2.X);
            float lx = (p.X - (r2.X * half_w));
            float lz = (p.Z - (r2.Y * half_w));
            float rx = (p.X + (r2.X * half_w));
            float rz = (p.Z + (r2.Y * half_w));
            p_left.Add(new Vector3(lx, (_sample_h(terrain, lx, lz) + y_lift), lz));
            p_right.Add(new Vector3(rx, (_sample_h(terrain, rx, rz) + y_lift), rz));
        }
        MeshInstance3D path_mi = new MeshInstance3D();
        path_mi.Name = "PierPathway";
        path_mi.Mesh = _build_road_ribbon_mesh(p_left, p_right, 1.2f, 0.55f);
        path_mi.MaterialOverride = _mat_cobble;
        path_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        root.AddChild(path_mi);
        foreach (Variant li in new GArray { 6, 14, 22, 30, 38, 44 })
        {
            Vector3 lp = path_pts[VInt(li)];
            Vector2 ld = path_dirs[VInt(li)];
            Vector2 lr = new Vector2(-ld.Y, ld.X);
            float side = ((((VInt(li) % 16) != 6)) ? 1.0f : -1.0f);
            Vector2 post_xz = (new Vector2(lp.X, lp.Z) + (lr * ((side * 2.35f))));
            float post_y = _sample_h(terrain, post_xz.X, post_xz.Y);
            Vector3 post_pos = new Vector3(post_xz.X, (post_y + 1.25f), post_xz.Y);
            _add_cylinder_visual(root, Format("PierPathLantern_%d", li), post_pos, 0.08f, 0.11f, 2.70f, _mat_dock_oak);
            _add_cylinder_collider(colliders, post_pos, 0.15f, 2.70f);
            float sconce_yaw = atan2((-lr.X * side), (-lr.Y * side));
            Vector3 sconce_pos = new Vector3((post_xz.X - ((lr.X * side) * 0.12f)), (post_y + 2.35f), (post_xz.Y - ((lr.Y * side) * 0.12f)));
            _spawn_wall_sconce(root, sconce_pos, sconce_yaw, false);
        }
        Vector3 spur_start = path_pts[(n_seg - 8)];
        Vector2 spur_start_xz = new Vector2(spur_start.X, spur_start.Z);
        Vector2 spur_end_xz = (cottage_xy - (tangent * ((3.8f * V_SCALE))));
        int spur_segs = 6;
        Vector2 f_spur = ((spur_end_xz - spur_start_xz)).Normalized();
        Vector2 r_spur = new Vector2(-f_spur.Y, f_spur.X);
        List<Vector3> s_left = new List<Vector3>();
        List<Vector3> s_right = new List<Vector3>();
        for (int si = 0; si < (spur_segs + 1); si++)
        {
            float t = ((float)(si) / (float)(spur_segs));
            Vector2 p2 = spur_start_xz.Lerp(spur_end_xz, t);
            float hw = 1.05f;
            float lx = (p2.X - (r_spur.X * hw));
            float lz = (p2.Y - (r_spur.Y * hw));
            float rx = (p2.X + (r_spur.X * hw));
            float rz = (p2.Y + (r_spur.Y * hw));
            s_left.Add(new Vector3(lx, (_sample_h(terrain, lx, lz) + 0.08f), lz));
            s_right.Add(new Vector3(rx, (_sample_h(terrain, rx, rz) + 0.08f), rz));
        }
        MeshInstance3D spur_mi = new MeshInstance3D();
        spur_mi.Name = "CottageCobbleSpur";
        spur_mi.Mesh = _build_road_ribbon_mesh(s_left, s_right, 1.1f, 0.45f);
        spur_mi.MaterialOverride = _mat_cobble;
        spur_mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        root.AddChild(spur_mi);
        float wharf_base_y = 0.80f;
        float wharf_top_y = (wharf_base_y + 0.928f);
        float pier_base_y = 0.34f;
        float pier_top_y = (pier_base_y + 1.3123f);
        foreach (Variant _it5 in new GArray { -0.90f, 0.90f })
        {
            float ap_x = VFloat(_it5);
            _spawn_glb_scene(dock, (fdir + "platform.glb"), new Vector3(ap_x, (wharf_top_y - 0.218f), -9.60f), 0.0f, new Vector3(-0.015f, 0.0f, 0.0f), new Vector3(0.74f, 1.0f, 0.92f));
        }
        _add_box_visual(dock, "WharfThresholdSill", new Vector3(0.0f, (wharf_top_y - 0.05f), -10.68f), new Vector3(3.86f, 0.16f, 0.24f), _mat_dock_oak);
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(0.0f, (wharf_top_y - 0.19f), -9.60f)))), new Vector3(3.75f, 0.38f, 2.40f));
        // A walkable deck surface, not the shoreline datum below the pier.
        root.SetMeta("dock_arrival_xyz", dock.Position + d_basis * new Vector3(0f, wharf_top_y, -9.60f));
        foreach (Variant _it6 in new GArray { -1.0f, 1.0f })
        {
            float side_s = VFloat(_it6);
            _add_cylinder_visual(dock, "WharfEntryPost", new Vector3((side_s * 1.96f), (wharf_top_y + 1.15f), -10.55f), 0.10f, 0.13f, 2.75f, _mat_dock_oak);
            _add_rope_ring_visual(dock, "WharfEntryRope", new Vector3((side_s * 1.96f), (wharf_top_y + 0.52f), -10.55f), 0.10f, 0.15f, _mat_rope);
            _spawn_wall_sconce(dock, new Vector3((side_s * 1.82f), (wharf_top_y + 2.28f), -10.55f), ((-side_s * PI) * 0.5f), (side_s < 0.0f));
            _add_cylinder_collider(colliders, (dock.Position + (d_basis * new Vector3((side_s * 1.96f), (wharf_top_y + 1.15f), -10.55f))), 0.16f, 2.75f);
        }
        foreach (Variant wx_off in new GArray { -2.50f, 0.0f, 2.50f })
        {
            foreach (Variant wz_off in new GArray { -7.25f, -4.75f })
            {
                _spawn_glb_scene(dock, (fdir + "structure-platform.glb"), new Vector3(VFloat(wx_off), wharf_base_y, VFloat(wz_off)));
            }
        }
        foreach (Variant px in new GArray { -3.62f, -1.25f, 1.25f, 3.62f })
        {
            foreach (Variant pz in new GArray { -8.35f, -6.00f, -3.65f })
            {
                _add_cylinder_visual(dock, "WharfOakPiling", new Vector3(VFloat(px), -0.40f, VFloat(pz)), 0.13f, 0.16f, 4.18f, _mat_dock_oak);
            }
        }
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(0.0f, (wharf_top_y - 0.22f), -6.00f)))), new Vector3(7.55f, 0.44f, 5.05f));
        StandardMaterial3D mat_stall_awning = _make_matte_mat(new Color(0.58f, 0.23f, 0.19f), 0.92f);
        StandardMaterial3D mat_awning_trim = _make_matte_mat(new Color(0.84f, 0.76f, 0.58f), 0.92f);
        foreach (Variant sx_p in new GArray { -3.35f, -1.65f })
        {
            foreach (Variant sz_p in new GArray { -7.45f, -4.55f })
            {
                float sp_h = ((VFloat(sx_p) < -2.5f) ? 3.35f : 3.00f);
                _add_cylinder_visual(dock, "WharfStallPost", new Vector3(VFloat(sx_p), (wharf_top_y + (sp_h * 0.5f)), VFloat(sz_p)), 0.08f, 0.09f, sp_h, _mat_dock_oak);
            }
        }
        _add_box_visual(dock, "WharfStallCanopy", new Vector3(-2.45f, (wharf_top_y + 3.18f), -6.00f), new Vector3(2.25f, 0.09f, 3.35f), mat_stall_awning, new Vector3(0.0f, 0.0f, -0.18f));
        _add_box_visual(dock, "WharfStallValance", new Vector3(-1.38f, (wharf_top_y + 2.92f), -6.00f), new Vector3(0.06f, 0.18f, 3.32f), mat_awning_trim);
        _add_box_visual(dock, "WharfStallCounter", new Vector3(-2.05f, (wharf_top_y + 0.54f), -6.00f), new Vector3(0.76f, 1.08f, 2.30f), _mat_wood_trim);
        // Seat the backplate on the seaward stall upright; leave the opening clear.
        _spawn_wall_sconce(dock, new Vector3(-1.49f, wharf_top_y + 2.55f, -4.55f), PI * 0.5f, true);
        // Fit stores between the counter and guard rope. Rest the paddle on
        // the rear post instead of planting it through the countertop.
        _spawn_glb_scene(dock, fdir + "chest.glb", new Vector3(-3.00f, wharf_top_y, -6.91f), 0.035f, Vector3.Inf, Vector3.One * 0.625f);
        _spawn_glb_scene(dock, fdir + "barrel.glb", new Vector3(-3.00f, wharf_top_y, -6.00f), 1.4f, Vector3.Inf, Vector3.One * 0.64f);
        _spawn_glb_scene(dock, fdir + "crate.glb", new Vector3(-2.97f, wharf_top_y, -5.08f), -0.1f, Vector3.Inf, Vector3.One * 0.61f);
        _spawn_glb_scene(dock, fdir + "tool-paddle.glb", new Vector3(-2.59f, wharf_top_y + 0.009f, -7.76f), 0f, new Vector3(0f, 0.41f, 0.297f), Vector3.One * 0.95f);
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(-2.55f, (wharf_top_y + 0.62f), -6.02f)))), new Vector3(1.95f, 1.25f, 3.25f));
        _spawn_glb_scene(dock, fdir + "barrel.glb", new Vector3(2.80f, wharf_top_y, -7.28f), 0.70f);
        _spawn_glb_scene(dock, fdir + "crate-bottles.glb", new Vector3(2.80f, wharf_top_y, -5.91f), -0.14f, Vector3.Inf, Vector3.One * 0.89f);
        _spawn_glb_scene(dock, fdir + "crate.glb", new Vector3(2.55f, wharf_top_y, -4.55f), 0.15f, Vector3.Inf, Vector3.One * 0.89f);
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(2.70f, (wharf_top_y + 0.46f), -5.90f)))), new Vector3(1.45f, 0.95f, 3.15f));
        BuildWharfRails(dock, wharf_top_y);
        float pier_deck_base_y = (pier_top_y - 0.928f);
        List<float> pier_zs = new List<float> { -2.25f, 0.25f, 2.75f, 5.25f, 7.75f, 10.25f, 12.75f, 15.25f };
        foreach (float pz in pier_zs)
        {
            _spawn_glb_scene(dock, (fdir + "structure-platform.glb"), new Vector3(0.0f, pier_deck_base_y, pz));
        }
        List<float> spine_bents = new List<float> { -3.50f, -1.00f, 1.50f, 4.00f, 6.50f, 9.00f, 11.50f, 14.00f, 16.50f };
        for (int bz_idx = 0; bz_idx < spine_bents.Count; bz_idx++)
        {
            float bz = spine_bents[bz_idx];
            _spawn_rope_span(dock, "PierBentBrace", new Vector3(-1.14f, 0.48f, bz), new Vector3(1.14f, 0.48f, bz), 0.065f, _mat_dock_oak);
            foreach (Variant _it7 in new GArray { -1.14f, 1.14f })
            {
                float px_p = VFloat(_it7);
                bool at_wharf_seam = (bz < -3.0f);
                bool at_head_seam = (bz > 16.0f);
                bool at_east_gangway = (((px_p > 0.0f) && (bz > 3.1f)) && (bz < 5.5f));
                bool at_west_slip = (((px_p < 0.0f) && (bz > 9.8f)) && (bz < 13.0f));
                bool under_only = (((at_wharf_seam || at_head_seam) || at_east_gangway) || at_west_slip);
                bool is_tall_bollard = ((!(under_only)) && ((((bz_idx == 2) || (bz_idx == 4)) || (bz_idx == 7))));
                float post_top = (under_only ? (pier_top_y - 0.12f) : (pier_top_y + ((is_tall_bollard ? 1.06f : 0.88f))));
                float post_bot = -4.20f;
                _add_cylinder_visual(dock, "PierOakPiling", new Vector3(px_p, (((post_top + post_bot)) * 0.5f), bz), 0.11f, 0.15f, (post_top - post_bot), _mat_dock_oak);
                if (!(under_only))
                {
                    _add_rope_ring_visual(dock, "PierPostRopeTop", new Vector3(px_p, (pier_top_y + 0.74f), bz), 0.11f, 0.15f, _mat_rope);
                    if (is_tall_bollard)
                    {
                        _add_rope_ring_visual(dock, "PierPostRopeLow", new Vector3(px_p, (pier_top_y + 0.36f), bz), 0.12f, 0.17f, _mat_rope);
                    }
                }
            }
        }
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(0.0f, (pier_top_y - 0.19f), 6.50f)))), new Vector3(2.50f, 0.38f, 20.10f));
        foreach (Variant _it8 in new GArray { new Vector2(1.14f, 3.10f), new Vector2(1.14f, 5.45f), new Vector2(-1.14f, 9.80f), new Vector2(-1.14f, 13.00f) })
        {
            Vector2 gp = VVec2(_it8);
            _add_cylinder_visual(dock, "PierOpeningPost", new Vector3(gp.X, (pier_top_y + 0.44f), gp.Y), 0.09f, 0.11f, 0.90f, _mat_dock_oak);
            _add_rope_ring_visual(dock, "PierOpeningRope", new Vector3(gp.X, (pier_top_y + 0.74f), gp.Y), 0.09f, 0.13f, _mat_rope);
        }
        List<GArray> pier_rail_segments = new List<GArray> { new GArray { new Vector2(-1.20f, -3.65f), new Vector2(-1.14f, -1.00f) }, new GArray { new Vector2(-1.14f, -1.00f), new Vector2(-1.14f, 9.80f) }, new GArray { new Vector2(-1.14f, 13.00f), new Vector2(-1.25f, 16.65f) }, new GArray { new Vector2(1.20f, -3.65f), new Vector2(1.14f, -1.00f) }, new GArray { new Vector2(1.14f, -1.00f), new Vector2(1.14f, 3.10f) }, new GArray { new Vector2(1.14f, 5.45f), new Vector2(1.25f, 16.65f) } };
        foreach (GArray pseg in pier_rail_segments)
        {
            Vector2 pa = VVec2(pseg[0]);
            Vector2 pb = VVec2(pseg[1]);
            bool fromWharf = pa.Y < -3.5f;
            float startX = fromWharf ? Mathf.Sign(pa.X) * 1.25f : pa.X;
            float high = fromWharf ? wharf_top_y + 0.82f : pier_top_y + 0.76f;
            float low = fromWharf ? wharf_top_y + 0.46f : pier_top_y + 0.42f;
            _spawn_rope_span(dock, "PierRopeTop", new Vector3(startX, high, pa.Y), new Vector3(pb.X, pier_top_y + 0.76f, pb.Y), 0.032f, _mat_rope);
            _spawn_rope_span(dock, "PierRopeMid", new Vector3(startX, low, pa.Y), new Vector3(pb.X, pier_top_y + 0.42f, pb.Y), 0.025f, _mat_rope);
        }
        float low_top_y = 0.65f;
        _spawn_glb_scene(dock, (fdir + "platform-planks.glb"), new Vector3(2.05f, 0.90f, 4.25f), 0.0f, new Vector3(0.37f, (PI * 0.5f), 0.0f), new Vector3(0.90f, 1.0f, 1.05f));
        _add_box_collider(colliders, new Transform3D(((d_basis * new Basis(Vector3.Up, (PI * 0.5f))) * new Basis(Vector3.Right, 0.37f)), (dock.Position + (d_basis * new Vector3(2.05f, 1.06f, 4.25f)))), new Vector3(1.85f, 0.34f, 2.75f));
        foreach (Variant lz in new GArray { 4.25f, 6.75f, 9.25f })
        {
            _spawn_glb_scene(dock, (fdir + "platform.glb"), new Vector3(3.85f, (low_top_y - 0.228f), VFloat(lz)));
        }
        foreach (Variant lpx in new GArray { 2.72f, 4.98f })
        {
            foreach (Variant lpz in new GArray { 3.15f, 6.75f, 10.35f })
            {
                _add_cylinder_visual(dock, "FingerDockPiling", new Vector3(VFloat(lpx), ((((low_top_y + 0.62f) - 3.80f)) * 0.5f), VFloat(lpz)), 0.11f, 0.14f, (low_top_y + 4.42f), _mat_dock_oak);
                _add_rope_ring_visual(dock, "FingerDockRope", new Vector3(VFloat(lpx), (low_top_y + 0.38f), VFloat(lpz)), 0.11f, 0.16f, _mat_rope);
            }
        }
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(3.85f, (low_top_y - 0.14f), 6.75f)))), new Vector3(2.50f, 0.28f, 7.60f));
        _spawn_glb_scene(dock, (fdir + "crate.glb"), new Vector3(4.35f, low_top_y, 9.55f), -0.35f, Vector3.Inf, (Vector3.One * 0.72f));
        _spawn_glb_scene(dock, (fdir + "barrel.glb"), new Vector3(3.35f, low_top_y, 9.65f), 1.15f, Vector3.Inf, (Vector3.One * 0.70f));
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(3.85f, (low_top_y + 0.42f), 9.60f)))), new Vector3(1.85f, 0.90f, 1.25f));
        foreach (Variant tx in new GArray { -2.50f, 0.0f, 2.50f })
        {
            foreach (Variant tz in new GArray { 17.75f, 20.25f })
            {
                _spawn_glb_scene(dock, (fdir + "structure-platform.glb"), new Vector3(VFloat(tx), pier_deck_base_y, VFloat(tz)));
            }
        }
        foreach (Variant _it9 in new GArray { -3.62f, -1.25f, 1.25f, 3.62f })
        {
            float tx_p = VFloat(_it9);
            foreach (Variant _it10 in new GArray { 16.65f, 19.00f, 21.35f })
            {
                float tz_p = VFloat(_it10);
                bool is_interior = (((absf(tx_p) < 2.0f) && (tz_p > 17.0f)) && (tz_p < 20.5f));
                bool is_outer_corner = ((absf(tx_p) > 3.0f) && (tz_p > 20.5f));
                float head_bot = -4.50f;
                if (is_interior)
                {
                    float under_top = (pier_top_y - 0.14f);
                    _add_cylinder_visual(dock, "PierHeadUnderPiling", new Vector3(tx_p, (((under_top + head_bot)) * 0.5f), tz_p), 0.12f, 0.16f, (under_top - head_bot), _mat_dock_oak);
                }
                else
                {
                    float post_top = (pier_top_y + ((is_outer_corner ? 1.16f : 0.92f)));
                    _add_cylinder_visual(dock, "PierHeadOakPiling", new Vector3(tx_p, (((post_top + head_bot)) * 0.5f), tz_p), 0.12f, 0.16f, (post_top - head_bot), _mat_dock_oak);
                    _add_rope_ring_visual(dock, "PierHeadPostRope", new Vector3(tx_p, (pier_top_y + 0.76f), tz_p), 0.12f, 0.16f, _mat_rope);
                    if (is_outer_corner)
                    {
                        _add_rope_ring_visual(dock, "PierHeadBollardRope", new Vector3(tx_p, (pier_top_y + 0.40f), tz_p), 0.13f, 0.18f, _mat_rope);
                    }
                }
            }
        }
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3(0.0f, (pier_top_y - 0.19f), 19.00f)))), new Vector3(7.55f, 0.38f, 5.05f));
        StandardMaterial3D mat_pier_slate = _make_matte_mat(new Color(0.25f, 0.28f, 0.33f), 0.90f);
        float pav_x = -2.25f;
        float pav_z = 18.95f;
        float pav_post_h = 3.22f;
        foreach (Variant _it11 in new GArray { -1.05f, 1.05f })
        {
            float px_o = VFloat(_it11);
            foreach (Variant _it12 in new GArray { -1.20f, 1.20f })
            {
                float pz_o = VFloat(_it12);
                Vector3 p_pos = new Vector3((pav_x + px_o), (pier_top_y + (pav_post_h * 0.5f)), (pav_z + pz_o));
                _add_cylinder_visual(dock, "HarborPavilionPost", p_pos, 0.095f, 0.12f, pav_post_h, _mat_dock_oak);
                _add_box_visual(dock, "HarborPavilionPlinth", new Vector3((pav_x + px_o), (pier_top_y + 0.11f), (pav_z + pz_o)), new Vector3(0.30f, 0.22f, 0.30f), _mat_stone_foundation);
                float brace_in = (-px_o * 0.45f);
                _spawn_rope_span(dock, "HarborPavilionBrace", new Vector3((pav_x + px_o), (pier_top_y + 2.52f), (pav_z + pz_o)), new Vector3(((pav_x + px_o) + brace_in), (pier_top_y + 3.14f), (pav_z + pz_o)), 0.06f, _mat_dock_oak);
            }
            _add_box_visual(dock, "HarborPavilionEave", new Vector3((pav_x + px_o), (pier_top_y + 3.20f), pav_z), new Vector3(0.18f, 0.18f, 2.75f), _mat_dock_oak);
        }
        _add_box_visual(dock, "HarborPavilionRoofW", new Vector3((pav_x - 0.68f), (pier_top_y + 3.56f), pav_z), new Vector3(1.56f, 0.12f, 2.96f), mat_pier_slate, new Vector3(0.0f, 0.0f, 0.42f));
        _add_box_visual(dock, "HarborPavilionRoofE", new Vector3((pav_x + 0.68f), (pier_top_y + 3.56f), pav_z), new Vector3(1.56f, 0.12f, 2.96f), mat_pier_slate, new Vector3(0.0f, 0.0f, -0.42f));
        _add_box_visual(dock, "HarborPavilionRidge", new Vector3(pav_x, (pier_top_y + 3.88f), pav_z), new Vector3(0.22f, 0.20f, 3.04f), _mat_dock_oak);
        Vector3 pav_lamp = new Vector3(pav_x, (pier_top_y + 3.12f), pav_z);
        _spawn_rope_span(dock, "PavilionLampChain", new Vector3(pav_x, (pier_top_y + 3.80f), pav_z), (pav_lamp + new Vector3(0.0f, 0.14f, 0.0f)), 0.022f, _mat_iron);
        _add_box_visual(dock, "PavilionLampCap", (pav_lamp + new Vector3(0.0f, 0.12f, 0.0f)), new Vector3(0.24f, 0.06f, 0.24f), _mat_iron);
        MeshInstance3D pav_glow = _add_box_visual(dock, "PavilionLampGlow", pav_lamp, new Vector3(0.16f, 0.20f, 0.16f), _mat_lantern_glow);
        pav_glow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _add_box_visual(dock, "PavilionLampBase", (pav_lamp - new Vector3(0.0f, 0.12f, 0.0f)), new Vector3(0.20f, 0.05f, 0.20f), _mat_iron);
        OmniLight3D pav_light = new OmniLight3D();
        pav_light.Position = pav_lamp;
        pav_light.LightColor = new Color(1.0f, 0.78f, 0.44f);
        pav_light.LightEnergy = 1.05f;
        pav_light.OmniRange = 9.5f;
        pav_light.ShadowEnabled = false;
        pav_light.DistanceFadeEnabled = true;
        pav_light.DistanceFadeBegin = 95.0f;
        pav_light.DistanceFadeLength = 30.0f;
        dock.AddChild(pav_light);
        _register_night_light(pav_light, 1.05f);
        _add_box_visual(dock, "HarborTallyDesk", new Vector3((pav_x - 0.62f), (pier_top_y + 0.42f), pav_z), new Vector3(0.60f, 0.84f, 1.45f), _mat_wood_trim);
        _spawn_glb_scene(dock, (fdir + "chest.glb"), new Vector3((pav_x + 0.45f), (pier_top_y + 0.02f), (pav_z - 0.68f)), 0.25f, Vector3.Inf, (Vector3.One * 0.72f));
        _spawn_glb_scene(dock, (fdir + "barrel.glb"), new Vector3((pav_x - 0.55f), (pier_top_y + 0.02f), (pav_z + 0.85f)), 0.90f, Vector3.Inf, (Vector3.One * 0.72f));
        _add_box_collider(colliders, new Transform3D(d_basis, (dock.Position + (d_basis * new Vector3((pav_x - 0.58f), (pier_top_y + 0.48f), pav_z)))), new Vector3(0.85f, 0.96f, 1.95f));
        Vector3 crane_base = new Vector3(2.65f, pier_top_y, 20.05f);
        _add_box_visual(dock, "HarborCranePlinth", (crane_base + new Vector3(0.0f, 0.09f, 0.0f)), new Vector3(0.42f, 0.18f, 0.42f), _mat_iron);
        _add_cylinder_visual(dock, "HarborCraneMast", (crane_base + new Vector3(0.0f, 1.95f, 0.0f)), 0.11f, 0.15f, 3.90f, _mat_dock_oak);
        _add_box_visual(dock, "HarborCraneCap", (crane_base + new Vector3(0.0f, 3.88f, 0.0f)), new Vector3(0.28f, 0.10f, 0.28f), _mat_iron);
        _spawn_rope_span(dock, "HarborCraneBrace", (crane_base + new Vector3(0.0f, 2.48f, 0.0f)), (crane_base + new Vector3(0.54f, 3.50f, 0.62f)), 0.068f, _mat_dock_oak);
        _spawn_rope_span(dock, "HarborCraneJib", (crane_base + new Vector3(0.0f, 3.55f, -0.10f)), (crane_base + new Vector3(0.98f, 3.68f, 1.28f)), 0.082f, _mat_dock_oak);
        _add_rope_ring_visual(dock, "HarborCraneLash", (crane_base + new Vector3(0.0f, 3.54f, 0.0f)), 0.12f, 0.18f, _mat_rope);
        Vector3 beacon_tip = (crane_base + new Vector3(0.92f, 3.64f, 1.20f));
        _add_box_visual(dock, "BeaconPulley", beacon_tip, new Vector3(0.18f, 0.16f, 0.18f), _mat_iron);
        _spawn_rope_span(dock, "BeaconHangRope", (beacon_tip - new Vector3(0.0f, 0.06f, 0.0f)), (beacon_tip - new Vector3(0.0f, 0.64f, 0.0f)), 0.022f, _mat_rope);
        Vector3 beacon_pos = (beacon_tip - new Vector3(0.0f, 0.76f, 0.0f));
        _add_box_visual(dock, "BeaconCap", (beacon_pos + new Vector3(0.0f, 0.16f, 0.0f)), new Vector3(0.30f, 0.07f, 0.30f), _mat_iron);
        foreach (Variant _it13 in new GArray { -0.11f, 0.11f })
        {
            float b_sx = VFloat(_it13);
            foreach (Variant _it14 in new GArray { -0.11f, 0.11f })
            {
                float b_sz = VFloat(_it14);
                _add_box_visual(dock, "BeaconStrut", (beacon_pos + new Vector3(b_sx, 0.0f, b_sz)), new Vector3(0.035f, 0.28f, 0.035f), _mat_iron);
            }
        }
        MeshInstance3D b_glow = _add_box_visual(dock, "BeaconGlow", beacon_pos, new Vector3(0.20f, 0.24f, 0.20f), _mat_lantern_glow);
        b_glow.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _add_box_visual(dock, "BeaconBase", (beacon_pos - new Vector3(0.0f, 0.16f, 0.0f)), new Vector3(0.26f, 0.06f, 0.26f), _mat_iron);
        OmniLight3D beacon_light = new OmniLight3D();
        beacon_light.Position = beacon_pos;
        beacon_light.LightColor = new Color(1.0f, 0.78f, 0.42f);
        beacon_light.LightEnergy = 1.25f;
        beacon_light.OmniRange = 12.0f;
        beacon_light.ShadowEnabled = false;
        beacon_light.DistanceFadeEnabled = true;
        beacon_light.DistanceFadeBegin = 95.0f;
        beacon_light.DistanceFadeLength = 30.0f;
        dock.AddChild(beacon_light);
        _register_night_light(beacon_light, 1.25f);
        _spawn_glb_scene(dock, (fdir + "crate-bottles.glb"), new Vector3(2.15f, (pier_top_y + 0.02f), 19.35f), 0.45f, Vector3.Inf, (Vector3.One * 0.74f));
        _spawn_glb_scene(dock, (fdir + "barrel.glb"), new Vector3(2.85f, (pier_top_y + 0.02f), 18.45f), -0.8f, Vector3.Inf, (Vector3.One * 0.76f));
        List<GArray> head_rail_segments = new List<GArray> { new GArray { new Vector2(-1.25f, 16.65f), new Vector2(-3.62f, 16.65f) }, new GArray { new Vector2(-3.62f, 16.65f), new Vector2(-3.62f, 21.35f) }, new GArray { new Vector2(-3.62f, 21.35f), new Vector2(3.62f, 21.35f) }, new GArray { new Vector2(3.62f, 21.35f), new Vector2(3.62f, 16.65f) }, new GArray { new Vector2(3.62f, 16.65f), new Vector2(1.25f, 16.65f) } };
        foreach (GArray hseg in head_rail_segments)
        {
            Vector2 ha = VVec2(hseg[0]);
            Vector2 hb = VVec2(hseg[1]);
            _spawn_rope_span(dock, "PierHeadRopeTop", new Vector3(ha.X, (pier_top_y + 0.76f), ha.Y), new Vector3(hb.X, (pier_top_y + 0.76f), hb.Y), 0.032f, _mat_rope);
            _spawn_rope_span(dock, "PierHeadRopeMid", new Vector3(ha.X, (pier_top_y + 0.42f), ha.Y), new Vector3(hb.X, (pier_top_y + 0.42f), hb.Y), 0.026f, _mat_rope);
        }
        _spawn_glb_scene(dock, (fdir + "boat-row-large.glb"), new Vector3(7.15f, -0.14f, 7.6f), -0.08f, Vector3.Inf, (Vector3.One * 1.35f));
        _add_box_collider(colliders, new Transform3D((d_basis * new Basis(Vector3.Up, -0.08f)), (dock.Position + (d_basis * new Vector3(7.15f, 0.28f, 7.6f)))), (new Vector3(2.60f, 0.72f, 2.75f) * 1.35f));
        _spawn_glb_scene(dock, (fdir + "boat-row-small.glb"), new Vector3(-3.35f, -0.14f, 11.4f), 0.10f, Vector3.Inf, (Vector3.One * 1.35f));
        _add_box_collider(colliders, new Transform3D((d_basis * new Basis(Vector3.Up, 0.10f)), (dock.Position + (d_basis * new Vector3(-3.35f, 0.28f, 11.4f)))), (new Vector3(2.55f, 0.72f, 2.30f) * 1.35f));
        Vector3 beach_boat_w = (dock.Position + (d_basis * new Vector3(-8.2f, 0.0f, -6.2f)));
        float beach_boat_y = (_sample_h(terrain, beach_boat_w.X, beach_boat_w.Z) - 0.06f);
        _spawn_glb_scene(dock, (fdir + "boat-row-small.glb"), new Vector3(-8.2f, beach_boat_y, -6.2f), 0.0f, new Vector3(0.08f, 0.45f, -0.06f), (Vector3.One * 1.35f));
        _spawn_glb_scene(dock, (fdir + "tool-paddle.glb"), new Vector3(-6.6f, (beach_boat_y + 0.15f), -6.0f), 0.0f, new Vector3(1.42f, 0.65f, 0.0f), (Vector3.One * 1.35f));
        _add_box_collider(colliders, new Transform3D((d_basis * new Basis(Vector3.Up, 0.45f)), new Vector3(beach_boat_w.X, (beach_boat_y + 0.42f), beach_boat_w.Z)), (new Vector3(2.55f, 0.72f, 2.30f) * 1.35f));
        List<GDict> cove_rocks = new List<GDict> { new GDict { { "off", new Vector2(-12.5f, -12.5f) }, { "glb", "rocks-sand-a.glb" }, { "yaw", 0.4f }, { "scale", 1.00f } }, new GDict { { "off", new Vector2(11.4f, -13.2f) }, { "glb", "rocks-sand-b.glb" }, { "yaw", 1.9f }, { "scale", 1.05f } }, new GDict { { "off", new Vector2(14.5f, -7.5f) }, { "glb", "rocks-sand-c.glb" }, { "yaw", 2.7f }, { "scale", 0.90f } }, new GDict { { "off", new Vector2(-15.5f, -18.5f) }, { "glb", "rocks-sand-b.glb" }, { "yaw", 1.1f }, { "scale", 0.95f } }, new GDict { { "off", new Vector2(16.5f, -24.5f) }, { "glb", "rocks-sand-a.glb" }, { "yaw", 3.4f }, { "scale", 1.10f } }, new GDict { { "off", new Vector2(-21.0f, -11.5f) }, { "glb", "rocks-sand-c.glb" }, { "yaw", 2.1f }, { "scale", 1.15f } } };
        foreach (GDict rk in cove_rocks)
        {
            Vector2 roff = VVec2(rk["off"]);
            Vector3 rworld = (dock.Position + (d_basis * new Vector3(roff.X, 0.0f, roff.Y)));
            float ry = (_sample_h(terrain, rworld.X, rworld.Z) - 0.55f);
            Vector3 rscale = (Vector3.One * VFloat(rk["scale"]));
            Node3D rinst = _spawn_glb_scene(dock, (fdir + str(rk["glb"])), new Vector3(roff.X, ry, roff.Y), VFloat(rk["yaw"]), Vector3.Inf, rscale);
            if ((rinst != null))
            {
                _override_glb_material(rinst, _mat_coastal_rock);
            }
            _add_cylinder_collider(colliders, new Vector3(rworld.X, (ry + 1.2f), rworld.Z), (1.9f * VFloat(rk["scale"])), 2.6f);
        }
        foreach (Variant dp in new GArray { new Vector2(-4.4f, 7.8f), new Vector2(8.3f, 12.2f), new Vector2(-5.2f, 15.8f), new Vector2(5.6f, 22.4f) })
        {
            _spawn_mooring_dolphin(dock, colliders, d_basis, VVec2(dp), -4.40f, 2.15f);
        }
    }

    public void _batch_village_meshes(Node3D root)
    {
        BatchVillageMeshesPhased(root, null).GetAwaiter().GetResult();
    }

    private async System.Threading.Tasks.Task BatchVillageMeshesPhased(Node3D root, DesktopWorldBoot boot)
    {
        foreach (Node ch in root.GetChildren())
        {
            if (boot != null && boot.ShouldYield) await boot.DrawAndYield();
            if (((ch is StaticBody3D) || new GArray { "CobblestoneNetwork", "PierPathway", "CottageCobbleSpur" }.Contains(ch.Name)))
            {
                continue;
            }
            if (((ch is MeshInstance3D) || !(((ch is Node3D)))))
            {
                continue;
            }
            bool split_spatial = ((((ch.Name.ToString() == "TownProps") || (ch.Name.ToString() == "StreetLanterns")) || (ch.Name.ToString() == "TownTrees")));
            _batch_subtree((ch as Node3D), root, split_spatial);
        }
    }

    public void _batch_subtree(Node3D container, Node3D root, bool split_spatial)
    {
        List<GDict> entries = new List<GDict>();
        GArray stack = new GArray { new GArray { container, container.Transform } };
        while (!((stack.Count == 0)))
        {
            GArray item = VArr(PopBack(stack));
            Node cur = VObj<Node>(item[0]);
            Transform3D cur_xf = VTransform3D(item[1]);
            if ((cur is MeshInstance3D))
            {
                MeshInstance3D mi = (((MeshInstance3D)cur) as MeshInstance3D);
                if (((mi.Visible && (mi.Mesh != null)) && (mi.Mesh.GetSurfaceCount() > 0)))
                {
                    entries.Add(new GDict { { "mi", mi }, { "xf", cur_xf } });
                }
            }
            foreach (Node gc in cur.GetChildren())
            {
                Transform3D next_xf = ((gc is Node3D) ? (cur_xf * ((gc as Node3D)).Transform) : cur_xf);
                stack.Add(new GArray { gc, next_xf });
            }
        }
        if ((entries.Count < 2))
        {
            return;
        }
        GDict buckets = new GDict();
        List<MeshInstance3D> to_detach = new List<MeshInstance3D>();
        foreach (GDict ent in entries)
        {
            MeshInstance3D mi = VObj<MeshInstance3D>(ent["mi"]);
            Transform3D rel_xform = VTransform3D(ent["xf"]);
            if ((rel_xform.Basis.Determinant() <= 1e-6f))
            {
                continue;
            }
            Mesh m = mi.Mesh;
            string cell_tag = "0,0";
            Vector3 cell_origin = Vector3.Zero;
            if (split_spatial)
            {
                Vector3 p = rel_xform.Origin;
                int cx = (int)(floor((p.X / 52.0f)));
                int cz = (int)(floor((p.Z / 52.0f)));
                cell_tag = FormatArgs("%d,%d", cx, cz);
                cell_origin = new Vector3(((((float)(cx) + 0.5f)) * 52.0f), 0.0f, ((((float)(cz) + 0.5f)) * 52.0f));
            }
            Transform3D local_xform = (split_spatial ? (new Transform3D(Basis.Identity, -cell_origin) * rel_xform) : rel_xform);
            bool can_strip_all = true;
            bool is_arr = (m is ArrayMesh);
            for (int si = 0; si < m.GetSurfaceCount(); si++)
            {
                if ((is_arr && (((m as ArrayMesh)).SurfaceGetPrimitiveType(si) != Mesh.PrimitiveType.Triangles)))
                {
                    can_strip_all = false;
                    continue;
                }
                Material mat = ((mi.MaterialOverride != null) ? mi.MaterialOverride : mi.GetActiveMaterial(si));
                string mat_key = "0";
                if ((mat != null))
                {
                    if ((((mat is StandardMaterial3D)) && !(_is_runtime_animated_mat(((StandardMaterial3D)mat)))))
                    {
                        mat_key = ("s:" + _material_signature((((StandardMaterial3D)mat) as StandardMaterial3D)));
                    }
                    else
                    {
                        mat_key = ("id:" + str(mat.GetInstanceId()));
                    }
                }
                int fmt = (is_arr ? (int)(((m as ArrayMesh)).SurfaceGetFormat(si)) : -1);
                string bkey = FormatArgs("%s|%s|%d|%d", cell_tag, mat_key, (int)(mi.CastShadow), fmt);
                if (!(buckets.ContainsKey(bkey)))
                {
                    SurfaceTool st = new SurfaceTool();
                    st.Begin(Mesh.PrimitiveType.Triangles);
                    buckets[bkey] = new GDict { { "cell", cell_tag }, { "cell_origin", cell_origin }, { "shadow", (int)(mi.CastShadow) }, { "mat", mat }, { "st", st } };
                }
                (VObj<SurfaceTool>(VDict(buckets[bkey])["st"])).AppendFrom(m, si, local_xform);
            }
            if (can_strip_all)
            {
                to_detach.Add(mi);
            }
        }
        if ((buckets.Count == 0))
        {
            return;
        }
        GDict cell_meshes = new GDict();
        foreach (Variant bkey in buckets.Keys)
        {
            GDict b = VDict(buckets[bkey]);
            string ck = FormatArgs("%s|%d", b["cell"], VInt(b["shadow"]));
            if (!(cell_meshes.ContainsKey(ck)))
            {
                cell_meshes[ck] = new GDict { { "shadow", b["shadow"] }, { "cell_origin", b["cell_origin"] }, { "parts", new GArray() } };
            }
            (VArr(VDict(cell_meshes[ck])["parts"])).Add(b);
        }
        Node3D batch_holder = new Node3D();
        batch_holder.Name = (container.Name + "_Batched");
        root.AddChild(batch_holder);
        foreach (Variant ck in cell_meshes.Keys)
        {
            GDict cm = VDict(cell_meshes[ck]);
            ArrayMesh arr_mesh = new ArrayMesh();
            GArray parts = VArr(cm["parts"]);
            List<Material> surf_mats = new List<Material>();
            foreach (Variant part in parts)
            {
                SurfaceTool st = VObj<SurfaceTool>(VDict(part)["st"]);
                arr_mesh = st.Commit(arr_mesh);
                surf_mats.Add(VObj<Material>(VDict(part)["mat"]));
            }
            for (int si = 0; si < surf_mats.Count; si++)
            {
                if ((surf_mats[si] != null))
                {
                    arr_mesh.SurfaceSetMaterial(si, surf_mats[si]);
                }
            }
            MeshInstance3D out_mi = new MeshInstance3D();
            out_mi.Name = ("Batch_" + VStr(ck).Replace("|", "_"));
            out_mi.Position = VVec3(cm["cell_origin"]);
            out_mi.Mesh = arr_mesh;
            out_mi.CastShadow = (GeometryInstance3D.ShadowCastingSetting)(VInt(cm["shadow"]));
            if (split_spatial)
            {
                Aabb aabb = arr_mesh.GetAabb();
                float half_diag = (aabb.Size.Length() * 0.5f);
                float base_vis = ((container.Name.ToString() == "TownProps") ? 220.0f : (((container.Name.ToString() == "StreetLanterns") ? 240.0f : 260.0f)));
                out_mi.VisibilityRangeEnd = (base_vis + half_diag);
                out_mi.VisibilityRangeFadeMode = GeometryInstance3D.VisibilityRangeFadeModeEnum.Disabled;
                out_mi.SetMeta("base_vis_range", out_mi.VisibilityRangeEnd);
            }
            batch_holder.AddChild(out_mi);
        }
        for (int i = (to_detach.Count - 1); i > -1; i += -1)
        {
            MeshInstance3D mi = to_detach[i];
            mi.Mesh = null;
            if ((mi.GetChildCount() == 0))
            {
                Node p = mi.GetParent();
                if ((p != null))
                {
                    p.RemoveChild(mi);
                }
                mi.QueueFree();
            }
        }
    }
}
