using System;
using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

/// <summary>Per-world barter and keepsakes. No inventory globals, background polling or writes to user saves.</summary>
public partial class TerritoryExchanges : Node
{
    internal WorldEcosystem World;
    internal FieldFare Fare;
    private void HandOver(string key, FieldFare.Crop crop, float portion)
    {
        if (Fare != null) Fare.Reward(World.player_slime, crop, _stops[key], portion);
        else World.player_slime.add_volume(portion);
    }
    internal string CoveBearing="east";
    private readonly Dictionary<string,Vector3> _stops=new();
    private readonly Dictionary<string,CollisionShape3D> _targets=new();
    private readonly Dictionary<string,(string text,Color ink)> _prompts=new();
    private static readonly Color Sage = new("c8dc9d"), Tide = new("b9e0e3"), Bone = new("edd1a6");
    private int _herbs, _dispatch;
    private bool _cacheTaken;
    private string _focus;
    internal void Station(Node3D pocket,string key,Vector3 ground,string title,Color color,string prop)
    {
        _stops.Add(key,ground);
        _targets.Add(key,pocket.GetNodeOrNull<CollisionShape3D>("SolidProps/"+prop+"Solid"));
        var tag = new Marker3D { Name=key+"Prompt", Position=ground };
        tag.SetMeta("exchange_id",key);tag.SetMeta("exchange_ground",ground);
        _prompts.Add(key,(title,color.Lightened(.35f)));pocket.AddChild(tag);
    }

    public override void _UnhandledKeyInput(InputEvent ev)
    {
        if(ev is not InputEventKey k || !k.Pressed || k.Echo || k.AltPressed || k.CtrlPressed || k.MetaPressed ||
           (k.PhysicalKeycode!=Key.F && (k.PhysicalKeycode!=Key.None || k.Keycode!=Key.F))) return;
        var slime=World?.player_slime;
        if(slime==null || slime.is_dead || slime.dev_mode || slime.is_merging || slime.is_fissioning ||
           slime.is_budding || GetTree().Paused || slime._is_hud_menu_open()) return;
        if(UseAt(slime.GlobalPosition))GetViewport().SetInputAsHandled();
    }
    // Explicit input, never proximity-auto-unlocks. Used by the same live-world integration probe.
    // Use player range, not camera range. Backing the camera away should
    // never hide an available exchange or offer [F] from across a street.
    internal bool UpdateFocus(Slime slime)
    {
        _focus = slime == null ? null : NearestStop(slime.GlobalPosition);
        return _focus != null;
    }

    internal (string text, Color ink) CurrentPrompt => _focus == null ? default : _prompts[_focus];

    internal bool HasStop(Vector3 position) => NearestStop(position) != null;

    private string NearestStop(Vector3 position)
    {
        string nearest=null; float best=3.35f*3.35f;
        foreach(var stop in _stops) {
            var delta=position-stop.Value;
            var d=delta.X*delta.X+delta.Z*delta.Z;
            if(Mathf.Abs(delta.Y)>2.5f || d>=best) continue;
            // Refresh visibility on the physics tick. Normal window events
            // consume that result rather than querying a locked physics space.
            if (Engine.IsInPhysicsFrame())
            {
                var target=_targets[stop.Key];
                var at=target!=null ? target.GlobalPosition : stop.Value+Vector3.Up*.65f;
                if (World?.player_slime?.motor==null ||
                    !World.player_slime.motor.ContactVisible(at,station:target)) continue;
            }
            else if (_focus!=stop.Key) continue;
            nearest=stop.Key;best=d;
        }
        return nearest;
    }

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
                    _herbs=3; Label(nearest,"Herb exchange"); HandOver(nearest,FieldFare.Crop.Pear,.14f);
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
                    _dispatch=3;Label(nearest,"Harbor watch");HandOver(nearest,FieldFare.Crop.SaltPlum,.18f);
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
                    _cacheTaken=true;Label(nearest,"Empty cache");HandOver(nearest,FieldFare.Crop.Amber,.22f);
                    World.provoke_group("forecourt_spur",12f);
                    Say("Amber recovered. The wardens heard the latch! Retreat to the main road.",Bone);
                } else Say("An empty recess. No other amber was left here.",Bone);
                break;
        }
        return true;
    }
    private void Label(string key,string text) { if(_prompts.TryGetValue(key,out var label)) _prompts[key]=(text,label.ink); }
    private void Say(string text,Color ink) => World.GetTree().CallGroup("hud","show_toast",text,ink,4.8f);
    public Vector3I GetTradeState() => new(_herbs,_dispatch,_cacheTaken?1:0);
}
