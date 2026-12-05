using Godot;
using static HowToLiveAsASlime.FieldCraft;
using static HowToLiveAsASlime.TerritoryPlacement;

namespace HowToLiveAsASlime;

/// <summary>
/// Two entrance silhouettes, each baked into a single colored mesh. The
/// warren follows the existing masonry and the den follows the actual crag;
/// these details neither add collision boxes nor change the atlas cutouts.
/// </summary>
internal static class ThresholdScenery
{
    internal static void Add(TerrainScene terrain)
    {
        if (terrain.GetNodeOrNull<Node3D>("RatWarrenRegion") is { } ruins)
            Sluice(ruins, terrain);
        if (terrain.GetNodeOrNull<WolfCragRegion>("WolfCragRegion") is { } crag)
            Den(crag, terrain, crag.get_profile().crag_center);
    }

    private static void Sluice(Node3D root, TerrainScene terrain)
    {
        var center = WorldLandmarks.RAT_WARREN_MOUTH;
        var origin = Flat(center) + Vector3.Up * WorldLandmarks.RAT_FORECOURT_Y;
        var f = new FieldCraft(origin);
        Vector3 P(float x,float y,float z) => origin + new Vector3(x,y,z);
        var deep = new Color("233934");
        var lichen = new Color("728457");
        var reed = new Color("abac55");
        var sandstone = new Color("baa06d");
        var umber = new Color("655439");

        // Broken cheeks taper from the gate pillars to the outer edges of
        // the cut. The inset arch stones are bevelled at their lit corners.
        void Block(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color face)
        {
            Vector3 m = (a+b+c+d)*.25f;
            Vector3 Inset(Vector3 p) => p.Lerp(m,.125f) + Vector3.Back*.06f;
            var A=Inset(a); var B=Inset(b); var C=Inset(c); var D=Inset(d);
            f.Quad(A,B,C,D,face.Darkened(.10f),face);
            f.Quad(a,b,B,A,deep,face);
            f.Quad(b,c,C,B,face,face.Lightened(.12f));
            f.Quad(c,d,D,C,face.Darkened(.32f),face);
            f.Quad(d,a,A,D,deep,face);
            Vector3 depth = Vector3.Forward*1.38f;
            f.Quad(a,b,b+depth,a+depth,face.Darkened(.38f),deep);
            f.Quad(c,d,d+depth,c+depth,face.Darkened(.24f),deep);
            f.Quad(d,a,a+depth,d+depth,deep,face.Darkened(.16f));
            f.Quad(b,c,c+depth,b+depth,deep,face.Darkened(.38f));
            // Continue the soffit into the first bend instead of exposing
            // the rectangular terrain cut and the grass above the vault.
            var lower=deep.Darkened(.30f);
            var dip=new Vector3(0,-2.42f,-8.2f);
            f.Quad(d+depth,a+depth,a+dip,d+dip,deep,lower);
        }
        for (int side=-1;side<=1;side+=2)
        {
            for (int k=0;k<3;k++)
            {
                float y = -.26f+.96f*k;
                float z = .31f+.047f*k;
                float x = 3.74f+.057f*Mathf.Sin(k*1.8f+side);
                Block(P(side*x,y,z),P(side*5.17f,y-.03f,z),
                      P(side*5.26f,y+.98f,z+.04f),P(side*(x+.03f),y+.96f,z),
                      k==1 ? new("52624f") : new("48554b"));
            }
        }
        Vector3 Curve(float u,bool outside,float z)
        {
            float w = outside ? 4.87f : 3.69f;
            float h = outside ? 3.54f : 2.23f;
            return P(-w*Mathf.Cos(u),2.56f+h*Mathf.Sin(u),z);
        }
        const int blocks=13;
        for (int i=0;i<blocks;i++)
        {
            float a = Mathf.Pi*i/blocks, b = Mathf.Pi*(i+1)/blocks;
            float z = .45f + .075f*Mathf.Cos(i*3.9f);
            var color = new Color("5c6858").Darkened(.31f*Mathf.Abs(Mathf.Sin(i*2.32f)));
            if (i==6) { color=new("a58f61"); z=.67f; }
            Block(Curve(a,false,z),Curve(a,true,z),Curve(b,true,z),Curve(b,false,z),color);
            if(i is 1 or 2 or 3 or 10 or 11)
            {
                var corner=Curve(b,true,z+.063f);
                var seam=corner.Lerp(Curve(a,false,z+.11f),.41f);
                f.Branch(corner,seam,.029f,.014f,deep,deep,4);
                f.Branch(seam,seam.Lerp(Curve(b,false,z+.11f),.54f),.014f,.005f,deep,deep,4);
            }
        }
        // The old sluice height mark: three worn ripples cut into the key.
        for (int i=0;i<3;i++)
        {
            float h=5.20f+i*.192f;
            for (int j=0;j<4;j++)
            {
                Vector3 Mark(int k)=>P((k-2)*.143f,h+.051f*Mathf.Sin(k*2.04f),.748f);
                f.Branch(Mark(j),Mark(j+1),.033f,.028f,deep,deep,4);
            }
        }
        // Ivy hangs down the damp side only. The dry side is fractured.
        foreach (var (t,drop) in new[]{(.55f,1.62f),(.73f,2.03f),(.93f,.84f),(1.08f,.47f),(2.58f,.76f)})
        {
            var vine=Curve(t,true,.69f)-Vector3.Up*.22f;
            f.Fans(vine,.45f,t,deep,lichen);
            var tip=vine;
            for(int j=1;j<=7;j++)
            {
                var next=vine+new Vector3(.14f*Mathf.Sin(t+j*.86f),-drop*j/7,.043f*j);
                f.Branch(tip,next,.026f,.023f,deep,lichen,4);
                float x=j%2==0 ? -.17f:.24f;
                f.Leaf(tip,tip+new Vector3(x,-.23f,.092f),.109f,.046f,deep,reed.Lerp(lichen,j/7f));
                tip=next;
            }
        }
        foreach (var (x,z,h) in new[]{(-6.94f,2.80f,1.31f),(-5.20f,1.82f,1.70f),
                                      (-4.65f,2.49f,.87f),(3.25f,1.91f,1f),
                                      (3.68f,4.14f,1.27f),(-6.18f,6.02f,.92f)})
        {
            var at=Ground(terrain,center+new Vector2(x,z),-.04f);
            f.Fans(at,h*.83f,z,deep,lichen,10);
            for (int k=0;k<3;k++)
            {
                var sway=Heading(z*2.7f+k*2.25f);
                var head=at+(Vector3.Up*(.63f+.16f*k)+sway*.18f)*h;
                var tip=head+(Vector3.Up+sway*.16f)*.245f*h;
                f.Branch(at,head,.023f,.015f,deep,reed,4);
                f.Branch(head,tip,.056f,.042f,umber,sandstone,6);
                f.Leaf(at,head+sway*.22f,.061f,.08f,deep,reed);
            }
        }
        f.Place(root,"SluiceAndReeds",118);
        terrain.AddFootpath(new[]{center+new Vector2(0,4),center-new Vector2(0,10)},4.2f);
    }

    private static void Den(Node3D root,TerrainScene terrain,Vector2 center)
    {
        var origin = Ground(terrain,center);
        var f = new FieldCraft(origin);
        var bark=new Color("50392d");
        var light=new Color("89664b");
        var wood=new Color("d6ac6f");
        var fir=new Color("325340");
        var tip=new Color("879745");
        var soil=new Color("6c5240");
        Vector3 At(float x,float z,float lift=0) => Ground(terrain, center + new Vector2(x,z),lift);

        // One uprooted pine pulled over the left rock, broken toward the
        // mouth. Wear and exposed cambium echo the snag at the ridge fork.
        var foot=At(-4.42f,.22f,-.42f);
        var knee=foot+new Vector3(.28f,2.41f,-.92f);
        var elbow=knee+new Vector3(1.52f,1.88f,-.59f);
        var crown=elbow+new Vector3(1.61f,.63f,.24f);
        f.Branch(foot,knee,.61f,.48f,bark,light,9);
        f.Branch(knee,elbow,.50f,.33f,bark,light,9);
        f.Branch(elbow,crown,.35f,.18f,light,bark,8);
        f.Branch(crown,crown+new Vector3(.61f,-.087f,.06f),.18f,.032f,light,wood,6);
        f.Branch(crown,crown+new Vector3(.46f,.34f,.15f),.139f,.008f,bark,wood,5);
        var bough=knee+new Vector3(-1.17f,.87f,.34f);
        f.Branch(knee,bough,.245f,.21f,bark,light);
        f.Branch(bough,bough+new Vector3(-.32f,1.45f,.19f),.22f,.029f,light,wood);
        for(int i=-1;i<=1;i++)
        {
            Vector3 a=foot+new Vector3(.12f*i+.106f,.99f,.29f);
            Vector3 b=foot+new Vector3(.121f*i+.21f,1.74f,.028f);
            f.Branch(a,b,.029f,.004f,wood,wood,4);
        }
        foreach(var (x,z) in new[]{(-3.57f,1.83f),(-4.94f,2.58f),(-5.74f,.59f)})
        {
            var q=At(x,z);
            var p=foot.Lerp(q,.47f)+Vector3.Up*.68f;
            f.Branch(foot+Vector3.Up,p,.36f,.20f,bark,light);
            f.Branch(p,q,.22f,.053f,bark,light);
        }
        foreach(var (x,z,h) in new[]{(-3.27f,1.81f,.92f),(-3.88f,2.25f,.81f),(-2.89f,2.46f,.57f),
            (3.61f,1.65f,.94f),(3.07f,1.19f,.48f),(4.16f,2.63f,.74f),
            (-4.2f,6.58f,.61f),(-4.77f,6.01f,1.2f),(4.62f,4.77f,.93f)})
        {
            var q=At(x,z,-.044f);
            f.Fans(q,h,z,fir,tip,9);
            for(int j=0;j<4;j++)
            {
                var v=q+h*(Vector3.Up*(.71f+.12f*j)+.37f*Heading(j*2.6f));
                f.Branch(q,v,.016f,.011f,fir,tip,4);
                f.Turn(v,Vector3.Right,5,.09f,new Band(-.08f,.017f,new("994021")),
                       new Band(.01f,.079f,new("d8792d")),new Band(.065f,0,new("f3c34f")));
            }
        }
        Vector2[] trail={center+new Vector2(1.06f,10.34f),center+new Vector2(1.25f,7.23f),
                         center+new Vector2(.37f,3.61f),center+new Vector2(-.75f,.60f),center-new Vector2(.57f,3.03f)};
        terrain.AddFootpath(trail,1.88f);
        DirtRibbon(root,terrain,trail,1.79f,new Color("99785b"));
        // Offset hind and fore pads share a softened shallow hollow. The
        // trail exits to the right of the den, away from the pile of bones.
        foreach (var (x,z,angle) in new[]{(.92f,6.17f,.18f),(.46f,5.23f,.32f),
            (.51f,4.32f,.43f),(-.03f,3.23f,.57f),(-.12f,2.22f,.23f),
            (-.62f,1.33f,.15f),(-.45f,.32f,-.09f)})
        {
            Vector2 facing=Vector2.Up.Rotated(-angle),side=facing.Orthogonal();
            void Pad(float u,float v,float radius)
            {
                Vector2 p=center+new Vector2(x,z)+side*u+facing*v;
                var m=Ground(terrain,p,.046f);
                Vector3 Rim(int i) => Ground(terrain,p+Vector2.FromAngle(i*Mathf.Tau/7)*radius,.049f);
                for(int i=0;i<7;i++)
                    f.Triangle(m,Rim(i),Rim(i+1),soil.Darkened(.27f),soil,soil);
            }
            Pad(0,0,.122f);
            for(int k=0;k<4;k++)
                Pad((k-1.5f)*.107f,k is 0 or 3 ? .119f : .204f,.05f);
        }
        f.Place(root,"DenPineAndPawprints",90);
    }
}
