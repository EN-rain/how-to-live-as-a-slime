using System.Collections.Generic;
using Godot;
using static HowToLiveAsASlime.FieldCraft;
using static HowToLiveAsASlime.TerritoryPlacement;

namespace HowToLiveAsASlime;

/// <summary>
/// Loose windfalls use the same solid, absorption and digestion path as cave
/// crystals. The baskets, buildings, counter stock and route markers do not.
/// The same fruit is handed over at the two existing exchange counters.
/// </summary>
internal sealed class FieldFare
{
    internal enum Crop { Pear, Russet, SaltPlum, Chanterelle, Amber }
    private static readonly StringName Forage = new("wild_food");
    private static readonly Color Stem = new("633a23"), Willow = new("d6a050"),
        Fern = new("467e30"), Spring = new("bdd74d");
    private readonly Dictionary<Crop, ArrayMesh> _models = new();
    private readonly WorldEcosystem _world;
    private readonly SlimeProps _props;
    private readonly TerrainScene _terrain;
    private readonly Node3D _root;

    internal FieldFare(WorldEcosystem world, TerrainScene terrain, Node3D root)
    {
        _props = world.GetNodeOrNull<SlimeProps>("../Ecosystem");
        _terrain = terrain;
        _root = root;
        _world = world;
    }

    // See Make(). Radius and half-height cover the flesh, not a trailing leaf.
    private static (string name, float r, float h, float mass) Size(Crop crop) => crop switch
    {
        Crop.Russet => ("rose apple", .187f,.168f,.058f),
        Crop.Pear => ("honey pear", .184f,.219f,.078f),
        Crop.SaltPlum => ("salt plum", .153f,.157f,.039f),
        Crop.Chanterelle => ("golden chanterelle", .184f,.145f,.047f),
        _ => ("amber", .16f,.20f,.22f)
    };

    private ArrayMesh Model(Crop crop)
    {
        if (_models.TryGetValue(crop, out var item)) return item;
        var f = new FieldCraft();
        Make(f, crop, Vector3.Zero, Vector3.Right);
        return _models[crop] = f.Bake();
    }

    private static void Make(FieldCraft f, Crop crop, Vector3 p, Vector3 right)
    {
        var (_,r,h,_) = Size(crop);
        var u = Vector3.Up;
        var crown = p + u*h;
        switch (crop)
        {
            case Crop.Pear:
                f.Turn(p,right,12,.055f,
                    new Band(-h,0,new("914423")), new(-h,.096f,new("c87114")),
                    new(-.112f,r,new("ee9720")),new(-.018f,.172f,new("fdc243")),
                    new(.111f,.099f,new("ffdc5c"),.016f),new(.197f,.072f,new("d9cb46"),.04f),
                    new(h,0,new("b9932a"),.052f));
                crown += right*.05f;
                break;
            case Crop.Russet:
                f.Turn(p,right,12,.057f,
                    new Band(-h,0,new("7b281a")),new(-h,.081f,new("a42d1a")),
                    new(-.08f,.159f,new("e43a22")),new(.046f,r,new("ff5933")),
                    new(.14f,.15f,new("f94724")),new(h,.081f,new("feb73d")),
                    new(.132f,0,new("aa311e")));
                crown -= u*.036f;
                break;
            case Crop.SaltPlum:
                f.Turn(p,right,10,.045f,
                    new Band(-h,0,new("321738")),new(-.099f,.122f,new("66284f")),
                    new(.018f,r,new("a14279")),new(.106f,.121f,new("e0738e")),
                    new(h,.051f,new("d69eb4")),new(.14f,0,new("9f5288")));
                crown -= u*.022f;
                break;
            case Crop.Chanterelle:
                f.Turn(p,right,11,.22f,
                    new Band(-h,0,new("a35a1e")),new(-h,.054f,new("d98a2e")),
                    new(.012f,.061f,new("ffdf8a"),.011f),new(.061f,.139f,new("f4b131")),
                    new(.109f,r,new("f37a17"),.014f),new(h,.166f,new("ffc238"),.01f),
                    new(.132f,.094f,new("fcac18")),new(.083f,0,new("da5918")));
                return;
            default:
                f.Turn(p,right,6,.23f,new Band(-h,0,new("9b3414")),
                    new(-.094f,r,new("dc6319")),new(.091f,.14f,new("ffc333")),
                    new(h,0,new("ffeb94"),.035f));
                return;
        }
        var tip = crown + u*.117f - right*.039f;
        f.Branch(crown-u*.018f,tip,.018f,.011f,Stem,Willow,5);
        f.Leaf(crown + u*.055f,tip + right*.167f - u*.042f,.068f,.037f,Fern,Spring);
        f.Leaf(crown + u*.06f,tip-right*.13f+right.Cross(u)*.071f,.047f,.013f,Fern,Spring);
    }

    internal void Drop(string id, Crop crop, Vector2 at, float yaw, float lift = 0)
    {
        if (_props == null) return;
        var (name,r,h,mass) = Size(crop);
        Vector3 foot = Ground(_terrain, at, lift);
        if (!foot.IsFinite() || _terrain.is_point_in_cave_cutout(at.X,at.Y) ||
            foot.Y < _terrain.sea_level + .075f) return;
        var m = new MeshInstance3D
        {
            Name = id, Mesh = Model(crop),
            Position = _root.ToLocal(foot + Vector3.Up * h), Rotation = new Vector3(0,yaw,0),
            VisibilityRangeEnd = 46f, VisibilityRangeEndMargin = 3f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On
        };
        m.SetMeta("forage", name);
        m.SetMeta("forage_mass", mass);
        _root.AddChild(m);
        var food = _props.register_external_prop(m,null,SlimeProps.SHAPE_PRISM,
            new Vector3(r,h,r),r,12,mass,true,Forage,false);
        food.food_name = name;
        _world.TrackWindfall(food,foot,r);
    }

    internal void Reward(Slime s, Crop crop, Vector3 source, float volume)
    {
        // Keep the original single exchange payout. The tossed mesh is only
        // the animation; unlike a dropped item, it can never grant mass.
        s.add_volume(volume);
        if (_props == null || s.model == null) return;
        Vector3 start = source + Vector3.Up * .93f;
        _props.spawn_transient_eat_visual(Model(crop),new Transform3D(Basis.Identity,start),s);
        s.Swallow(start,volume);
    }

    internal void Stock()
    {
        if (_props == null) return;
        // Source the physical stall anchors, not the NPC queue behind them.
        var stalls = VillageBuilder.STALL_SPECS;
        if (stalls.Count >= 5)
        {
            Basket("Orchard",stalls[0],Crop.Russet,-1f);
            Basket("Quayside",stalls[4],Crop.SaltPlum,1f);
        }
        // These are at the verge, not auto-pickups on a travel or quest line.
        Drop("GladeApple",Crop.Russet,new(-2.15f,5.45f),1.2f);
        Drop("GladePear",Crop.Pear,new(-.32f,4.75f),-.36f);
        Drop("UnderBirch",Crop.Chanterelle,new(-37.32f,67.48f),1.62f);
        Drop("UnderRoot",Crop.Chanterelle,new(-36.56f,68.07f),-.6f);
        Drop("FarBank",Crop.Pear,new(-34.94f,77.23f),.65f);
        Drop("QuietWay",Crop.Chanterelle,new(283.09f,-147.48f),.28f);
        Drop("PineRidge",Crop.Chanterelle,new(294.5f,-152.91f),1.17f);
        var outwards = new Vector2(1060,2260).Normalized();
        Vector2 tide = WorldLandmarks.shipwreck_cove_xz + new Vector2(-outwards.Y,outwards.X)*15.35f;
        Drop("InTheWrack",Crop.SaltPlum,tide - outwards*5.69f,.48f);
        Drop("ShorePlum",Crop.SaltPlum,tide - outwards*4.72f,-1.2f);
    }

    private void Basket(string tag, Godot.Collections.Dictionary stall, Crop crop, float hand)
    {
        var basePoint = Xz(VillageBuilder.VILLAGE_CENTER) + stall["offset"].AsVector2() * VillageBuilder.V_SCALE;
        var yaw = stall["yaw"].AsSingle();
        var front = new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw));
        var side = new Vector2(front.Y,-front.X) * hand;
        var at = basePoint + front*1.85f + side*1.28f;
        var center = Ground(_terrain,at,.061f);
        _world.TrackHamper(center);
        var f = new FieldCraft(center);
        Color shadow = new("673821"), willow = new("bc7737"), straw = new("f5c478");
        f.Turn(center,Flat(side),14,.041f,
            new Band(-.032f,.29f,shadow),new(.055f,.345f,willow),new(.41f,.45f,willow),
            new(.45f,.46f,straw),new(.47f,.422f,straw),new(.35f,.396f,shadow),
            new(.35f,0,shadow));
        for (int i=0;i<14;i++)
        {
            var dir = Heading(i*Mathf.Tau/14);
            f.Branch(center + dir*.319f,center+Vector3.Up*.429f+dir*.452f,.023f,.017f,shadow,straw,4);
        }
        foreach (float y in new[]{.068f,.126f,.21f,.28f,.37f,.41f})
        {
            float r = .34f + y*.313f;
            f.Turn(center,Flat(side),14,.022f,new Band(y-.015f,r,shadow),
                new(y,r+.01f,straw), new(y+.018f,r-.012f,willow));
        }
        for (int i=0;i<4;i++)
        {
            var dir=Heading(i*1.571f+.65f);
            Make(f,crop,center+dir*.247f+Vector3.Up*(.478f+.036f*(i%2)),dir);
        }
        Make(f,Crop.Pear,center + Vector3.Up*.649f,Flat(front));
        f.Place(_root,tag+"Harvest",52);
        var bin = new StaticBody3D
        {
            Name = tag + "Hamper", CollisionLayer = SlimeMotor.LAYER_OBSTACLES, CollisionMask = 0,
            Position = _root.ToLocal(center + Vector3.Up*.31f)
        };
        bin.AddChild(new CollisionShape3D { Shape = new CylinderShape3D { Radius=.443f,Height=.671f } });
        _root.AddChild(bin);
        Drop(tag+"Windfall",crop,at+front*.84f-side*.25f,yaw,.055f);
        Drop(tag+"WindfallPear",Crop.Pear,at+front*1.57f-side*1.14f,yaw+.6f,.055f);
        Drop(tag+"WindfallFar",crop,at+front*1.89f+side*.89f,yaw-.4f,.055f);
    }
}
