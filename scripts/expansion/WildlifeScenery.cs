using System;
using Godot;
using static HowToLiveAsASlime.FieldCraft;
using static HowToLiveAsASlime.TerritoryPlacement;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

/// <summary>Small, physical landscape features; existing terrain, beach, and water stay intact.</summary>
internal static class WildlifeScenery
{
    // A turf bank split by a worn animal path. The tunnel floor belongs to
    // the meadow, and its two mouths are genuinely open, not painted on.
    internal static void Burrow(Node3D pocket, TerrainScene terrain, Vector2 center, Vector2 axis)
    {
        var parent = new Node3D { Name = "WalkThroughBurrow" };
        pocket.AddChild(parent);
        Vector2 side = new(-axis.Y,axis.X);
        Vector3 u = Vector3.Up, left = Flat(side), back = Flat(axis);
        Vector3 origin = Ground(terrain, center);
        Vector3 At(float x,float z,float y=0f) => Ground(terrain, center+axis*z+side*x,y);
        var earth = new FieldCraft(origin);
        var detail = new FieldCraft(origin);
        const int sections = 12, rows = 8;
        var top = new Vector3[rows+1,sections+1];
        var bore = new Vector3[rows+1,sections+1];
        var grass = new Color[rows+1,sections+1];
        Color shade=new("4a3327"), soil=new("875232"), clay=new("af7342");
        Color deep=new("245038"), moss=new("608930"), green=new("9db638"), straw=new("ecd170");
        for (int j=0;j<=rows;j++)
        {
            float t = j/(float)rows;
            float hump = Mathf.Sin(Mathf.Pi*t);
            float z = Mathf.Lerp(-2.88f,2.88f,t);
            for (int i=0;i<=sections;i++)
            {
                float a = Mathf.Pi*i/sections;
                float h = Mathf.Sin(a), s = Mathf.Cos(a);
                float shoulder = 3.51f + .56f*hump + .34f*s + .16f*Mathf.Sin(1.17f*j+a*1.36f);
                // The left root cellar stands taller than the windward lip.
                float relief = (2.29f+.55f*hump+.53f*s+.125f*Mathf.Sin(3*a+j*.73f))*h;
                float run = z * (1f + .25f*Mathf.Abs(s)) + .13f*Mathf.Sin(i*2.24f+j);
                top[j,i] = At(s*shoulder,run,relief-.17f);
                bore[j,i] = At(1.24f*s,z,1.75f*h-.10f+.045f*h*Mathf.Sin(j+a));
                var tuft = moss.Lerp(green,Mathf.Clamp(.15f+h*.51f+.22f*Mathf.Sin(i*1.89f-j*.73f),0f,1f));
                grass[j,i] = deep.Lerp(tuft,.33f+.67f*h);
            }
        }
        for (int j=0;j<rows;j++)
        for (int i=0;i<sections;i++)
        {
            earth.Quad(top[j,i],top[j,i+1],top[j+1,i+1],top[j+1,i],grass[j,i],grass[j,i+1]);
            float glow = Mathf.Abs(j-3.5f)/3.5f;
            Color wall=shade.Lerp(soil,.54f*glow);
            earth.Quad(bore[j,i],bore[j+1,i],bore[j+1,i+1],bore[j,i+1],wall,wall.Darkened(.055f*(i%3)));
            if (i%2==0 && j%2==0)
                detail.Fans(top[j,i]-u*.085f,.24f+.12f*((i+j)%3),i*.53f+j,deep,green,5);
        }
        foreach (int j in new[]{0,rows})
        {
            float face=j==0?-1f:1f;
            Vector3 Apron(int i) => top[j,i].Lerp(bore[j,i],.24f+.065f*Mathf.Sin(i*2.76f)) +
                                   back*(face*.095f);
            for (int i=0;i<sections;i++)
            {
                Vector3 a=Apron(i),b=Apron(i+1);
                earth.Quad(bore[j,i],a,b,bore[j,i+1],soil.Darkened(.32f),clay.Darkened(.076f*(i%3)));
                earth.Quad(a,top[j,i],top[j,i+1],b,deep,grass[j,i]);
                var start=top[j,i].Lerp(top[j,i+1],.46f);
                detail.Fans(start-u*.07f,.24f+.12f*(i%3),i,deep,green);
                // Short, folded leaves break the cut edge without hanging down
                // into a jump or acting as an invisible wall in the tunnel.
                for (int k=0;k<4;k++)
                {
                    Vector3 from = a.Lerp(b,(k+.22f)*.25f) + back*face*.035f;
                    float len = .13f+.13f*(.5f+.5f*Mathf.Sin(1.7f*i+k));
                    detail.Leaf(from+u*.06f,from+back*face*.092f-u*len+left*.065f,
                         .06f,.025f,deep,k==1?green:moss);
                }
            }
            // An old root follows the inside rim. Smaller forks taper into the
            // bank rather than projecting sideways across the path.
            Vector3 Rim(int i) => bore[j,i].Lerp(Apron(i),.22f)+back*face*.09f;
            for (int i=0;i<sections;i++)
                detail.Branch(Rim(i),Rim(i+1),.105f+.021f*Mathf.Sin(i),.113f,shade,soil,7,i*.21f);
            foreach (int i in new[]{2,3,8,10})
                detail.Branch(Rim(i),Apron(i+(i<6?-1:1)),.076f,.018f,soil,shade,6);
        }
        PhysicalMesh(parent,"EarthAndRootShell",earth.Bake(),null,origin);

        // Pollarded hazel cut on a slant, with one live shoot over the mouth.
        Vector3 stump=top[2,4]-.17f*u;
        Vector3 crown=stump+left*.32f+u*1.51f;
        detail.Branch(stump,crown,.51f,.333f,new("51301d"),new("90532d"),10);
        detail.Branch(crown,crown+u*.041f,.335f,.315f,new("ba7741"),new("e4a964"),10);
        detail.Branch(crown+u*.041f,crown+u*.045f,.226f,.225f,new("c87a3d"),new("ae6038"),9);
        detail.Branch(stump+u*.61f,crown-left*.92f+u*.31f,.17f,.073f,shade,soil);
        detail.Branch(crown-left*.92f+u*.31f,crown-left*1.23f+u*.79f,.083f,.021f,soil,clay);
        detail.Branch(crown-left*.85f+u*.24f,crown-left*1.36f+u*.36f,.067f,.018f,soil,clay);
        Vector3 bud=crown-left*1.23f+u*.79f;
        detail.Fans(bud,.43f,.8f,deep,green,5);
        detail.Fans(crown-left*1.36f+u*.36f,.32f,1.4f,moss,green,4);
        foreach (int i in new[]{1,3,6})
        {
            Vector3 elbow = top[1,i]+u*.03f;
            detail.Branch(stump+u*.51f,elbow,.21f,.13f,soil,shade,7);
            detail.Branch(elbow,top[0,i]-u*.03f,.14f,.025f,shade,soil,6);
        }
        for (int i=0;i<4;i++)
        {
            var at = stump + u*(.45f+.19f*i) + left*(.24f*i-.27f) - back*.284f;
            Bracket(detail, at, left, .32f-.029f*i);
        }
        SolidLog(parent,"HazelStump",stump,crown,.39f);

        // Asymmetric flowering stand, tall on the rooted side and sparse where
        // deer cross the opening. Each spray shares the same field brush.
        foreach (var p in new[]{At(3.11f,-3.34f),At(2.43f,-3.64f),At(1.96f,-3.88f),
            At(-2.43f,-3.89f),At(-3.21f,-3.49f),At(-3.65f,-3.29f),top[0,3],top[0,8],top[2,6]})
        {
            detail.Fans(p-u*.05f,.65f,p.X,deep,green,10);
            Daisies(detail,p,.69f+.23f*Mathf.Cos(p.X*4f),p.Z,straw);
        }
        detail.Place(parent,"HazelAndWoodSorrel");
        parent.SetMeta("walk_clear_width_m",2.48f);
    }

    private static void Daisies(FieldCraft f,Vector3 at,float height,float a,Color heart)
    {
        for (int i=0;i<4;i++)
        {
            var dir=Heading(a+i*2.42f);
            var basePoint=at+dir*.12f;
            var flower=basePoint+(Vector3.Up*(1f-i*.117f)+dir*.24f)*height;
            f.Branch(basePoint,flower,.017f,.009f,new("49692d"),new("a6bb43"),4);
            var ink=i==2?new Color("ffe98d"):new Color("fff5d9");
            for(int k=0;k<6;k++)
            {
                Vector3 d=Heading(a+k*Mathf.Tau/6);
                f.Leaf(flower,flower+d*.116f+Vector3.Up*.038f,.044f,.009f,new("f6cd6d"),ink);
            }
            f.Branch(flower,flower+Vector3.Up*.042f,.049f,.031f,new("ad4f15"),heart,6);
        }
    }

    private static void Bracket(FieldCraft f, Vector3 p,Vector3 tangent,float size)
    {
        f.Turn(p,tangent,9,.18f,new Band(-size*.36f,0,new("944524")),
            new(-size*.05f,size,new("fff0b6"),0,.78f),new(size*.11f,size*.97f,new("f09722"),0,.75f),
            new(size*.29f,size*.47f,new("b75016"),0,.75f),new(size*.31f,0,new("913819")));
    }

    private static void SolidLog(Node3D parent, string id, Vector3 from,Vector3 to,float radius)
    {
        var body=new StaticBody3D
        {
            Name=id, CollisionLayer=SlimeMotor.LAYER_OBSTACLES, CollisionMask=0,
            Position=parent.ToLocal(from.Lerp(to,.5f)),
            Quaternion=new Quaternion(Vector3.Up,(to-from).Normalized())
        };
        body.AddChild(new CollisionShape3D{ Shape=new CylinderShape3D {Height=from.DistanceTo(to),Radius=radius} });
        parent.AddChild(body);
    }

    // The split cedar is the fork's silhouette. Its deep scars face the
    // downhill approach; earthen claw marks lead into the den, not the bypass.
    internal static void Ridge(Node3D parent,TerrainScene terrain,Vector2 approach,Vector2 next)
    {
        Vector2 up=(next-approach).Normalized();
        Vector2 verge=new(-up.Y,up.X);
        Vector3 forward=Flat(up), east=Flat(verge), u=Vector3.Up;
        Vector3 At(float run,float span,float lift=0f) => Ground(terrain,approach+up*run+verge*span,lift);
        Vector3 root = At(7.12f,-2.93f,-.12f);
        var f=new FieldCraft(root);
        Color dark=new("392620"), bark=new("623927"), split=new("d09256");
        Color shade=new("283631"), slate=new("525855"), pale=new("adbaa1");
        Color fir=new("284f3a"), tip=new("718542"), berry=new("bf3421");
        var hip=root + u*1.25f + east*.175f;
        var notch=hip+u*1.65f-east*.22f;
        var fork=notch+u*1.26f+east*.42f;
        f.Branch(root,hip,.74f,.49f,dark,bark,10);
        f.Branch(hip,notch,.53f,.392f,bark,dark,10);
        f.Branch(notch,fork,.397f,.233f,dark,bark,9);
        f.Branch(fork,fork + u*.76f - east*.086f,.205f,.016f,split,new("f0cd83"),5);
        f.Branch(fork-east*.15f,fork+u*.46f-east*.248f,.113f,.009f,bark,split,5);
        f.Branch(fork+east*.13f,fork+u*.39f+east*.146f,.12f,.016f,bark,split,6);
        var limb=notch+east*1.58f+u*.34f;
        f.Branch(notch-u*.25f,limb,.31f,.172f,dark,bark);
        f.Branch(limb,limb+east*.76f+u*.72f,.179f,.062f,bark,split);
        f.Branch(limb,limb-east*.20f+u*.72f,.108f,.021f,bark,split);
        f.Branch(hip+u*.64f,hip-east*1.03f+u*1.03f,.225f,.096f,bark,split,7);
        for (int i=-1;i<=1;i++)
        {
            // Fresh pale cuts cross the bark, following its taper.
            var a = hip - forward*.53f + east*(i*.122f) - u*.39f;
            var b = hip - forward*.51f + east*(i*.122f+.068f)+u*(.39f+.058f*i);
            f.Branch(a,b,.016f,.044f,new("dc6a28"),new("ffd68e"),4);
            f.Branch(b,b+u*.15f+east*.041f,.041f,.001f,split,split,4);
        }
        SolidLog(parent,"CedarTrunk",root,notch,.525f);
        SolidLog(parent,"CedarCrown",notch,fork,.296f);
        SolidLog(parent,"CedarBough",notch,limb,.234f);
        foreach (var (s,l) in new[]{(5.18f,-3.74f),(5.87f,-1.71f),(7.93f,-2.18f),(9.03f,-3.58f)})
        {
            var p=At(s,l,-.02f);
            var elbow=root.Lerp(p,.66f)+u*.224f;
            f.Branch(root+u*.68f,elbow,.287f,.144f,bark,dark);
            f.Branch(elbow,p,.164f,.04f,dark,bark);
            f.Fans(p,.69f,l,fir,tip,9);
        }
        int index=0;
        // Bent, striated slate fins point toward the uphill pack instead of a
        // repeated ring of the same boulder asset.
        foreach(var (s,l,h) in new[]{(6.35f,-4.23f,1.27f),(5.21f,-3.10f,.92f),
            (5.64f,-2.52f,.54f),(10.16f,2.80f,1.54f),(9.92f,2.04f,.89f),(9.12f,2.53f,.68f)})
        {
            var p=At(s,l);
            f.Turn(p,forward,7,.21f,new Band(-.22f,.88f*h,shade,0,.61f),
                new(.35f*h,.87f*h,slate,.133f,.48f),new(.81f*h,.49f*h,slate,.32f,.52f),
                new(h,.37f*h,pale,.43f,.58f),new(h*1.02f,0,pale,.55f));
            if(h>.7f) SolidLog(parent,"Stone"+index,p,p+u*h*.91f+forward*.43f,h*.408f);
            f.Fans(p-east*.38f,.57f,index++,fir,tip,8);
        }
        foreach(var p in new[]{At(4.35f,-2.32f),At(7.8f,-2.12f),At(9.32f,1.85f)})
        {
            f.Fans(p,.72f,p.X,fir,tip,13);
            for (int i=0;i<5;i++)
            {
                Vector3 seed=p+u*(.34f+.08f*i)+Heading(i*2.4f)*.23f;
                f.Branch(p,seed,.011f,.009f,bark,fir,4);
                f.Turn(seed,forward,6,.04f,new Band(-.073f,0,dark),new(0,.072f,berry),
                    new(.046f,.051f,new("e75c23")),new(.058f,0,new("ffb561")));
            }
        }
        f.Place(parent,"SplitCedarAndSlate",88);
    }

    internal static void TideShelter(Node3D pocket,TerrainScene terrain,Vector2 center,Vector2 outward,
        Vector2 ledgeStart,Vector2 ledgeEnd)
    {
        var parent=new Node3D {Name="ShelteredTidalPool"};
        pocket.AddChild(parent);
        Vector2 tangent=new(-outward.Y,outward.X);
        var coolRock=CavePropFX.make_rock_shader_mat(new GDict
        {
            {"warm_tint",new Color("a39375")},{"cool_tint",new Color("6f7974")},
            {"moss_tint",new Color("56765a")},{"meadow_blend",0f}
        });
        // Shelters natural, simulated ocean shallows; two breaks leave it connected
        // to the water and to the beach. No decorative fake water volume.
        Vector2[] crescent=
        {
            new(-4.44f,1.1f),new(-3.74f,2.9f),new(-2.46f,4.18f),new(-1.25f,4.47f),
            new(1.69f,4.67f),new(3.18f,3.38f),new(3.95f,2.5f),new(5.12f,.94f)
        };
        float[] heights={.49f,1.12f,1.88f,.61f,.33f,.84f,1.23f,.41f};
        float[] widths={.93f,1.29f,1.54f,.84f,.92f,.89f,1.32f,.79f};
        for(int i=0;i<crescent.Length;i++)
        {
            Vector2 q=crescent[i], p=center+tangent*q.X+outward*q.Y;
            Vector3 ground=TerritoryPlacement.Ground(terrain,p);
            float rockHeight=heights[i];
            // Submerged foot holds the outcropping to the seabed.
            float floor=Mathf.Min(ground.Y,terrain.sea_level-.05f);
            float top=terrain.sea_level + rockHeight;
            float radiusY=(top-floor)*.58f;
            var rock=CavePropFX.spawn_fractured_boulder(parent,new Vector3(p.X,top-radiusY,p.Y),
                new Vector3(widths[i],radiusY,widths[i]*.91f),coolRock,82+i,true);
            rock.Name="ShelterRock"+i;
        }
        RockRamp(parent,terrain,ledgeStart,ledgeEnd,coolRock);
        Wrack(parent,terrain,center,outward);
        parent.SetMeta("pool_center",new Vector3(center.X,terrain.sea_level,center.Y));
    }

    private static void Wrack(Node3D parent,TerrainScene t,Vector2 pool,Vector2 outwards)
    {
        // Everything here belongs to the same current. Spar, hull ribs and
        // stranded reeds lean down the beach, clear of the pocket's wade line.
        var along = new Vector2(-outwards.Y,outwards.X);
        var n = Flat(outwards); var r=Flat(along); var u=Vector3.Up;
        Vector3 Shore(float x,float z,float lift=0) =>
            Ground(t,pool+along*(x-23f)+outwards*(z-3.4f),lift);
        var basePoint = Shore(15.8f,-1.1f);
        var f = new FieldCraft(basePoint);
        Color wet=new("52413e"), salt=new("b08758"), light=new("e3bb7e");
        Color shade=new("285946"), rush=new("96ad4c"), sand=new("dfca79");
        var foot=Shore(13.81f,-1.9f,-.09f);
        var end=Shore(17.9f,.54f,.36f);
        var axis=(end-foot).Normalized();
        f.Branch(foot,end,.31f,.203f,wet,salt,9);
        f.Branch(end,end+axis*.027f,.2f,.155f,salt,light,9);
        SolidLog(parent,"WashedKeel",foot,end,.25f);
        int index=0;
        foreach (var (fraction,height) in new[]{(.15f,.76f),(.34f,1.24f),(.56f,1.72f),(.78f,.89f)})
        {
            Vector3 keel=foot.Lerp(end,fraction);
            var elbow=keel+n*(height*.66f)+u*(height*.38f);
            var tip=elbow+n*(height*.21f)+u*(height*.66f)-r*(height*.11f);
            f.Branch(keel,elbow,.146f,.122f,wet,salt,5);
            f.Branch(elbow,tip,.126f,.095f,salt,light,5);
            f.Branch(tip,tip+n*.05f+u*.17f,.087f,.01f,light,light,4);
            f.Branch(tip-n*.05f,tip-n*.069f+u*.096f,.048f,.007f,salt,light,4);
            SolidLog(parent,"Rib"+index++,keel,elbow,.13f);
            SolidLog(parent,"Rib"+index++,elbow,tip,.115f);
        }
        var post=Shore(23.75f,-3.49f,-.11f);
        var top=post+u*2.09f + n*.37f+r*.23f;
        var tilt=(top-post).Normalized();
        f.Branch(post,top,.173f,.126f,wet,salt,8);
        f.Branch(top,top+u*.021f,.125f,.11f,salt,light,8);
        SolidLog(parent,"OldMooring",post,top,.154f);
        for (int i=0;i<4;i++)
        {
            var ring=top-tilt*(.235f+.065f*i);
            f.Branch(ring,ring+tilt*.054f,.155f,.16f,salt,new("efdbac"),10);
        }
        // Two sun-bleached, frayed ends of the former harbor pennant.
        var knot=top-tilt*.333f-n*.14f;
        Vector3 low=knot-u*.21f;
        var flap=knot+r*.62f-u*.19f+n*.17f;
        var tail=flap+r*.56f+u*.061f+n*.25f;
        f.Quad(knot,flap,flap-u*.18f,low,new("22505a"),new("3d9290"));
        f.Triangle(flap,tail,flap-u*.14f,new("3d9290"),new("afdbc0"),new("529c93"));
        f.Triangle(flap-u*.13f,tail-r*.13f-u*.225f,flap-u*.194f,
            new("46a59a"),new("83cbb8"),new("287679"));
        foreach (var basePt in new[]{Shore(15.2f,-2.1f),Shore(13.65f,-2.68f),Shore(14f,-3.48f),
            Shore(23.21f,-3.64f), Shore(24.23f,-3.36f),Shore(25.39f,-4.56f)})
        {
            f.Fans(basePt-u*.045f,.68f,basePt.X,shade,rush,9);
            for (int k=0;k<6;k++)
            {
                var p=basePt+Heading(k*2.399f)*.13f;
                var spike=p+u*(.66f+.28f*Mathf.Sin(k*4.71f+basePt.Z))+r*(.14f+k*.032f);
                f.Branch(p,spike,.012f,.009f,shade,rush,4);
                f.Branch(spike,spike+u*.18f+r*.071f,.034f,.006f,rush,sand,5);
            }
        }
        foreach (var p in new[]{Shore(16.23f,-3.91f),Shore(15.81f,-3.55f),Shore(21.77f,-3.91f),
            Shore(24.36f,-4.53f),Shore(24.03f,-5.13f),Shore(24.68f,-5.27f)})
        {
            var dir=Heading(p.X*4.72f);
            for (int k=-3;k<=3;k++)
            {
                var ray=dir.Rotated(u,k*.374f);
                var cap=p+ray*.269f+u*.027f;
                f.Branch(p+u*.015f,cap,.021f,.053f,new("ad583a"),new("e2a278"),5);
                f.Branch(cap,cap+ray*.045f,.056f,.023f,new("f9ceb3"),new("ffebda"),5);
            }
        }
        f.Place(parent,"StormLine",83f);
    }

    private static void RockRamp(Node3D parent,TerrainScene terrain,Vector2 start,Vector2 end,Material mat)
    {
        Vector2 run=(end-start).Normalized(), side=new(-run.Y,run.X);
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        float[] offsets={-.74f,.62f};
        Vector3[] tops=new Vector3[8];
        Vector3[] bases=new Vector3[8];
        for (int i=0;i<4;i++)for(int j=0;j<2;j++)
        {
            float t=(float)i/3;
            Vector2 p=start.Lerp(end,t)+side*offsets[j]*(.7f+t*.9f);
            int k=i*2+j;
            tops[k]=TerritoryPlacement.Ground(terrain,p,Mathf.Lerp(.012f,.67f,t));
            bases[k]=TerritoryPlacement.Ground(terrain,p,-.19f);
        }
        void V(Vector3 p) {st.SetUV(new Vector2(p.X,p.Z)*.58f);st.SetColor(Colors.White);st.AddVertex(p);}
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d) {V(a);V(b);V(c);V(a);V(c);V(d);}
        for(int i=0;i<3;i++){
            int k=2*i;
            // Godot front faces are clockwise. Expose the cap from above and
            // the stone skirt from outside; the base is buried into the sand.
            Quad(tops[k],tops[k+2],tops[k+3],tops[k+1]);
            Quad(tops[k],bases[k],bases[k+2],tops[k+2]);
            Quad(tops[k+1],tops[k+3],bases[k+3],bases[k+1]);
        }
        Quad(tops[6],bases[6],bases[7],tops[7]);
        st.GenerateNormals();
        PhysicalMesh(parent,"WalkableStoneLedge",st.Commit(),mat);
    }

    private static void PhysicalMesh(Node3D parent,string id,ArrayMesh hull,Material mat, Vector3 origin = default)
    {
        var mesh=new MeshInstance3D {Name=id,Mesh=hull,MaterialOverride=mat,Position=parent.ToLocal(origin)};
        parent.AddChild(mesh);
        var solid=new StaticBody3D{Name="Collision",CollisionLayer=Slime.LAYER_OBSTACLES,CollisionMask=0};
        var shape=hull.CreateTrimeshShape();
        shape.BackfaceCollision=true;
        solid.AddChild(new CollisionShape3D {Shape=shape});
        mesh.AddChild(solid);
    }
}
