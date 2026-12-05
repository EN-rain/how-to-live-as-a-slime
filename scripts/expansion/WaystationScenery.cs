using Godot;

namespace HowToLiveAsASlime;

/// <summary>Each exchange has its own legible silhouette from the road.
/// Geometry is baked in local batches once, with no per-frame processing.</summary>
internal static class WaystationScenery
{
    private static readonly Color Bark = new("503633"), Cut = new("bd8151"), Willow = new("946345"),
        Flax = new("ecd097"), Green = new("345644"), Mint = new("9dcf73");
    private static readonly Vector3 Up = Vector3.Up;

    private static void Plank(FieldCraft f, Vector3 at, Vector3 x, Vector3 y, Vector3 z, Color ink)
    {
        var a = at - x - y - z; var b = at + x - y - z;
        var c = at + x - y + z; var d = at - x - y + z;
        var lift = y * 2;
        var top = ink.Lightened(.15f); var heel = ink.Darkened(.29f);
        f.Quad(a, b, c, d, heel, heel);
        f.Quad(a + lift, d + lift, c + lift, b + lift, top, ink);
        f.Quad(a, a + lift, b + lift, b, heel, ink);
        f.Quad(b, b + lift, c + lift, c, heel, ink);
        f.Quad(c, c + lift, d + lift, d, heel, ink);
        f.Quad(d, d + lift, a + lift, a, heel, ink);
    }

    private static void MintBunch(FieldCraft f, Vector3 p, float angle, Color accent)
    {
        for (int i = 0; i < 6; i++)
        {
            Vector3 side = FieldCraft.Heading(i * 2.4f + angle);
            var end = p + side * (.082f + .019f * i) - Up * (.25f + i * .039f);
            f.Leaf(p, end, .069f, -.052f, Green, Mint);
            if (i % 2 != 0) f.Branch(end, end - Up * .1f, .043f, .022f, accent, accent.Lightened(.3f), 5);
        }
        f.Branch(p + Up * .13f, p - Up * .025f, .018f, .027f, Cut, Flax, 5);
        f.Branch(p, p - Up * .041f, .044f, .047f, Flax, Cut, 5);
    }

    internal static void Camp(Node3D node, TerrainScene t, Vector2 at, Vector2 axis,
        Vector2 side, Vector2 fuel, Vector2 trail)
    {
        var center = TerritoryPlacement.Ground(t, at);
        var f = new FieldCraft(center);
        var x = FieldCraft.Flat(axis); var z = FieldCraft.Flat(side);
        Vector3 P(float u, float h, float v) => center + x * u + Up * h + z * v;
        Vector3 Foot(float u, float v) => TerritoryPlacement.Ground(t, at + axis * u + side * v, -.09f);
        // Traveling apothecary. The ridge pole bears the load, the ends
        // hang below it; striped selvage is cut into deep scallops.
        for (int s = -1; s <= 1; s += 2)
        {
            f.Branch(Foot(s * 1.37f, -.23f), P(s * 1.33f, 2.36f, -.22f), .077f, .058f, Bark, Willow);
            f.Branch(Foot(s * 1.34f, 1.61f), P(s * 1.33f, 2.39f, 1.58f), .079f, .06f, Bark, Willow);
            var top = P(s * 1.33f, 2.96f, .76f);
            f.Branch(P(s * 1.33f, 2.26f, -.28f), top, .065f, .06f, Bark, Cut);
            f.Branch(P(s * 1.33f, 2.29f, 1.64f), top, .065f, .06f, Bark, Cut);
            f.Branch(P(s * 1.3f, 1.86f, -.22f), P(s * .90f, 2.24f, -.22f), .041f, .049f, Bark, Cut);
            f.Branch(P(s * 1.335f, 1.96f, -.22f), P(s * 1.335f, 2.05f, -.22f), .076f, .077f, Cut, Flax);
            f.Fans(Foot(s * 1.43f, -.3f) + Up * .063f, .34f, s, Green, Mint);
        }
        f.Branch(P(-1.52f, 2.26f, -.22f), P(1.52f, 2.26f, -.22f), .06f, .06f, Bark, Cut);
        f.Branch(P(-1.56f, 2.93f, .76f), P(1.56f, 2.93f, .76f), .073f, .068f, Bark, Cut);
        for (int i = 0; i < 7; i++)
        {
            float a = (i - 3.5f) * .44f, b = a + .44f;
            Color cloth = i % 2 == 0 ? new("417060") : new("91ac6c");
            Vector3 Edge(float u, int j)
            {
                float v = j == 0 ? -.5f : j == 1 ? .14f : j == 2 ? .76f : j == 3 ? 1.28f : 1.89f;
                float h = j == 0 ? 2.29f : j == 1 ? 2.48f : j == 2 ? 3.02f : j == 3 ? 2.53f : 2.31f;
                return P(u, h - .067f * (1 - u * u / 2.4f), v);
            }
            for (int j = 0; j < 4; j++)
                f.Quad(Edge(a,j), Edge(b,j), Edge(b,j+1), Edge(a,j+1),
                    j < 2 ? cloth : cloth.Darkened(.19f), cloth.Lightened(.06f));
            Vector3 e0 = Edge(a,0), e1 = Edge(b,0), middle = e0.Lerp(e1,.5f);
            Vector3 l = e0 - Up*.115f, m = middle - Up*.23f - z*.033f, r = e1 - Up*.115f;
            f.Quad(e0, middle, m, l, cloth.Darkened(.24f), cloth);
            f.Quad(middle, e1, r, m, cloth, cloth.Darkened(.18f));
            f.Quad(l, m, m-Up*.028f, l-Up*.028f, Flax, Flax);
            f.Quad(m, r, r-Up*.028f, m-Up*.028f, Flax, Flax);
            f.Triangle(middle-x*.055f-z*.025f, middle+x*.055f-z*.025f, m+Up*.06f-z*.007f, Flax, Flax, Flax);
        }
        // The bottles sit on actual boards rather than hanging above an empty box.
        for (int i = -1; i <= 1; i++)
            Plank(f, P(0,.716f,i*.285f),x*.598f,Up*.044f,z*.139f,i==0?Cut:Willow);
        for (int i = 0; i < 4; i++)
            MintBunch(f, P((i<2?-1.02f:.71f)+(i%2)*.32f,2.11f,-.22f),i,
                i%2==0?new Color("b587c7"):new Color("ebbc62"));
        f.Fans(P(.396f,.77f,.13f),.215f,.53f, Green, Mint);
        // Draped blanket across the pack bed, and one visible spoked wheel.
        Plank(f, P(-.07f,.63f,1.17f), x*.96f, Up*.088f, z*.41f, Willow);
        for (int i = 0; i < 4; i++)
        {
            float left = -.96f + i*.475f;
            var col = i==1?new Color("c6744c"):new Color("885441");
            f.Quad(P(left,.73f,1.57f),P(left+.475f,.73f,1.57f),P(left+.475f,.73f,.744f),P(left,.73f,.744f),col,col);
            f.Quad(P(left,.73f,.744f),P(left+.475f,.73f,.744f),P(left+.475f,.43f,.71f),P(left,.43f,.71f),col,col.Darkened(.15f));
        }
        foreach (int sign in new[] { -1, 1 })
        {
            var hub = Foot(sign*1.02f,1.18f)+Up*.626f;
            Vector3 Rim(int k) => hub + (z*Mathf.Cos(k*Mathf.Tau/14f)+Up*Mathf.Sin(k*Mathf.Tau/14f))*.535f;
            for (int i=0;i<14;i++)
            {
                f.Branch(Rim(i),Rim(i+1),.069f,.069f,Bark,Willow,5);
                if(i%2==0) f.Branch(hub,Rim(i),.046f,.034f,Willow,Cut,5);
            }
            f.Branch(hub-x*.13f, hub+x*.13f,.105f,.105f,Cut,Cut);
        }
        f.Place(node,"HerbalistsCanvas",108);
        var stack = TerritoryPlacement.Ground(t, fuel);
        var wood = new FieldCraft(stack);
        for(int j=0;j<6;j++)
        {
            int row = j<3?0:j<5?1:2;
            var p = stack+Up*(.515f+row*.142f)+z*((j<3?j-1:j<5?j-3.5f:0)*.168f);
            var end = p + x*(.42f+Mathf.Sin(j*5f)*.067f);
            wood.Branch(p-x*(.48f-.013f*j),end,.093f,.089f,Willow,Bark);
            wood.Branch(end,end+x*.008f,.073f,.071f,Willow,Cut);
        }
        wood.Place(node,"SplitKindling",55);
        var herbs = TerritoryPlacement.Ground(t,trail);
        var basket = new FieldCraft(herbs);
        for(int j=-1;j<=1;j++)
            basket.Fans(herbs+x*j*.193f+Up*.47f,.36f+.045f*j,j,Green,Mint,8);
        basket.Place(node,"FreshMint",56);
    }

    internal static void Pennant(Node3D node, TerrainScene t, Vector2 at, Vector2 normal, bool pier)
    {
        var origin = TerritoryPlacement.Ground(t, at);
        var f = new FieldCraft(origin);
        var x = FieldCraft.Flat(new Vector2(normal.Y,-normal.X));
        var face = FieldCraft.Flat(normal);
        Vector3 P(float a, float h, float off) => origin+x*a+Up*h+face*off;
        var salt = new Color("cadfcd"); var blue = new Color("256877"); var red = new Color("d85e3e");
        f.Branch(P(0,-.14f,0),P(0,3.14f,0),.099f,.064f,Bark,Willow);
        f.Branch(P(0,3.07f,0),P(0,3.18f,0),.085f,.02f,Flax,Cut);
        for(int i=0;i<8;i++) {
            var ink=i%2==0?salt:blue;
            f.Branch(P(0,i*.105f+.28f,0),P(0,i*.105f+.386f,0),.108f,.108f,ink,ink);
        }
        // A double-ended pilot pennant: the pale stripe and deep V remain
        // legible viewed from the beach and on the return from town.
        Vector3 Tip(float u,int tip) {
            float v=tip*.5f;
            float x0=u-(tip==1?.30f*Mathf.Pow(u,4):0);
            return P(x0*1.31f,3.02f-v*.69f+.1f*Mathf.Sin(x0*5.6f)-x0*.11f,
                .18f*Mathf.Sin(x0*7.1f+.1f)*(.54f+.46f*u));
        }
        for(int i=0;i<8;i++){
            var color=i==2||i==3?salt:blue;
            for(int k=0;k<2;k++)
                f.Quad(Tip(i/8f,k),Tip((i+1)/8f,k),Tip((i+1)/8f,k+1),Tip(i/8f,k+1),
                     color.Darkened(.06f*(i%3)),color);
            var a=Tip(i/8f,0);var b=Tip((i+1)/8f,0);
            f.Quad(a,b,b+Up*.041f,a+Up*.041f,Flax,Flax);
        }
        // Two marked floats on the tally, one at the drop box.
        f.Branch(P(-.48f,2.18f,0),P(.13f,2.18f,0),.045f,.044f,Cut,Bark);
        f.Branch(P(-.035f,1.90f,0),P(-.33f,2.18f,0),.028f,.028f,Bark,Cut);
        for(int i=0;i<(pier?2:1);i++) {
            var p=P(-.427f+i*.203f,1.63f-i*.31f,0);
            f.Branch(p,p+Up*(.55f+i*.31f),.016f,.017f,Willow,Flax,5);
            f.Turn(p,x,8,0,new(-.143f,.014f,red),new(-.073f,.082f,red),new(.024f,.091f,salt),
                new(.058f,.088f,salt),new(.108f,.042f,red),new(.146f,.018f,red));
        }
        f.Place(node,pier?"TideMarker":"DispatchPennant",122);
    }

    internal static void Archivolt(Node3D node,TerrainScene t,Vector2 wall,Vector2 across,Vector2 back)
    {
        var origin=TerritoryPlacement.Ground(t,wall);
        var x=FieldCraft.Flat(across); var z=FieldCraft.Flat(back);
        var f=new FieldCraft(origin);
        Vector3 P(float u,float h,float v)=>origin+u*x+h*Up+v*z;
        var stone=new Color("8594a4");var chip=new Color("b1c1c4");
        var recess=new Color("455368");var brass=new Color("de9a48");
        var moss=new Color("62714b");var fern=new Color("adb66a");
        // Mortised arch springing out of the base wall; a missing edge,
        // the amber keystone and a hanging root make its orientation clear.
        for(int s=-1;s<=1;s+=2)
        {
            var foot=TerritoryPlacement.Ground(t,wall+across*(s*1.39f),-.16f);
            f.Branch(foot,P(s*1.39f,1.58f,0),.36f,.32f,recess,stone,8);
            Plank(f,P(s*1.39f,1.48f,0),x*.398f,Up*.117f,z*.44f,stone);
            Plank(f,P(s*1.39f,1.62f,0),x*.432f,Up*.046f,z*.47f,chip);
            Plank(f,P(s*1.39f,1.35f,0),x*.35f,Up*.049f,z*.39f,recess);
        }
        for(int i=0;i<11;i++) {
            float a=(i+.013f)*Mathf.Pi/11,b=(i+.987f)*Mathf.Pi/11;
            float depth=i==5?.525f:.35f+.027f*Mathf.Cos(i*3f);
            float outer=i==5?1.95f:i==9?1.46f:1.653f+.04f*Mathf.Sin(i*2.8f);
            float inner=i==5?.94f:1.13f;
            Vector3 Arch(float v,float u,float w) => P(Mathf.Cos(v)*u,1.64f+Mathf.Sin(v)*u,w);
            var aa=Arch(a,inner,-depth);var bb=Arch(b,inner,-depth);
            var cc=Arch(b,outer,-depth);var dd=Arch(a,outer,-depth);
            var fill=stone.Lightened(.055f*(i%3));
            var offset=z*(2f*depth);
            f.Quad(aa,bb,cc,dd,fill,fill.Lightened(.09f));
            f.Quad(aa+offset,dd+offset,cc+offset,bb+offset,stone,fill);
            f.Quad(aa,aa+offset,bb+offset,bb,recess,stone);
            f.Quad(dd,cc,cc+offset,dd+offset,chip,stone);
            f.Quad(aa,dd,dd+offset,aa+offset,recess,stone);
            f.Quad(bb,bb+offset,cc+offset,cc,recess,stone);
            if (i==5) {
                var eye=P(0,3.06f,-.675f);
                var gold=new Color("ffd889");
                var left=P(-.167f,3.06f,-.53f);var right=P(.167f,3.06f,-.53f);
                var high=P(0,3.42f,-.53f);var low=P(0,2.76f,-.53f);
                f.Triangle(left,high,eye,brass,gold,gold);
                f.Triangle(high,right,eye,gold,brass,brass);
                f.Triangle(right,low,eye,brass,Willow,brass);
                f.Triangle(low,left,eye,Willow,brass,gold);
            }
        }
        for(int j=0;j<5;j++) {
            float u=-1.57f+j*.234f;
            var p=P(u,1.65f+Mathf.Sqrt(Mathf.Max(.02f,1.69f*1.69f-u*u)),-.39f);
            var top=p;
            for(int k=0;k<4+(j%3);k++){
                var next=p+new Vector3(0,-.165f,0)+x*(.075f*Mathf.Sin(k*2.4f+j))-z*.036f;
                f.Branch(p,next,.022f,.016f,moss,Green,4);
                f.Leaf(p,next+x*(k%2==0?.17f:-.17f),.071f,-.066f,Green,fern);
                p=next;
            }
            f.Fans(top,.21f,j,moss,fern,4);
        }
        for(int s=-1;s<=1;s+=2) for(int i=0;i<4;i++)
        {
            var foot=TerritoryPlacement.Ground(t,wall+across*(s*(1.25f+i*.45f))-back*(.61f+i*.145f),-.08f);
            f.Turn(foot,x,7,.17f,new(-.09f,.34f,recess),new(.12f,.38f,stone,.04f,.62f),
                new(.275f+i*.05f,.24f,stone,.106f,.59f),new(.30f+i*.05f,.0f,moss,.11f));
            f.Fans(foot-z*.23f+Up*.065f,.45f,i,Green,fern,6);
        }
        // Interrupt the lawn with worn slate approaching the central step.
        for(int i=0;i<6;i++) {
            var at=wall-back*(2.32f+i*.72f)+across*(Mathf.Sin(i*2f)*.23f);
            var p=TerritoryPlacement.Ground(t,at);
            var dir=(x+z*.191f*Mathf.Sin(i*1.3f)).Normalized();
            var r=.86f-.043f*i;
            f.Turn(p,dir,7,.12f,new(-.135f,r,recess,0,.41f),new(.026f,r,stone,0,.41f),
                new(.059f,r*.92f,chip,.01f,.41f),new(.062f,0,stone));
        }
        f.Place(node,"AmberArchivolt",138);
    }
}
