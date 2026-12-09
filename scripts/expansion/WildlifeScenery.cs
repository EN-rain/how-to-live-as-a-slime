using System;
using Godot;
using GDict = Godot.Collections.Dictionary;

namespace HowToLiveAsASlime;

/// <summary>Small, physical landscape features; existing terrain, beach, and water stay intact.</summary>
internal static class WildlifeScenery
{
    internal static void Burrow(Node3D pocket, TerrainScene terrain, Vector2 center, Vector2 axis)
    {
        var parent=new Node3D {Name="WalkThroughBurrow"};
        pocket.AddChild(parent);
        Vector2 side=new(-axis.Y,axis.X);
        var st=new SurfaceTool();st.Begin(Mesh.PrimitiveType.Triangles);
        const int arches=12, segments=7;
        // The floor is the original meadow. The shell follows it rather than
        // sealing a hill or using a painted black entrance.
        Vector3 P(int row,int s,bool inner)
        {
            float a=Mathf.Pi*s/arches;
            float z=Mathf.Lerp(-2.9f,2.9f,(float)row/segments);
            float breast=Mathf.Sin(Mathf.Pi*row/segments);
            float edge=Mathf.Cos(a);
            float shoulder=2.20f+.39f*breast+.16f*Mathf.Sin(row*1.29f+a*1.65f);
            float sideX=edge*(inner?1.24f:shoulder);
            Vector2 p=center+axis*z+side*sideX;
            float baseLift=inner?.13f:-.23f;
            float dome=2.13f+.49f*breast+.14f*edge*Mathf.Sin(row*.91f);
            float lift=baseLift+Mathf.Sin(a)*(inner?1.46f:dome)*
                (1f+(inner?.022f:.06f)*Mathf.Sin(a*5+row*.7f));
            return TerritoryPlacement.Ground(terrain,p,lift);
        }
        var soil=new Color("574435");var shorn=new Color("91745a");var grass=new Color("68764d");
        void V(Vector3 point,Color color,float u,float v)
        {
            st.SetColor(color);st.SetUV(new Vector2(u,v));st.AddVertex(point);
        }
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color ca,Color cb)
        {
            V(a,ca,0,0);V(b,ca,1,0);V(c,cb,1,1);
            V(a,ca,0,0);V(c,cb,1,1);V(d,cb,0,1);
        }
        for(int j=0;j<segments;j++)for(int i=0;i<arches;i++)
        {
            float turf=Mathf.Max(0.02f,.15f+.13f*Mathf.Sin(i*1.07f+j*1.53f));
            Color outside=grass.Lerp(shorn, (i<2||i>9)?.42f+turf:turf);
            Color inside=soil.Lightened((j==0||j==segments-1)?.12f:.015f);
            Quad(P(j,i,false),P(j+1,i,false),P(j+1,i+1,false),P(j,i+1,false),outside,outside);
            Quad(P(j,i,true),P(j,i+1,true),P(j+1,i+1,true),P(j+1,i,true),inside,inside);
        }
        foreach(int j in new[]{0,segments})for(int i=0;i<arches;i++)
            Quad(P(j,i,false),P(j,i+1,false),P(j,i+1,true),P(j,i,true),shorn,soil);
        st.GenerateNormals();
        var tint=new StandardMaterial3D
        {
            VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Roughness=.97f,
            AlbedoTexture=GD.Load<Texture2D>("res://terrain/textures/dirt_albedo.jpg")
        };
        PhysicalMesh(parent,"EarthAndRootShell",st.Commit(),tint);
        var rootMat=CavePropFX.make_bark_mat(new Color("79654b"));
        Vector2 near=center-axis*2.75f;
        foreach(float x in new[]{-1.22f,1.28f})
        {
            Vector2 root=near+side*x;
            // Roots at the flanks announce the mouth without narrowing the playable bore.
            CavePropFX.spawn_bark_fallen_log(parent,TerritoryPlacement.Ground(terrain,root,.21f),
                Mathf.Atan2(axis.X,axis.Y)+.35f*Mathf.Sign(x),.03f,1.5f,.125f,
                x>0?17:12,rootMat,false);
        }
        parent.SetMeta("walk_clear_width_m",2.48f);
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
            new(-4.2f,1.5f),new(-3.7f,3.4f),new(-2.4f,4.15f),new(-.65f,4.6f),
            new(1.95f,4.45f),new(3.55f,3.60f),new(4.55f,2.1f),new(4.95f,.45f)
        };
        for(int i=0;i<crescent.Length;i++)
        {
            Vector2 q=crescent[i], p=center+tangent*q.X+outward*q.Y;
            Vector3 ground=TerritoryPlacement.Ground(terrain,p);
            float rockHeight= .58f + .19f * ((i*3)%4);
            // Submerged foot holds the outcropping to the seabed.
            float floor=Mathf.Min(ground.Y,terrain.sea_level-.05f);
            float top=terrain.sea_level + rockHeight;
            float radiusY=(top-floor)*.58f;
            var rock=CavePropFX.spawn_fractured_boulder(parent,new Vector3(p.X,top-radiusY,p.Y),
                new Vector3(1.02f+.14f*(i%3),radiusY,.91f+.10f*(i%3)),coolRock,82+i,true);
            rock.Name="ShelterRock"+i;
        }
        RockRamp(parent,terrain,ledgeStart,ledgeEnd,coolRock);
        parent.SetMeta("pool_center",new Vector3(center.X,terrain.sea_level,center.Y));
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

    private static void PhysicalMesh(Node3D parent,string id,ArrayMesh hull,Material mat)
    {
        var mesh=new MeshInstance3D {Name=id,Mesh=hull,MaterialOverride=mat};
        parent.AddChild(mesh);
        var solid=new StaticBody3D{Name="Collision",CollisionLayer=Slime.LAYER_OBSTACLES,CollisionMask=0};
        var shape=hull.CreateTrimeshShape();
        shape.BackfaceCollision=true;
        solid.AddChild(new CollisionShape3D {Shape=shape});
        mesh.AddChild(solid);
    }
}
