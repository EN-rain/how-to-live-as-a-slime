using System;
using System.Collections.Generic;
using Godot;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

internal static class WildlifeTerritories
{
    private static readonly Color Ink = new("f7e3b9");
    private static readonly Color WaterInk = new("bce8e5");
    private static readonly Color WolfInk = new("f5c68d");
    private static readonly StringName WolfPack = new("howlcrest_border");

    internal static void Add(WorldEcosystem world, TerrainScene terrain, Node3D root)
    {
        Meadow(world, terrain, root);
        Tidepool(world, terrain, root);
        Howlcrest(world, terrain, root);
    }

    private static void Meadow(WorldEcosystem world, TerrainScene t, Node3D root)
    {
        Vector2 start = new(-52, 57), rejoin = new(-63, 86), center = new(-34.8f, 72.3f);
        Vector2 axis=(center-start).Normalized();
        Vector2 before=center-axis*3.6f, after=center+axis*3.7f;
        Vector2[] route={start,new(-46,63),before,center,after,new(-42,81),rejoin};
        var pocket = TerritoryPlacement.Pocket(root, t, "MeadowBurrows", center, start, 14f);
        TerritoryPlacement.PutSign(pocket, t, new(-51.4f, 59.2f), start, "Meadow burrows", Ink);
        TerritoryPlacement.GroomTrail(t,route,1.0f,center,6.9f);
        TerritoryPlacement.DirtRibbon(pocket,t,route,.86f,new Color("b79e73"));
        TerritoryPlacement.PebbleRoute(pocket,t,route,new Color("cfb081"),hoofprints:true);
        WildlifeScenery.Burrow(pocket,t,center,axis);
        TerritoryPlacement.WalkRoute(pocket,"in",new Vector2(-61,54), start,new(-46,63),before,center);
        TerritoryPlacement.WalkRoute(pocket,"exit",center,after,new(-42,81),rejoin);
        Vector2[] animals = { new(-30, 72), new(-26, 67), new(-26, 75), new(-32, 66), new(-41, 75) };
        string[] species = { "Stag", "Deer", "Deer", "Bunny", "Bunny" };
        string[] names = { "Meadow Stag", "Meadow Doe", "Meadow Fawn", "Burrow Bunny", "Burrow Cottontail" };
        float[] height = { 2.45f, 1.82f, 1.32f, .56f, .44f };
        float[] radius = { .85f, .76f, .63f, .33f, .30f };
        Vector2 webwood = t.get_webwood_center();
        var placed = new List<Vector2>();
        for (int i = 0; i < animals.Length; i++)
        {
            bool Safe(Vector2 xz) => TerritoryPlacement.Walkable(t, xz, 20, 52) &&
                WorldLandmarks.min_dist_to_world_road(xz.X, xz.Y, webwood) >= 9.4f &&
                IsSpaced(placed, xz, 2.65f);
            if (!TerritoryPlacement.TryNear(t, animals[i], 5f, Safe, out var at))
                continue;
            placed.Add(at);
            Vector2 capMin = at - new Vector2(3.3f, 3.1f);
            Vector2 capMax = at + new Vector2(3.3f, 3.1f);
            SpawnWildlife(world, pocket, species[i], names[i], at, capMin, capMax,
                height[i], radius[i], i >= 3 ? "hop" : "", i >= 3 ? 2.4f : 2.6f);
        }
        TerritoryPlacement.Discover(world, pocket, t, after,
            "Meadow Burrows  •  A hidden woodland cut-through", Ink);
    }

    private static void Tidepool(WorldEcosystem world, TerrainScene t, Node3D root)
    {
        Vector2 outwards = new Vector2(1060, 2260).Normalized();
        Vector2 tangent = new(-outwards.Y, outwards.X);
        Vector2 cove = WorldLandmarks.shipwreck_cove_xz;
        Vector2 OnCove(float along, float outToSea) => cove + tangent * along + outwards * outToSea;
        Vector2 start=OnCove(7,-14), shore=OnCove(18,-5), pool=OnCove(23,3.4f);
        Vector2 ledgeStart=OnCove(21,-8.2f), ledgeEnd=OnCove(26,-7.7f);
        Vector2[] walk={start,OnCove(12,-11),shore,OnCove(21,-2)};
        var pocket=TerritoryPlacement.Pocket(root,t,"TidepoolShelf",OnCove(22,.25f),start,16f);
        TerritoryPlacement.PutSign(pocket,t,OnCove(11,-13),start,"Sheltered tidepool",WaterInk);
        TerritoryPlacement.PebbleRoute(pocket,t,walk,new Color("a19677"),hoofprints:false);
        TerritoryPlacement.PebbleRoute(pocket,t,new[] { shore,ledgeStart,ledgeEnd },
            new Color("a19677"),hoofprints:false);
        WildlifeScenery.TideShelter(pocket,t,pool,outwards,ledgeStart,ledgeEnd);
        TerritoryPlacement.WalkRoute(pocket,"in",walk);
        TerritoryPlacement.WalkRoute(pocket,"shelf",walk[^1],shore,ledgeStart,ledgeEnd);
        // The sandy mouth is the entry; the deeper central pocket remains optional.
        TerritoryPlacement.WalkRoute(pocket,"wade",walk[^1],OnCove(20,1.35f),OnCove(21,2.5f));
        Vector2[] desired = { OnCove(11, .05f), OnCove(15, -1.4f), OnCove(17, -3),
            OnCove(20, -5), OnCove(16, -5.9f) };
        string[] species = { "Frog", "Frog", "Duck", "Duck", "Turtle" };
        string[] names = { "Shelf Frog", "Tidepool Frog", "Shelf Duck", "Cove Duckling", "Shelf Turtle" };
        float[] height = { .38f, .39f, .55f, .47f, .42f };
        var placed = new List<Vector2>();
        for (int i = 0; i < desired.Length; i++)
        {
            // These actors have the existing land gait, not swimming movement.
            // Test the whole roam box, including corners, on the baked surface.
            const float roam = 1.25f;
            bool Safe(Vector2 p)
            {
                if (!IsSpaced(placed, p, 2.7f))
                    return false;
                foreach (var offset in new[] { Vector2.Zero, new Vector2(-roam,-roam),
                    new Vector2(-roam,roam), new Vector2(roam,-roam), new Vector2(roam,roam) })
                    if (!TerritoryPlacement.Walkable(t, p + offset, t.sea_level + .53f,
                        t.sea_level + 3.25f, .88f, .25f))
                        return false;
                return true;
            }
            if (!TerritoryPlacement.TryNear(t, desired[i], 8f, Safe, out var at))
                continue;
            placed.Add(at);
            SpawnWildlife(world, pocket, species[i], names[i], at, at - Vector2.One * roam,
                at + Vector2.One * roam, height[i], .33f, i < 2 ? "hop" : "waddle",
                i == 4 ? 1.05f : 1.9f);
        }
        TerritoryPlacement.Discover(world, pocket, t, ledgeEnd,
            "Tidepool Shelf  •  A quiet view over Shipwreck Cove", WaterInk);
    }

    private static void Howlcrest(WorldEcosystem world, TerrainScene t, Node3D root)
    {
        Vector2 center = new(310, -158), approach = new(288, -146);
        var pocket = TerritoryPlacement.Pocket(root, t, "HowlcrestBorder", center, approach, 18f);
        Vector2[] danger={approach,new(293,-150),new(299,-153),new(304,-157)};
        Vector2[] bypass={approach,new(281,-146),new(274,-151),new(266,-155),new(262,-162)};
        TerritoryPlacement.PutSign(pocket,t,new(290.6f,-148.6f),approach,"Wolves: upper ridge",WolfInk);
        TerritoryPlacement.PutSign(pocket,t,new(284.8f,-144.45f),approach,"Quiet bypass",Ink);
        TerritoryPlacement.GroomTrail(t,danger,1.20f,center,4.8f);
        TerritoryPlacement.GroomTrail(t,bypass,.92f);
        TerritoryPlacement.DirtRibbon(pocket,t,danger,.97f,new Color("ae8b61"));
        TerritoryPlacement.DirtRibbon(pocket,t,bypass,1.02f,new Color("b8a485"));
        TerritoryPlacement.PebbleRoute(pocket,t,danger,new Color("b98963"),hoofprints:false);
        TerritoryPlacement.PebbleRoute(pocket,t,bypass,new Color("c9baa0"),hoofprints:false);
        TerritoryPlacement.WalkRoute(pocket,"in",approach, new Vector2(292,-150), new Vector2(296,-151));
        TerritoryPlacement.WalkRoute(pocket,"danger",danger);
        TerritoryPlacement.WalkRoute(pocket,"bypass",bypass);
        Vector2[] starts = { new(307.5f, -158), new(316.4f, -155) };
        Vector2[][] patrols =
        {
            new Vector2[] { new(306, -160), new(310, -159), new(309, -154) },
            new Vector2[] { new(315, -153), new(318, -156), new(316, -161) },
        };
        Vector2 wood = t.get_webwood_center();
        for (int i = 0; i < starts.Length; i++)
        {
            bool Safe(Vector2 p) => TerritoryPlacement.Walkable(t, p, 35, 81, .89f, .70f) &&
                WorldLandmarks.min_dist_to_world_road(p.X, p.Y, wood) >= 27f;
            if (!TerritoryPlacement.TryNear(t, starts[i], 3.75f, Safe, out var at))
                continue;
            var path = new Godot.Collections.Array();
            foreach (var mark in patrols[i])
                if (TerritoryPlacement.TryNear(t, mark, 2.5f, Safe, out var found))
                    path.Add(found);
            if (path.Count == 0)
                path.Add(at);
            var actor = world._spawn_actor(new GDict
            {
                { "name", "Border Timber Wolf" }, { "category", "mob" }, { "glb", "res://assets/mobs/Wolf.glb" },
                { "faction", (int)LivingActor.Faction.HOSTILE }, { "role", (int)LivingActor.RoleKind.BEAST },
                { "attack_kind", (int)LivingActor.AttackKind.MELEE }, { "pos_xz", at },
                { "tc", at }, { "tr", 4f }, { "lr", 8.5f }, { "aggro", 9f },
                { "bmin", at - new Vector2(5.5f, 5.0f) }, { "bmax", at + new Vector2(5.5f, 5.0f) },
                { "patrol", path }, { "pack", WolfPack }, { "scale", 1.05f },
                { "hp", 95f }, { "dmg", 14f }, { "walk_spd", 2.6f }, { "run_spd", 6.6f },
                { "range", 2.4f }, { "rad", .85f }, { "hp_h", 2.7f },
            });
            if (actor != null)
                actor.SetMeta("expansion_pocket", pocket.Name);
        }
        // Only crossing the optional spur broadcasts an alert. The road and the
        // marked bypass remain outside this footprint and the ordinary wolf leash.
        var breach = new Node3D {
            Name = "WolfTrailThreshold",
            Position = TerritoryPlacement.Ground(t,new(301.4f,-154),.3f),
        };
        var proximity = new Timer { WaitTime = .18, Autostart = true };
        bool inside = false;
        breach.AddChild(proximity);
        proximity.Timeout += () =>
        {
            var player = world.player_slime;
            if (!GodotObject.IsInstanceValid(player) || player.is_dead) { inside = false; return; }
            Vector3 offset = player.GlobalPosition - breach.GlobalPosition;
            bool close = Mathf.Abs(offset.Y) <= 2.1f && offset.X*offset.X + offset.Z*offset.Z <= 5.76f;
            if (close && !inside)
                world.provoke_group(WolfPack,12f);
            inside = close;
        };
        pocket.AddChild(breach);
        TerritoryPlacement.Discover(world, pocket, t, new(296, -150),
            "Howlcrest Border  •  The road is the safe way around", WolfInk);
    }

    private static bool IsSpaced(List<Vector2> points, Vector2 p, float distance)
    {
        foreach (var previous in points)
            if (p.DistanceSquaredTo(previous) < distance * distance)
                return false;
        return true;
    }

    private static void SpawnWildlife(WorldEcosystem world, Node3D pocket, string species,
        string name, Vector2 position, Vector2 min, Vector2 max, float height, float radius, string gait, float pace)
    {
        var actor = world._spawn_actor(new GDict
        {
            { "name", name }, { "category", "animal" }, { "glb", $"res://assets/animals/{species}.glb" },
            { "role", (int)LivingActor.RoleKind.ANIMAL }, { "faction", (int)LivingActor.Faction.NEUTRAL },
            { "pos_xz", position }, { "tc", position }, { "tr", 3.65f }, { "bmin", min }, { "bmax", max },
            { "aggro", 0f }, { "dmg", 0f }, { "hp", height < .8f ? 24f : 60f },
            { "walk_spd", pace }, { "run_spd", height < .8f ? 4.6f : 7f },
            { "target_height", height }, { "rad", radius }, { "hp_h", height + .35f }, { "gait", gait },
        });
        if (actor != null)
            actor.SetMeta("expansion_pocket", pocket.Name);
    }
}
