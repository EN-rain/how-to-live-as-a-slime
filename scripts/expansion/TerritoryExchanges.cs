using System;
using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

/// <summary>Per-world barter and keepsakes. No inventory globals, background polling or writes to user saves.</summary>
public partial class TerritoryExchanges : Node
{
    internal WorldEcosystem World;
    internal string CoveBearing="east";
    private readonly Dictionary<string,Vector3> _stops=new();
    private readonly Dictionary<string,Label3D> _prompts=new();
    private static readonly Color Sage = new("c8dc9d"), Tide = new("b9e0e3"), Bone = new("edd1a6");
    private int _herbs, _dispatch;
    private bool _cacheTaken;
    internal void Station(Node3D pocket,string key,Vector3 ground,string title,Color color)
    {
        _stops.Add(key,ground);
        var tag=new Label3D {
            Name=key+"Prompt", Text=title+"\n[F]", FontSize=52, PixelSize=.0048f, Modulate=color,
            OutlineSize=9, OutlineModulate=new Color("302e28"), Position=ground+Vector3.Up*1.52f,
            Billboard=BaseMaterial3D.BillboardModeEnum.Enabled, VisibilityRangeEnd=8.25f, VisibilityRangeEndMargin=1.25f,
            DoubleSided=true, AlphaCut=Label3D.AlphaCutMode.OpaquePrepass
        };
        tag.SetMeta("exchange_id",key);tag.SetMeta("exchange_ground",ground);
        _prompts.Add(key,tag);pocket.AddChild(tag);
    }

    public override void _UnhandledKeyInput(InputEvent ev)
    {
        if(ev is not InputEventKey k || !k.Pressed || k.Echo || k.AltPressed || k.CtrlPressed || k.MetaPressed ||
           (k.PhysicalKeycode!=Key.F && (k.PhysicalKeycode!=Key.None || k.Keycode!=Key.F))) return;
        var slime=World?.player_slime;
        if(slime==null || slime.is_dead || GetTree().Paused) return;
        if(UseAt(slime.GlobalPosition))GetViewport().SetInputAsHandled();
    }
    // F belongs to this stop when a passenger is also in range.
    internal bool HasStop(Vector3 position) => NearestStop(position) != null;

    private string NearestStop(Vector3 position)
    {
        string nearest=null; float best=3.35f*3.35f;
        foreach(var stop in _stops) {
            var delta=position-stop.Value;
            var d=delta.X*delta.X+delta.Z*delta.Z;
            if(Mathf.Abs(delta.Y)>2.5f || d>=best) continue;
            nearest=stop.Key;best=d;
        }
        return nearest;
    }

    // Explicit input, never proximity-auto-unlocks. Used by the same live-world integration probe.
    public bool UseAt(Vector3 position)
    {
        string nearest = NearestStop(position);
        if(nearest==null || World?.player_slime==null)return false;
        switch(nearest) {
            case "HerbCounter":
                if(_herbs==0) {
                    _herbs=1;Label("HerbBasket","Pick up mint");
                    Say("One honey pear for a sprig of mint. Follow the road uphill to the HERBS basket.",Sage);
                } else if(_herbs==1) Say("The marked herb basket is a short way uphill. Bring back a sprig of mint.",Sage);
                else if(_herbs==2) {
                    _herbs=3; Label(nearest,"Herb exchange"); World.player_slime.add_volume(.14f);
                    Say("Mint traded for a honey pear. A little growth for the road.",Sage);
                } else Say("The peddler's honey pear has been traded. Mint dries beside the wagon.",Sage);
                break;
            case "HerbBasket":
                if(_herbs<2) {
                    _herbs=2;Label("HerbCounter","Trade mint"); Label(nearest,"Herb basket");
                    Say("Picked a sprig of mint. The wagon peddler down the road trades for it.",Sage);
                } else Say("You took one sprig. The rest is the herbalist's stock.",Sage);
                break;
            case "WatchTally":
                if(_dispatch==0) {
                    _dispatch=1; Label("DispatchBox","Post tide slip");
                    Say("Carry this tide slip to the striped dispatch box, just inland along the pier road.",Tide);
                } else if(_dispatch==1) Say("Look inland for the second striped pennant. Post the tide slip there.",Tide);
                else if(_dispatch==2) {
                    _dispatch=3;Label(nearest,"Harbor watch");World.player_slime.add_volume(.18f);
                    Say("Stamped chit traded for salt plum. Shipwreck Cove lies "+CoveBearing+" of this landing.",Tide);
                } else Say("The watch marks Shipwreck Cove "+CoveBearing+" of here. Look for tide pools and broken spars.",Tide);
                break;
            case "DispatchBox":
                if(_dispatch==1) {
                    _dispatch=2;Label("WatchTally","Trade tide chit");Label(nearest,"Dispatch box");
                    Say("Slip posted. Trade the stamped chit at the watch. Shipwreck Cove lies "+CoveBearing+" from the pier.",Tide);
                } else if(_dispatch==0) Say("Market dispatch. The tally crate by the pier has today's tide slip.",Tide);
                else Say("Dispatch sent. The watch trades your marked chit for a salt plum.",Tide);
                break;
            case "CryptCache":
                if(!_cacheTaken) {
                    _cacheTaken=true;Label(nearest,"Empty cache");World.player_slime.add_volume(.22f);
                    World.provoke_group("forecourt_spur",12f);
                    Say("Amber recovered. The wardens heard the latch! Retreat to the main road.",Bone);
                } else Say("An empty recess. No other amber was left here.",Bone);
                break;
        }
        return true;
    }
    private void Label(string key,string text) { if(_prompts.TryGetValue(key,out var label))label.Text=text+"\n[F]"; }
    private void Say(string text,Color ink) => World.GetTree().CallGroup("hud","show_toast",text,ink,4.8f);
    public Vector3I GetTradeState() => new(_herbs,_dispatch,_cacheTaken?1:0);
}
