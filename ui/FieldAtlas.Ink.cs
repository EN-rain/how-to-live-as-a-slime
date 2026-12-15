using Godot;

namespace HowToLiveAsASlime;

internal partial class FieldAtlas
{
    private static readonly Color Sepia = new("594526");
    private static readonly Color Lake = new("13323b");
    private static readonly Color Ivory = SkyDialSkin.Cream;

    private static void Inscribe(Control canvas, Vector2 pos, string word, int size,
        Color color, bool title = false, float width = -1, bool centered = false)
    {
        var font = title ? SkyDialSkin.Serif : canvas.GetThemeDefaultFont();
        if (width > 0)
            while (size > 11 && font.GetStringSize(word, fontSize:size).X > width) size--;
        canvas.DrawString(font, pos, word, centered ? HorizontalAlignment.Center : HorizontalAlignment.Left,
            width, size, color);
    }

    private static void SlimeSeal(Control sheet, Vector2 p, float k)
    {
        sheet.DrawCircle(p,15*k,Lake);
        sheet.DrawCircle(p,13.5f*k,Ivory);
        sheet.DrawCircle(p,11.7f*k,new Color("21626b"));
        Vector2[] slime = {new(-9,4),new(-8,-1),new(-5,-5),new(-1,-7),new(4,-6),
            new(8,-2),new(9,4),new(6,6),new(0,7),new(-7,6)};
        for (int i=0;i<slime.Length;i++) slime[i]=p+slime[i]*k;
        sheet.DrawColoredPolygon(slime,new Color("76e4e4"));
        sheet.DrawLine(p+new Vector2(-5,-3)*k,p+new Vector2(-2,-5)*k,Colors.White,1.8f*k,true);
        foreach (int i in new[]{-1,1})
            sheet.DrawCircle(p+new Vector2(i*3.4f,1)*k,1.6f*k,Lake);
    }

    private void MarkSheet()
    {
        if (_notes == null || _paper.Size.X < 49 || _paper.Size.Y < 49) return;
        Color pen = Below ? new Color("efd29a") : Sepia;

        Vector2 pin = Project(_notes.Pin);
        SlimeSeal(_ink,pin,Inset ? .64f : 1f);
        if (Inset)
        {
            Inscribe(_ink,new(_paper.Size.X-23,21),"N",12,pen,true);
            return;
        }
        // A border pointer indicates which way the player lies when panned off the sheet.
        Vector2 edgePin = pin.Clamp(Vector2.One*24,_paper.Size-Vector2.One*24);
        if ((edgePin-pin).LengthSquared()>36 && _paper.Size.X>90 && _paper.Size.Y>90)
        {
            var heading = (pin-edgePin).Normalized();
            var side = heading.Orthogonal()*6;
            _ink.DrawColoredPolygon(new[] {edgePin+heading*11,edgePin-heading*6+side,edgePin-heading*6-side}, pen);
        }
        if (_paper.Size.X<210 || _paper.Size.Y<164) return;
        Compass(new(58,70),pen);
        DrawScale(new(23,_paper.Size.Y-23),pen);
    }

    private void DrawScale(Vector2 a, Color pen)
    {
        float metres = 1f;
        while (metres * _zoom < 44) metres *= 10;
        if (metres*_zoom > 200) metres *= .2f;
        else if (metres*_zoom > 100) metres *= .5f;
        float length = metres*_zoom;
        _ink.DrawLine(a,a+Vector2.Right*length,pen,1.6f,true);
        for (int i=0; i<5; i++)
        {
            Vector2 v = a + Vector2.Right*length*i*.25f;
            _ink.DrawLine(v-Vector2.Down*(i%2==0?6:3),v+Vector2.Down*2,pen,1.2f,true);
        }
        Inscribe(_ink,a+new Vector2(length+8,3),$"{metres:0} m",13,pen,true);
    }

    private void Compass(Vector2 p, Color pen)
    {
        _ink.DrawArc(p,29.5f,0,Mathf.Tau,55,pen,1f,true);
        _ink.DrawArc(p,25.5f,.1f,Mathf.Tau-.23f,48,pen,.55f,true);
        for (int i=0;i<32;i++)
        {
            Vector2 ray = Vector2.Up.Rotated(i*Mathf.Tau/32);
            _ink.DrawLine(p+ray*28,p+ray*(i%4==0?34:31),pen,.9f,true);
            if (i%4!=0) continue;
            Vector2 tip = p+ray*(i==0?36:i%8==0?29:20);
            Vector2 flank = ray.Orthogonal()*(i%8==0?5f:3f);
            _ink.DrawColoredPolygon(new[]{p, tip, p+ray*6+flank},i==0?new Color("c45b34"):pen);
            _ink.DrawPolyline(new[]{p, tip, p+ray*6-flank, p},pen,1,true);
        }
        _ink.DrawCircle(p,4,pen);
        _ink.DrawCircle(p,2,Below ? Lake : Ivory);
        Inscribe(_ink,p+new Vector2(-10,-39),"N",15,pen,true,20,true);
    }
}
