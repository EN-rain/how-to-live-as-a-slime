using System;
using System.Collections.Generic;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;

namespace HowToLiveAsASlime;

/// <summary>Three short optional detours. Population, navigation and combat stay in the existing ecosystem.</summary>
internal static class HumanoidTerritories
{
    private static readonly Color Sage = new("bad593"), Tide = new("aad7dc"), Bone = new("e4bc85");
    private const string Dungeon = "res://assets/dungeon/", Fishing = "res://assets/fishing/";

    internal static void Add(WorldEcosystem world, TerrainScene terrain, Node3D root)
    {
        if (root.HasNode("AlpineRoadCamp")) return;
        var trade = new TerritoryExchanges { Name = "TerritoryExchanges", World = world };

        Camp(world, terrain, root, trade);
        Harbor(world, terrain, root, trade);
        Crypt(world, terrain, root, trade);
    }

    private static Vector2 Safe(TerrainScene t, Vector2 desired, float search, float ymin = .28f) =>
        TerritoryPlacement.TryNear(t, desired, search, p => TerritoryPlacement.Walkable(t, p, ymin, 1500f, .83f, .7f), out var p) ? p : desired;
    private static Vector2 X(Vector3 p) => new(p.X, p.Z);
    private static float Yaw(Vector2 d) => Mathf.Atan2(d.X, d.Y);
    private static LivingActor Find(WorldEcosystem world, string name) => world.actors.Find(a => a.display_name == name);
    private static void SetRoute(WorldEcosystem w, LivingActor actor, List<Vector2> route, bool startHere)
    {
        if (actor == null || route.Count < 2) return;
        actor.patrol_points = route;
        actor.patrol_cursor = 0;
        if (!startHere) return;
        var p = route[0];
        actor.home_xz = actor.territory_center = p;
        actor._path.Clear();
        actor._path_idx = 0;
        actor.GlobalPosition = new Vector3(p.X, w.sample_ground_y(p.X, p.Y, actor.role == LivingActor.RoleKind.FISHERMAN), p.Y);
        actor._last_ground_xz = new Vector2(1e9f, 1e9f);
        actor.ai_state = LivingActor.AIState.SCHEDULE_WORK;
        actor._state_timer = 7.0f;
    }

    private static void Camp(WorldEcosystem w, TerrainScene t, Node3D root, TerritoryExchanges ex)
    {
        var frame = WorldLandmarks.get_closest_road_frame(WorldLandmarks.get_roadside_turnout_candidates()[4], t.get_webwood_center());
        var road = frame["point"].AsVector2(); var axis = frame["tangent"].AsVector2(); var side = frame["normal"].AsVector2();
        var stop = Safe(t,road+side*7.9f+axis*7.5f,2.5f);
        var trail = Safe(t,road+axis*30f+side*5.1f,3);
        var fire = Safe(t,stop-axis*3.9f+side*.80f,1.5f);
        var roadTurn=road+axis*7.8f;
        var lane=roadTurn+side*2.5f;
        var counterFront=stop-side*2.2f;
        var herbRoad=road+axis*30.0f;
        var herbFront=trail-side*1.85f;
        var entry=road-axis*6.9f+side*.35f;
        var pocket = TerritoryPlacement.Pocket(root,t,"AlpineRoadCamp",stop.Lerp(fire,.48f),entry,12);
        Walk(pocket,"in",entry,roadTurn,lane,counterFront);
        Walk(pocket,"errand",counterFront,lane,roadTurn,road+axis*19f,herbRoad,herbFront);
        pocket.AddChild(ex);
        var y = Yaw(-side);
        var counter = Prop(pocket,t,"HerbPannier",Fishing+"crate.glb",stop,.76f,y);
        Prop(pocket,t,"GreenGlass",Dungeon+"bottle_A_green.gltf.glb",stop+axis*.14f,.29f,y,.76f);
        Prop(pocket,t,"AmberGlass",Dungeon+"bottle_B_brown.gltf.glb",stop-axis*.19f,.23f,y,.76f);
        Canopy(pocket,t,stop+side*.68f,axis,side,new Color("788956"),new Color("c4af77"));
        Prop(pocket,t,"PackCrates",Dungeon+"crates_stacked.gltf.glb",Safe(t,stop+axis*2.8f+side*2.25f,1),.95f,y+.16f);
        Prop(pocket,t,"FirewoodBasket",Fishing+"crate.glb",Safe(t,fire-axis*1.4f+side*1.05f,1),.56f,y-.18f);
        CampHearth(pocket,t,road+(side*3.6f)+(axis*2.6f),fire,y);
        Prop(pocket,t,"TrailBasket",Fishing+"crate-bottles.glb",trail,.68f,y);
        TerritoryPlacement.PutSign(pocket,t,trail+axis*.75f,road+axis*26,"HERBS",Sage);
        var sign=road+side*3.0f+axis*.65f;
        TerritoryPlacement.PutSign(pocket,t,sign,entry,"ALPINE",Sage);
        TrimPocketGrass(t,lane,stop,5.8f,1.5f);
        ex.Station(pocket,"HerbCounter",counter.Position,"Herb exchange",Sage);
        ex.Station(pocket,"HerbBasket",TerritoryPlacement.Ground(t,trail),"Herbalist's basket",Sage);
        var herbalist = Find(w,"Foothill Herbalist");
        if (herbalist != null) {
            var loop = new List<Vector2>(herbalist.patrol_points);
            loop.Insert(0,trail+axis*.6f+side*1.35f);
            SetRoute(w, herbalist, loop, true);
        }
        // The original peddler still visits the western road by way of the existing crossroads.
        var peddler = Find(w,"Wandering Peddler");
        if (peddler != null) {
            var tableHome = Safe(t,stop+side*.38f+axis*2.72f,1.25f);
            var approach = road+axis*12f;
            var junction = new Vector2(7,0);
            var western = new List<Vector2>(peddler.patrol_points);
            var loop = new List<Vector2>{tableHome,approach,junction};
            loop.AddRange(western);
            if (western.Count>0) loop.Add(western[0]);
            loop.Add(junction); loop.Add(approach);
            SetRoute(w,peddler,loop,true);
        }
    }

    private static void Harbor(WorldEcosystem w, TerrainScene t, Node3D root, TerritoryExchanges ex)
    {
        var route = w.nav_graph.get_fisherman_route();
        if (route.Count < 8) { GD.PushWarning("Harbor Watch needs the built dock route."); return; }
        var shoreEntry = route[3];
        var sea = (route[5]-route[4]).Normalized();
        var sideways = new Vector2(sea.Y,-sea.X);
        // Keep the courier's work spot and turn inland of the pier throat.
        var dock = Safe(t,shoreEntry-sea*6.5f+sideways*6.3f,4,.13f);
        var ledger = Safe(t,shoreEntry-sea*27.5f+sideways*3.8f,5,.16f);
        var gate = shoreEntry-sea*11.8f;
        var shoreLead=shoreEntry-sea*19.1f-sideways*.6f;
        var angle=(dock-gate).Normalized();
        var dockFront=dock-angle*2.1f;
        var dispatchFront=ledger-sideways*1.85f;
        var pocket = TerritoryPlacement.Pocket(root,t,"SlimebrookHarborWatch",dock.Lerp(shoreEntry,.41f),gate,17);
        Walk(pocket,"in",shoreLead,gate,dockFront);
        Walk(pocket,"errand",dockFront,gate,shoreLead,shoreEntry-sea*25.9f+sideways*.6f,dispatchFront);
        Walk(pocket,"pier",dockFront,gate,shoreEntry-sea*1.9f,shoreEntry+sea*3.8f);
        var y = Yaw(-angle);
        var crate = Prop(pocket,t,"TallyCrate",Fishing+"crate.glb",dock,.74f,y);
        Prop(pocket,t,"TallyWeights",Fishing+"crate-bottles.glb",dock,.25f,y,.74f);
        Prop(pocket,t,"CooperedBarrel",Fishing+"barrel.glb",dock+sideways*1.1f+sea*.4f,.84f,y+.3f);
        Flag(pocket,t,dock-sideways*.35f-sea*.95f,y,new Color("477e89"),new Color("e3cf91"));
        TerritoryPlacement.PutSign(pocket,t,dock-sideways*2.50f+sea*1.20f,shoreLead,"HARBOR",Tide);
        ex.Station(pocket,"WatchTally",crate.Position,"Watch tally",Tide);
        var book = Prop(pocket,t,"CourierScripBox",Fishing+"chest.glb",ledger,.69f,y);
        Flag(pocket,t,ledger+sideways*.65f+sea*.45f,y,new Color("477e89"),new Color("e3cf91"));
        ex.Station(pocket,"DispatchBox",book.Position,"Market dispatch",Tide);
        ex.CoveBearing = Compass(WorldLandmarks.shipwreck_cove_xz-dock);
        var courier = Find(w,"Coastal Courier");
        var gates=w.nav_graph.get_gate_approaches(); var stalls=w.nav_graph.get_stall_spots();
        if(courier!=null && gates.Count>1 && stalls.Count>0) {
            var bay=Safe(t,dock+sideways*.33f+sea*2.22f,1.25f,.11f);
            var market=stalls[0]["pos"].AsVector2()+new Vector2(3.3f,0);
            SetRoute(w,courier,new List<Vector2>{bay,route[2],route[1],route[0],gates[1],market,gates[1],route[0],route[1],route[2]},true);
            Face(courier,dockFront-bay);
            courier.SetMeta("harbor_work_bay",bay);
            pocket.SetMeta("harbor_throat",new Vector2[]{shoreEntry-sea*5f,shoreEntry+sea*3f});
        }
        var fisher=Find(w,"Harbor Fisherman");
        if(fisher!=null && fisher.patrol_points.Count>1) {
            // Work across the wider seaward platform; no long stops on the 2.5 m central pier.
            var post=route[5]+sideways*1.70f+sea*.6f;
            var bench=route[5]+sideways*1.70f+sea*1.5f;
            SetRoute(w,fisher,new List<Vector2>{post,bench},true);
            Face(fisher,sea);
        }
    }

    private static string Compass(Vector2 vec)
    {
        string[] names = {"north","northeast","east","southeast","south","southwest","west","northwest"};
        return names[((int)Mathf.Round(Mathf.Atan2(vec.X,-vec.Y)/(Mathf.Pi/4))+8)%8];
    }

    private static void Crypt(WorldEcosystem w, TerrainScene t, Node3D root, TerritoryExchanges ex)
    {
        var web=t.get_webwood_center();
        var target=new Vector2(-788,366);
        bool Valid(Vector2 p) {
            if(WorldLandmarks.min_dist_to_world_road(p.X,p.Y,web)<18 || !TerritoryPlacement.Walkable(t,p,.3f,220,.87f,.55f)) return false;
            foreach(var delta in new[]{new Vector2(2,2),new Vector2(-2,2),new Vector2(2,-2),new Vector2(-2,-2)})
                if(!TerritoryPlacement.Walkable(t,p+delta,.3f,220,.82f,.65f)) return false;
            return true;
        }
        if(!TerritoryPlacement.TryNear(t,target,20,Valid,out var den)) {
            GD.PushWarning("Crypt outpost: no suitable spur near forecourt."); return;
        }
        var frame=WorldLandmarks.get_closest_road_frame(den,web);
        var road=frame["point"].AsVector2(); var roadAxis=frame["tangent"].AsVector2();
        var back=(den-road).Normalized(); var right=new Vector2(back.Y,-back.X); var y=Yaw(-back);
        var entrance=road.Lerp(den,.48f);
        var pocket=TerritoryPlacement.Pocket(root,t,"SkeletonCryptOutpost",den+back*1.1f,road+back*1.3f,13);
        Walk(pocket,"in",road+back*1.3f,entrance,den-back*2.0f,den+back*1.1f);
        Walk(pocket,"bypass",road-roadAxis*14f,road,road+roadAxis*14f);
        TrimPocketGrass(t,road,den+back*.8f,8.3f,2.35f);
        TerritoryPlacement.PutSign(pocket,t,entrance+right*1.45f,road,"WARDENS",Bone);
        var stone=new Color("797062");
        TerritoryPlacement.PebbleRoute(pocket,t,new[]{road.Lerp(den,.15f),entrance,den-back*3f},stone,false);
        Vector2 Panel(float span,float inset) => den+right*span+back*inset;
        var cache=Safe(t,Panel(0,3.15f),1);
        Prop(pocket,t,"CacheStep",Dungeon+"floor_tile_small_broken_A.gltf.glb",cache,.16f,y,-.02f,new(1.7f,1.35f));
        var ch=Prop(pocket,t,"ForgottenCache",Dungeon+"chest.glb",cache,.85f,y,.125f);
        // A broken three-sided recess, deliberately open at the road-facing side.
        Prop(pocket,t,"BackWall",Dungeon+"wall_cracked.gltf.glb",Panel(0,4.4f),1.47f,y,-.095f,new(3.20f,.67f));
        Prop(pocket,t,"WallLeft",Dungeon+"wall_broken.gltf.glb",Panel(-2.35f,4.38f),1.22f,y,-.095f,new(1.64f,.66f));
        Prop(pocket,t,"WallRight",Dungeon+"wall_broken.gltf.glb",Panel(2.35f,4.38f),1.19f,y+.035f,-.095f,new(1.65f,.66f));
        Prop(pocket,t,"ReturnLeft",Dungeon+"wall_cracked.gltf.glb",Panel(-3.12f,3.22f),1.21f,y+Mathf.Pi*.5f,-.075f,new(2.25f,.70f));
        Prop(pocket,t,"ReturnRight",Dungeon+"wall_broken.gltf.glb",Panel(3.12f,3.33f),1.04f,y-Mathf.Pi*.5f,-.075f,new(2.05f,.70f));
        Prop(pocket,t,"RuinedJambLeft",Dungeon+"pillar_decorated.gltf.glb",Panel(-3.14f,2.15f),1.51f,y,-.07f);
        Prop(pocket,t,"RuinedJambRight",Dungeon+"pillar_decorated.gltf.glb",Panel(3.14f,2.27f),1.39f,y,-.07f);
        Prop(pocket,t,"TumbledBlocks",Dungeon+"rubble_half.gltf.glb",Panel(-2.92f,1.25f),.35f,y+.4f,-.025f);
        Prop(pocket,t,"SpurFlagstone",Dungeon+"floor_tile_small_broken_B.gltf.glb",Panel(.0f,-4.8f),.12f,y,-.05f,new(1.32f,.70f));
        ex.Station(pocket,"CryptCache",ch.Position,"Warden's cache",Bone);
        TerritoryPlacement.Discover(w,pocket,t,entrance,"Two wardens guard the amber. Opening their cache will wake them; the main road is safe.",Bone);
        for(int i=0;i<2;i++) {
            bool bow=i==1;
            var at=Safe(t,den+(bow?right*3.9f+back*.35f:-right*2.6f-back*2.6f),2);
            var other=Safe(t,at+back*(bow?-1.6f:1.7f),1.5f);
            var actor=w._spawn_actor(new GDict{
                ["name"]=bow?"Spur Marksman":"Spur Warden",["category"]="mob",
                ["glb"]="res://assets/mobs/"+(bow?"Skeleton_Rogue.glb":"Skeleton_Warrior.glb"),["scale"]=1.26f,
                ["eq_r"]="res://assets/mobs/"+(bow?"Skeleton_Crossbow.gltf":"Skeleton_Blade.gltf"),
                ["eq_l"]=bow?"":"res://assets/mobs/Skeleton_Shield_Large_A.gltf",
                ["role"]=(int)LivingActor.RoleKind.RAIDER,["faction"]=(int)LivingActor.Faction.HOSTILE,
                ["attack_kind"]=(int)(bow?LivingActor.AttackKind.RANGED_BOW:LivingActor.AttackKind.MELEE),
                ["pos_xz"]=at,["tc"]=den,["tr"]=4f,["lr"]=7.5f,["bmin"]=den-new Vector2(6,6),["bmax"]=den+new Vector2(6,6),
                ["aggro"]=8f,["range"]=bow?5.1f:1.85f,["hp"]=bow?45f:55f,["dmg"]=bow?6f:8f,["cd"]=2.1f,
                ["walk_spd"]=1.65f,["run_spd"]=3.3f,["pack"]="forecourt_spur",["patrol"]=new GArray{at,other},["yaw"]=y
            });
            if(actor!=null) actor.SetMeta("territory_guard","SkeletonCryptOutpost");
        }
    }

    // Regional and recentered grass are instanced in separate 32 m chunks. Preserve every original tuft
    // outside this one worn path. Update only intersecting chunks when constructed, not every frame.
    private static void TrimPocketGrass(TerrainScene terrain,Vector2 start,Vector2 den,float apron,float pathWidth)
    {
        Vector2 lo=new(Mathf.Min(start.X,den.X)-11,Mathf.Min(start.Y,den.Y)-11);
        Vector2 hi=new(Mathf.Max(start.X,den.X)+11,Mathf.Max(start.Y,den.Y)+11);
        Vector2 travel=den-start;
        float len2=travel.LengthSquared();
        void Trim(Node n) {
            if(n is not MultiMeshInstance3D chunk || chunk.Multimesh is not MultiMesh mm || mm.InstanceCount<=0) return;
            var box=chunk.CustomAabb;
            var first=chunk.Position+box.Position; var last=first+box.Size;
            if(last.X<lo.X || first.X>hi.X || last.Z<lo.Y || first.Z>hi.Y) return;
            // Bulk transfer the affected chunk once. Float-packed 3D transforms are three four-float rows.
            var buffer=mm.Buffer;int stride=12+(mm.UseColors?4:0)+(mm.UseCustomData?4:0);
            if(buffer==null || buffer.Length!=mm.InstanceCount*stride) return;
            bool touched=false;
            for(int k=0;k<buffer.Length;k+=stride) {
                Vector2 p=new(chunk.Position.X+buffer[k+3],chunk.Position.Z+buffer[k+11]);
                float u=Mathf.Clamp((p-start).Dot(travel)/Mathf.Max(.001f,len2),0,1);
                float trail=p.DistanceTo(start+travel*u)-pathWidth;
                float rim=p.DistanceTo(den)-apron+.40f*Mathf.Sin(p.X*.95f+p.Y*.21f);
                float edge=Mathf.Min(trail,rim);
                if(edge>=2.0f)continue;
                float h=Mathf.Lerp(.055f,1f,Mathf.SmoothStep(0,2,edge));
                buffer[k+1]*=h;buffer[k+5]*=h;buffer[k+9]*=h;
                touched=true;
            }
            if(touched)mm.Buffer=buffer;
        }
        foreach(var name in new[]{"Grass","GrassWispy"}) {
            var holder=terrain.GetNodeOrNull<Node3D>(name);
            if(holder==null)continue;
            foreach(var c in holder.GetChildren())Trim(c);
            holder.ChildEnteredTree+=Trim;
        }
    }

    // Fit an existing artist-made prop by its actual final hierarchy, not an assumed asset-unit scale.
    private static Node3D Prop(Node3D pocket,TerrainScene terrain,string name,string path,Vector2 at,float height,float yaw,float lift=0,Vector2 footprint=default)
    {
        var pivot=new Node3D{Name=name,Position=TerritoryPlacement.Ground(terrain,at,lift),Rotation=new(0,yaw,0)};
        pocket.AddChild(pivot);
        var model=GD.Load<PackedScene>(path)?.Instantiate<Node3D>();
        if(model==null){GD.PushWarning("Missing territory prop: "+path);return pivot;}
        var wrapper=new Node3D(); pivot.AddChild(wrapper);wrapper.AddChild(model);
        Aabb? box=null;
        void Measure(Node3D n,Transform3D basis) {
            var tx=basis*n.Transform;
            if(n is MeshInstance3D m && m.Mesh!=null){
                var a=tx*m.GetAabb(); box=box.HasValue?box.Value.Merge(a):a;
                m.VisibilityRangeEnd=105; m.VisibilityRangeEndMargin=9;
            }
            foreach(Node child in n.GetChildren()) if(child is Node3D c) Measure(c,tx);
        }
        Measure(model,Transform3D.Identity);
        if(box.HasValue && box.Value.Size.Y>.001f){
            var b=box.Value; var scale=height/b.Size.Y;
            var component=new Vector3(footprint.X>.001f?footprint.X/Mathf.Max(.001f,b.Size.X):scale,scale,footprint.Y>.001f?footprint.Y/Mathf.Max(.001f,b.Size.Z):scale);
            wrapper.Scale=component;
            wrapper.Position=-new Vector3(b.GetCenter().X,b.Position.Y,b.GetCenter().Z)*component;
            // Fit actual solid objects; decorations, cloth and open broken masonry keep their silhouettes passable.
            if (name is "HerbPannier" or "TrailBasket" or "TallyCrate" or "CooperedBarrel" or "CourierScripBox" or "ForgottenCache" or "PackCrates" or "FirewoodBasket" or "BackWall" or "WallLeft" or "WallRight" or "ReturnLeft" or "ReturnRight" or "RuinedJambLeft" or "RuinedJambRight") {
                var solids=pocket.GetNodeOrNull<StaticBody3D>("SolidProps");
                if(solids==null){solids=new StaticBody3D {Name="SolidProps",CollisionLayer=SlimeMotor.LAYER_OBSTACLES,CollisionMask=0};pocket.AddChild(solids);}
                Vector3 sz=b.Size*component;
                var shape=new BoxShape3D{Size=new Vector3(sz.X*.86f,sz.Y*.91f,sz.Z*.86f)};
                solids.AddChild(new CollisionShape3D{Name=name+"Solid",Shape=shape,Position=pivot.Position+Vector3.Up*(shape.Size.Y*.5f),Rotation=pivot.Rotation});
            }
        }
        return pivot;
    }

    private static void Walk(Node3D pocket,string kind,params Vector2[] route) =>
        pocket.SetMeta("territory_walk_"+kind,Variant.From(route));

    private static void Face(LivingActor actor,Vector2 facing)
    {
        float y=Yaw(facing);
        actor.Rotation=actor.Rotation with{Y=y};
        actor.facing_hint_yaw=y;
        actor.has_facing_hint=true;
    }

    private static void CampHearth(Node3D pocket,TerrainScene t,Vector2 oldEmber,Vector2 center,float yaw)
    {
        var old=t.GetNodeOrNull<Node3D>("CozyBiomes/RoadsidePOIs/RoadsidePOI_4");
        // Reuse the tiny existing torch effect and light, but as a fire within the shelter's lay-by.
        bool reused=false;
        if(old!=null) {
            foreach(Node child in old.GetChildren()) {
                if(child is not Node3D item || X(item.GlobalPosition).DistanceSquaredTo(oldEmber)>.36f) continue;
                if(item is not OmniLight3D && !item.Name.ToString().StartsWith("FireVFX_",StringComparison.Ordinal)) continue;
                item.Reparent(pocket,true);
                if(item is OmniLight3D lamp){lamp.Position=TerritoryPlacement.Ground(t,center,.82f);lamp.OmniRange=9;}
                else {item.Position=TerritoryPlacement.Ground(t,center,.23f);item.Scale=Vector3.One*.54f;reused=true;}
            }
        }
        // The original torch generator also leaves a cylinder in the global collider group.
        // Move just the verified one at this authored editor marker.
        var colliders=t.GetNodeOrNull<StaticBody3D>("CozyBiomes/CozyBiomesColliders");
        if(colliders!=null) {
            foreach(Node child in colliders.GetChildren()) {
                if(child is not CollisionShape3D shape || shape.Shape is not CylinderShape3D cylinder ||
                   Mathf.Abs(cylinder.Radius-.22f)>.01f || Mathf.Abs(cylinder.Height-1.6f)>.01f ||
                   X(shape.GlobalPosition).DistanceSquaredTo(oldEmber)>.025f) continue;
                shape.GlobalPosition=TerritoryPlacement.Ground(t,center,.24f);
                shape.Shape=new CylinderShape3D {Radius=.54f,Height=.48f};
                break;
            }
        }
        for(int i=0;i<7;i++) {
            Vector2 offset=Vector2.FromAngle((i+.19f)*Mathf.Tau/7f)*(.73f+.03f*(i%2));
            Prop(pocket,t,"HearthStone"+i,"res://assets/nature/Rock_Medium_1.gltf",center+offset,.22f+.05f*(i%3),yaw+i*.78f,-.07f,new(.42f,.36f));
        }
        for(int i=0;i<2;i++) {
            var wood=new MeshInstance3D{ Name="HearthLog"+i, Mesh=new CylinderMesh{Height=1.05f,TopRadius=.091f,BottomRadius=.103f,RadialSegments=7,Material=Timber},
                Position=TerritoryPlacement.Ground(t,center,.11f+i*.09f),Rotation=new(0,yaw+i*1.48f,1.38f),VisibilityRangeEnd=60f };
            pocket.AddChild(wood);
        }
        if(!reused) CavePropFX.attach_torch_fire(pocket,TerritoryPlacement.Ground(t,center,.23f),45821,.54f);
    }

    private static readonly StandardMaterial3D Timber = new(){AlbedoColor=new Color("66523a"),Roughness=.95f};
    private static void Piece(Node3D node, Vector3 position, Vector3 size, Material mat, float pitch=0) =>
        node.AddChild(new MeshInstance3D { Position=position, Rotation=new(pitch,0,0), Mesh=new BoxMesh{Size=size,Material=mat},
            VisibilityRangeEnd=85,VisibilityRangeEndMargin=8 });
    private static StandardMaterial3D Paint(Color c) => new(){AlbedoColor=c,Roughness=.95f};
    private static void Canopy(Node3D node,TerrainScene t,Vector2 at,Vector2 axis,Vector2 side,Color a,Color b)
    {
        var rack=new Node3D{Name="HerbalistsCanvas",Position=TerritoryPlacement.Ground(t,at),Rotation=new(0,Yaw(side),0)};
        node.AddChild(rack);
        // Uprights are based on their individual ground samples rather than assuming a level shoulder.
        for(int u=-1;u<=1;u+=2) for(int v=-1;v<=1;v+=2){
            var local=new Vector3(u*1.28f,0,v*.75f);
            var ground=TerritoryPlacement.Ground(t,X(rack.ToGlobal(local))).Y-rack.GlobalPosition.Y;
            float high=v==-1?2.16f:2.38f;
            Piece(rack,new(local.X,(ground+high)*.5f-.06f,local.Z),new(.095f,high-ground+.12f,.095f),Timber);
        }
        var m1=Paint(a);var m2=Paint(b);
        for(int i=0;i<5;i++) Piece(rack,new((i-2)*.58f,2.27f,0),new(.582f,.06f,1.89f),i==1||i==3?m2:m1,-.145f);
    }
    private static void Flag(Node3D pocket,TerrainScene t,Vector2 at,float yaw,Color c,Color edge)
    {
        var flag=new Node3D{Name="TideMarker",Position=TerritoryPlacement.Ground(t,at),Rotation=new(0,yaw,0)};
        pocket.AddChild(flag);Piece(flag,new(0,.98f,0),new(.11f,2.14f,.11f),Timber);
        var a=Paint(c);var b=Paint(edge);
        Piece(flag,new(.27f,1.72f,0),new(.48f,.40f,.035f),a);
        Piece(flag,new(.43f,1.72f,.001f),new(.11f,.40f,.04f),b);
    }
}
