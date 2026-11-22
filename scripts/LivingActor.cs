using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using GDict = Godot.Collections.Dictionary;
using GArray = Godot.Collections.Array;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

[GlobalClass]
public partial class LivingActor : Node3D
{
    public enum Faction
    {
        NEUTRAL = 0,
        VILLAGE = 1,
        HOSTILE = 2,
    }
    public enum RoleKind
    {
        GUARD = 0,
        MERCHANT = 1,
        ARTISAN = 2,
        FISHERMAN = 3,
        ANIMAL = 4,
        DOG = 5,
        RAIDER = 6,
        BEAST = 7,
    }
    public enum AttackKind
    {
        MELEE = 0,
        RANGED_BOW = 1,
        RANGED_SPELL = 2,
    }
    public enum AIState
    {
        SCHEDULE_IDLE = 0,
        SCHEDULE_MOVE = 1,
        SCHEDULE_WORK = 2,
        SHELTER_RAIN = 3,
        CHASE = 4,
        ATTACK = 5,
        FLEE = 6,
        AWAKEN = 7,
        DEAD = 8,
    }
    public int actor_idx = 0;
    public string display_name = "Actor";
    public string category = "npc";
    public string model_path = "";
    public float visual_scale = 1.0f;
    public string equip_r = "";
    public string equip_l = "";
    public LivingActor.Faction faction = Faction.NEUTRAL;
    public LivingActor.RoleKind role = RoleKind.ARTISAN;
    public LivingActor.AttackKind attack_kind = AttackKind.MELEE;
    public AIState ai_state = AIState.SCHEDULE_IDLE;
    public Vector2 home_xz = Vector2.Zero;
    public Vector2 territory_center = Vector2.Zero;
    public float territory_radius = 0.0f;
    public float leash_radius = 0.0f;
    public StringName pack_id = new StringName("");
    public int subterranean_kind = 0;
    public bool has_room_bounds = false;
    public Vector2 room_min_xz = new Vector2(-1e9f, -1e9f);
    public Vector2 room_max_xz = new Vector2(1e9f, 1e9f);
    public List<Vector2> patrol_points = new List<Vector2>();
    public int patrol_cursor = 0;
    public string work_anim_hint = "Interact";
    public float facing_hint_yaw = 0.0f;
    public bool has_facing_hint = false;
    public float initial_facing_yaw = 0.0f;
    public bool has_initial_facing = false;
    public bool is_night_raider = false;
    public float max_hp = 100.0f;
    public float hp = 100.0f;
    public float move_speed = 3.0f;
    public float run_speed = 5.8f;
    public float attack_range = 2.2f;
    public float aggro_range = 20.0f;
    public float attack_damage = 16.0f;
    public float attack_cooldown = 1.25f;
    public float body_radius = 0.55f;
    public float body_height = 1.8f;
    public bool can_ride;
    public bool riding;
    public float greeting_time;
    private float _greetingYaw;
    private float _absorptionAge = -1f;
    private Slime _absorber;
    private Transform3D _restModel;

    internal bool AbsorbDefeated(Slime eater)
    {
        if (_absorptionAge >= 0f || !is_instance_valid(_model_root)) return false;
        _restModel = _model_root.Transform;
        _absorber = eater;
        _absorptionAge = 0f;
        return true;
    }

    private void StepAbsorption(float dt)
    {
        if (_absorptionAge < 0f || _absorber == null) return;
        _absorptionAge += dt;
        float u = Mathf.SmoothStep(.045f, .48f, _absorptionAge);
        if (!is_instance_valid(_absorber) || _absorber.is_dead || u >= .999f ||
            _absorber.GlobalPosition.DistanceSquaredTo(GlobalPosition) > 100f)
        {
            if (is_instance_valid(_model_root)) _model_root.Visible = false;
            _absorber = null;
            return;
        }
        Vector3 target = ToLocal(_absorber.get_visual_position());
        _model_root.Position = _restModel.Origin.Lerp(target, u) +
            Vector3.Up * (.24f * Mathf.Sin(Mathf.Pi * u));
        _model_root.Scale = _restModel.Basis.Scale * Mathf.Max(.01f, 1f - u);
    }

    internal bool CanGreet => !riding && is_alive() && faction != Faction.HOSTILE &&
        target_slime == null && target_actor == null && _action_lock <= 0f && vertical_offset < .05f &&
        ai_state is AIState.SCHEDULE_IDLE or AIState.SCHEDULE_WORK or AIState.SCHEDULE_MOVE;

    internal void Greet(Vector2 toSlime)
    {
        greeting_time = role is RoleKind.ANIMAL or RoleKind.DOG ? 1.05f : 1.55f;
        _greetingYaw = Mathf.Atan2(toSlime.X, toSlime.Y);
        _play_anim(role switch
        {
            RoleKind.GUARD => "idle", RoleKind.ANIMAL or RoleKind.DOG => "eat",
            RoleKind.MERCHANT => "interact", _ => "cheer"
        }, true);
        if (is_small_critter && vertical_offset <= .01f) vertical_vel = 2.2f;
    }
    public float hp_bar_height = 2.25f;
    public Vector2 velocity_xz = Vector2.Zero;
    public Vector2 knockback_xz = Vector2.Zero;
    public float vertical_vel = 0.0f;
    public float vertical_offset = 0.0f;
    public LivingActor target_actor = null;
    public Slime target_slime = null;
    public AnimationPlayer _anim = null;
    public Node3D _model_root = null;
    public float _model_base_y = 0.0f;
    public string proc_gait = "";
    public float _proc_phase = 0.0f;
    public bool is_small_critter = false;
    public VisibleOnScreenNotifier3D _notifier = null;
    public List<MeshInstance3D> _meshes = new List<MeshInstance3D>();
    public Node3D _muzzle_node = null;
    public GDict _anim_map = new GDict();
    public string _current_anim = "";
    public bool _shadows_on = true;
    public bool _on_screen = true;
    public List<Vector2> _path = new List<Vector2>();
    public int _path_idx = 0;
    public float _repath_cd = 0.0f;
    public float _state_timer = 1.5f;
    public float _atk_cd = 0.0f;
    public float _leap_cd = 0.0f;
    public float _action_lock = 0.0f;
    public float _flash_timer = 0.0f;
    public Color _flash_col = new Color(1.0f, 0.25f, 0.25f, 0.0f);
    public float _combat_show_timer = 0.0f;
    public float _respawn_timer = 0.0f;
    public float _anim_accum_dt = 0.0f;
    public float _ai_accum_dt = 0.0f;
    public float _slam_grace = 0.0f;
    public float _target_scan_cd = 0.0f;
    public Vector2 _last_ground_xz = new Vector2(1e9f, 1e9f);
    public float _cached_ground_y = 0.0f;
    public RandomNumberGenerator _rng = new RandomNumberGenerator();

    public void setup_visuals(Node3D model_root, AnimationPlayer anim_player, List<MeshInstance3D> meshes, Node3D muzzle)
    {
        _rng.Seed = (ulong)(((actor_idx * 9173) + 131));
        _target_scan_cd = _rng.RandfRange(0.0f, 0.36f);
        _proc_phase = _rng.RandfRange(0.0f, TAU);
        AddChild(model_root);
        _model_root = model_root;
        _model_base_y = model_root.Position.Y;
        _anim = anim_player;
        _meshes = meshes;
        _muzzle_node = muzzle;
        _notifier = new VisibleOnScreenNotifier3D();
        _notifier.Aabb = new Aabb(new Vector3(-1.1f, 0.0f, -1.1f), new Vector3(2.2f, 2.6f, 2.2f));
        _notifier.ScreenEntered += () => { _on_screen = true; };
        _notifier.ScreenExited += () => { _on_screen = false; };
        AddChild(_notifier);
        if ((_anim != null))
        {
            _anim.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            _build_anim_map();
            string init_key = (is_night_raider ? "awaken" : (((ai_state == AIState.SCHEDULE_WORK) ? _work_anim_key() : "idle")));
            _play_anim(init_key, true);
        }
    }

    public void install_visuals(Node3D model_root, AnimationPlayer anim_player, List<MeshInstance3D> meshes, Node3D muzzle)
    {
        foreach (Node ch in GetChildren())
        {
            if (((ch != _notifier) && !(((ch is CollisionShape3D)))))
            {
                ch.QueueFree();
            }
        }
        AddChild(model_root);
        _model_root = model_root;
        _model_base_y = model_root.Position.Y;
        _anim = anim_player;
        _meshes = meshes;
        _muzzle_node = muzzle;
        if ((_anim != null))
        {
            _anim.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            _build_anim_map();
            _play_anim("idle", true);
            _anim.Advance(_rng.RandfRange(0.05f, 1.35f));
        }
    }

    public void _build_anim_map()
    {
        if ((_anim == null))
        {
            return;
        }
        List<string> avail = new List<string>(_anim.GetAnimationList());
        string find_clip(GArray candidates, string fallback = "")
        {
            foreach (Variant c_raw in candidates)
            {
                string c = str(c_raw);
                if (avail.Contains(c))
                {
                    return c;
                }
            }
            foreach (string a in avail)
            {
                string low = str(a).ToLower();
                foreach (Variant c_raw in candidates)
                {
                    string c = str(c_raw).ToLower();
                    if ((low.EndsWith(c) || low.Contains(c)))
                    {
                        return str(a);
                    }
                }
            }
            return fallback;
        }
        string idle_c = str(find_clip(new GArray { "Idle", "CharacterArmature|Idle", "AnimalArmature|Idle", "SpiderArmature|Spider_Idle", "RatArmature|Rat_Idle", "WaspArmature|Wasp_Flying" }, ((avail.Count > 0) ? str(avail[0]) : "")));
        _anim_map["idle"] = idle_c;
        _anim_map["walk"] = find_clip(new GArray { ((faction == Faction.HOSTILE) ? "Walking_D_Skeletons" : "Walking_A"), "Walking_A", "CharacterArmature|Walk", "AnimalArmature|Walk", "SpiderArmature|Spider_Walk", "RatArmature|Rat_Walk", "WaspArmature|Wasp_Flying", "Walk" }, idle_c);
        _anim_map["run"] = find_clip(new GArray { "Running_A", "CharacterArmature|Run", "CharacterArmature|Jump", "AnimalArmature|Gallop", "RatArmature|Rat_Run", "SpiderArmature|Spider_Walk", "WaspArmature|Wasp_Flying", "Run", "Jump" }, VStr(_anim_map["walk"]));
        _anim_map["attack"] = find_clip(new GArray { "1H_Melee_Attack_Chop", "CharacterArmature|Bite_Front", "AnimalArmature|Attack", "AnimalArmature|Attack_Headbutt", "SpiderArmature|Spider_Attack", "RatArmature|Rat_Attack", "WaspArmature|Wasp_Attack" }, idle_c);
        _anim_map["ranged"] = find_clip(new GArray { "1H_Ranged_Shoot", "Spellcast_Shoot", "1H_Melee_Attack_Chop" }, VStr(_anim_map["attack"]));
        _anim_map["spell"] = find_clip(new GArray { "Spellcast_Shoot", "1H_Ranged_Shoot" }, VStr(_anim_map["attack"]));
        _anim_map["block"] = find_clip(new GArray { "Block", "Idle_Combat", "Idle" }, idle_c);
        _anim_map["hit"] = find_clip(new GArray { "Hit_A", "CharacterArmature|HitReact", "CharacterArmature|HitRecieve", "AnimalArmature|Idle_HitReact_Left", "HitReact", "HitRecieve" }, idle_c);
        _anim_map["death"] = find_clip(new GArray { "Death_A", "CharacterArmature|Death", "AnimalArmature|Death", "SpiderArmature|Spider_Death", "RatArmature|Rat_Death", "WaspArmature|Wasp_Death", "Death" }, idle_c);
        _anim_map["interact"] = find_clip(new GArray { work_anim_hint, "Interact", "Use_Item", "PickUp", "Cheer", "Idle_2", "Dance" }, idle_c);
        _anim_map["cheer"] = find_clip(new GArray { "Cheer", "Interact", "Idle_2", "Dance" }, idle_c);
        _anim_map["pickup"] = find_clip(new GArray { "PickUp", "Interact", "Idle_2" }, idle_c);
        _anim_map["use_item"] = find_clip(new GArray { "Use_Item", "Interact", "Idle_2" }, idle_c);
        _anim_map["sit"] = find_clip(new GArray { "Sit_Chair_Idle", "Sit_Floor_Idle", "Idle" }, idle_c);
        _anim_map["eat"] = find_clip(new GArray { "AnimalArmature|Eating", "CharacterArmature|Duck", "AnimalArmature|Idle_2", "Idle" }, idle_c);
        _anim_map["awaken"] = find_clip(new GArray { "Skeletons_Awaken_Floor", "Idle" }, idle_c);
        _anim_map["jump"] = find_clip(new GArray { "SpiderArmature|Spider_Jump", "CharacterArmature|Jump", "Jump" }, "");
        foreach (Variant k in new GArray { "idle", "walk", "run", "interact", "cheer", "pickup", "use_item", "sit", "eat", "block" })
        {
            string cname = DStr(_anim_map, k, "");
            if ((!(string.IsNullOrEmpty(cname)) && _anim.HasAnimation(cname)))
            {
                Animation anim_res = _anim.GetAnimation(cname);
                if ((anim_res != null))
                {
                    anim_res.LoopMode = Animation.LoopModeEnum.Linear;
                }
            }
        }
        foreach (Variant k in new GArray { "attack", "ranged", "spell", "hit", "death", "awaken", "jump" })
        {
            string cname = DStr(_anim_map, k, "");
            if ((!(string.IsNullOrEmpty(cname)) && _anim.HasAnimation(cname)))
            {
                Animation anim_res = _anim.GetAnimation(cname);
                if ((anim_res != null))
                {
                    anim_res.LoopMode = Animation.LoopModeEnum.None;
                }
            }
        }
    }

    public void _play_anim(string key, bool force = false)
    {
        if ((_anim == null))
        {
            return;
        }
        string clip = str(DStr(_anim_map, key, ""));
        if (string.IsNullOrEmpty(clip))
        {
            return;
        }
        if (((force || (_current_anim != clip)) || !(_anim.IsPlaying())))
        {
            _current_anim = clip;
            _anim.Play(clip, 0.14f);
        }
    }

    public bool is_alive()
    {
        return ((ai_state != AIState.DEAD) && Visible);
    }

    public Vector3 get_muzzle_world()
    {
        if (((_muzzle_node != null) && is_instance_valid(_muzzle_node)))
        {
            return _muzzle_node.GlobalPosition;
        }
        return (GlobalPosition + new Vector3(0.0f, 1.35f, 0.0f));
    }

    public void trigger_hit_flash(Color col)
    {
        _flash_col = col;
        _flash_timer = 0.20f;
        foreach (MeshInstance3D mi in _meshes)
        {
            if ((is_instance_valid(mi) && (((mi.MaterialOverride != null) || (mi.GetSurfaceOverrideMaterialCount() > 0)))))
            {
                if (((mi.MaterialOverride != null) || (mi.GetActiveMaterial(0) != null)))
                {
                    mi.SetInstanceShaderParameter(new StringName("hit_flash"), new Vector4(col.R, col.G, col.B, 0.82f));
                }
            }
        }
    }

    public bool apply_damage(float amount, Vector2 push_xz, Node attacker = null, bool is_slime_hit = false)
    {
        if (riding || !is_alive() || !is_finite(amount) || amount <= 0f)
        {
            return false;
        }
        greeting_time = 0f;
        hp -= amount;
        _combat_show_timer = 7.0f;
        if ((is_finite(push_xz.X) && is_finite(push_xz.Y)))
        {
            knockback_xz = ((knockback_xz + push_xz)).LimitLength(14.0f);
        }
        bool attacker_is_slime = (is_slime_hit || ((attacker is Slime)));
        if (attacker_is_slime)
        {
            Node eco_p = GetParent();
            Slime sl_atk = ((attacker is Slime) ? (attacker as Slime) : (((eco_p != null) ? VObj<Slime>(eco_p.Get("player_slime")) : null)));
            if ((faction == Faction.HOSTILE))
            {
                if ((!(string.IsNullOrEmpty(pack_id.ToString())) && (eco_p != null)))
                {
                    if (eco_p.HasMethod("provoke_group"))
                    {
                        eco_p.Call("provoke_group", pack_id, 36.0f);
                    }
                    if (eco_p.HasMethod("rally_pack"))
                    {
                        eco_p.Call("rally_pack", this, default(Variant), sl_atk);
                    }
                }
            }
            else if ((faction == Faction.VILLAGE))
            {
                if (((eco_p != null) && eco_p.HasMethod("provoke_village")))
                {
                    eco_p.Call("provoke_village", 32.0f);
                }
            }
        }
        if ((hp <= 0.0f))
        {
            hp = 0.0f;
            _enter_death(attacker_is_slime);
            return true;
        }
        trigger_hit_flash(new Color(1.0f, 0.25f, 0.20f));
        if ((_action_lock <= 0.0f))
        {
            _play_anim("hit", true);
            _action_lock = 0.22f;
        }
        if (((attacker is LivingActor) && is_instance_valid(((LivingActor)attacker))))
        {
            LivingActor la = (((LivingActor)attacker) as LivingActor);
            if (((la.faction != faction) && (role != RoleKind.ANIMAL)))
            {
                target_actor = la;
                target_slime = null;
            }
        }
        else if (attacker_is_slime)
        {
            Node eco_p2 = GetParent();
            Slime sl_atk2 = ((attacker is Slime) ? (attacker as Slime) : (((eco_p2 != null) ? VObj<Slime>(eco_p2.Get("player_slime")) : null)));
            if ((faction == Faction.HOSTILE))
            {
                target_slime = sl_atk2;
                target_actor = null;
                if ((target_slime != null))
                {
                    ai_state = AIState.CHASE;
                }
            }
            else if ((faction == Faction.VILLAGE))
            {
                if (((role == RoleKind.GUARD) || (role == RoleKind.DOG)))
                {
                    target_slime = sl_atk2;
                    target_actor = null;
                    if ((target_slime != null))
                    {
                        ai_state = AIState.CHASE;
                    }
                }
                else
                {
                    target_slime = sl_atk2;
                    ai_state = AIState.FLEE;
                    _state_timer = 4.5f;
                }
            }
            else if ((role == RoleKind.ANIMAL))
            {
                target_slime = sl_atk2;
                ai_state = AIState.FLEE;
                _state_timer = 4.5f;
            }
        }
        return false;
    }

    public void _enter_death(bool killed_by_slime = false)
    {
        ai_state = AIState.DEAD;
        velocity_xz = Vector2.Zero;
        target_actor = null;
        target_slime = null;
        _combat_show_timer = 0.0f;
        trigger_hit_flash(new Color(1.0f, 0.15f, 0.15f));
        _play_anim("death", true);
        if (((_anim != null) && is_instance_valid(_anim)))
        {
            _anim.Advance(0.02f);
        }
        _respawn_timer = _rng.RandfRange(24.0f, 38.0f);
        if ((killed_by_slime && (((faction == Faction.HOSTILE) || (role == RoleKind.ANIMAL)))))
        {
            Node eco = GetParent();
            if (((eco != null) && eco.HasMethod("_on_slime_defeated_actor")))
            {
                eco.Call("_on_slime_defeated_actor", this);
            }
        }
    }

    public void respawn(Node ecosystem)
    {
        hp = max_hp;
        if (_absorptionAge >= 0f && is_instance_valid(_model_root))
        {
            _model_root.Transform = _restModel;
            _model_root.Visible = true;
        }
        _absorptionAge = -1f;
        _absorber = null;
        _slam_grace = greeting_time = 0f;
        velocity_xz = Vector2.Zero;
        knockback_xz = Vector2.Zero;
        vertical_vel = 0.0f;
        vertical_offset = 0.0f;
        target_actor = null;
        target_slime = null;
        _combat_show_timer = 0.0f;
        Visible = true;
        float spawn_y = (float)(((WorldEcosystem)ecosystem).sample_ground_y(home_xz.X, home_xz.Y, (role == RoleKind.FISHERMAN), subterranean_kind));
        if (!(is_finite(spawn_y)))
        {
            spawn_y = _cached_ground_y;
        }
        _last_ground_xz = home_xz;
        _cached_ground_y = spawn_y;
        _ai_accum_dt = 0.0f;
        GlobalPosition = new Vector3(home_xz.X, spawn_y, home_xz.Y);
        ai_state = (is_night_raider ? AIState.AWAKEN : AIState.SCHEDULE_IDLE);
        _state_timer = (is_night_raider ? 1.1f : 1.5f);
        _play_anim((is_night_raider ? "awaken" : "idle"), true);
        if (((_anim != null) && is_instance_valid(_anim)))
        {
            _anim.Advance(0.05f);
        }
    }

    public void step_ai(float dt, Node ecosystem, float rain_intensity, bool is_night, bool village_provoked)
    {
        if (riding) return;
        _slam_grace = maxf(0.0f, (_slam_grace - dt));
        _atk_cd = maxf(0.0f, (_atk_cd - dt));
        _leap_cd = maxf(0.0f, (_leap_cd - dt));
        _repath_cd = maxf(0.0f, (_repath_cd - dt));
        _action_lock = maxf(0.0f, (_action_lock - dt));
        _combat_show_timer = maxf(0.0f, (_combat_show_timer - dt));
        if ((_flash_timer > 0.0f))
        {
            _flash_timer = maxf(0.0f, (_flash_timer - dt));
            float a = (((_flash_timer / 0.20f)) * 0.82f);
            foreach (MeshInstance3D mi in _meshes)
            {
                if ((is_instance_valid(mi) && (((mi.MaterialOverride != null) || (mi.GetActiveMaterial(0) != null)))))
                {
                    mi.SetInstanceShaderParameter(new StringName("hit_flash"), new Vector4(_flash_col.R, _flash_col.G, _flash_col.B, a));
                }
            }
        }
        if ((ai_state == AIState.DEAD))
        {
            StepAbsorption(dt);
            _respawn_timer -= dt;
            if ((_respawn_timer <= 0.0f))
            {
                if ((is_night_raider && !(is_night)))
                {
                    Visible = false;
                    _respawn_timer = 4.0f;
                }
                else
                {
                    respawn(ecosystem);
                }
            }
            return;
        }
        if ((is_night_raider && !(is_night)))
        {
            ai_state = AIState.FLEE;
        }
        if ((ai_state == AIState.AWAKEN))
        {
            _state_timer -= dt;
            _play_anim("awaken");
            if ((_state_timer <= 0.0f))
            {
                ai_state = AIState.SCHEDULE_MOVE;
            }
            return;
        }
        Vector2 pos_xz = new Vector2(GlobalPosition.X, GlobalPosition.Z);
        _target_scan_cd -= dt;
        if ((role != RoleKind.ANIMAL))
        {
            if ((((target_actor != null) || (target_slime != null)) || (_target_scan_cd <= 0.0f)))
            {
                _target_scan_cd = 0.36f;
                _acquire_combat_target(pos_xz, ecosystem, village_provoked);
            }
        }
        else if (((ai_state != AIState.FLEE) && (_target_scan_cd <= 0.0f)))
        {
            _target_scan_cd = 0.36f;
            LivingActor predator = ((WorldEcosystem)ecosystem).find_nearest_enemy_in_radius(pos_xz, (int)(Faction.HOSTILE), 15.0f);
            if ((predator != null))
            {
                target_actor = predator;
                ai_state = AIState.FLEE;
                _state_timer = 4.0f;
            }
            else
            {
                Slime sl = ((WorldEcosystem)ecosystem).player_slime;
                if (is_instance_valid(sl) && !sl.is_dead && !sl.dev_mode && sl.motor != null)
                {
                    Vector3 delta = GlobalPosition - sl.GlobalPosition;
                    Vector2 toward = new(delta.X, delta.Z);
                    Vector2 speed = new(sl.motor.velocity.X, sl.motor.velocity.Z);
                    // A sprint on another floor, away from the herd, or behind
                    // the burrow wall should not set the whole meadow fleeing.
                    if (Mathf.Abs(delta.Y) < 2.2f && toward.LengthSquared() < 121f &&
                        speed.LengthSquared() > 30.25f && speed.Dot(toward.Normalized()) > 2.4f &&
                        sl.motor.ContactVisible(GlobalPosition + Vector3.Up * (.5f * body_height)))
                    {
                        target_slime = sl;
                        ai_state = AIState.FLEE;
                        _state_timer = 3.5f;
                    }
                }
            }
        }
        bool raining = (rain_intensity > 0.36f);
        if ((((raining && ((((role == RoleKind.MERCHANT) || (role == RoleKind.ARTISAN)) || (role == RoleKind.FISHERMAN)))) && (target_actor == null)) && (target_slime == null)))
        {
            if (((ai_state != AIState.SHELTER_RAIN) && (ai_state != AIState.FLEE)))
            {
                ai_state = AIState.SHELTER_RAIN;
                Vector2 sh = ((WorldEcosystem)ecosystem).nav_graph.get_nearest_shelter(pos_xz);
                _set_destination(sh, ((WorldEcosystem)ecosystem).nav_graph);
            }
        }
        Vector2 desired_vel = Vector2.Zero;
        float desired_yaw = Rotation.Y;
        AIState _m1 = ai_state;
        if (greeting_time > 0f && CanGreet)
        {
            greeting_time = Mathf.Max(0f, greeting_time - dt);
            desired_yaw = _greetingYaw;
        }
        else if (_m1 == AIState.SHELTER_RAIN)
        {
            Vector2 sh = ((WorldEcosystem)ecosystem).nav_graph.get_nearest_shelter(pos_xz);
            if ((pos_xz.DistanceTo(sh) > 2.2f))
            {
                desired_vel = _follow_path(pos_xz, (move_speed * 1.35f), ((WorldEcosystem)ecosystem).nav_graph);
                _play_anim("run");
            }
            else
            {
                _play_anim("idle");
            }
            if (!(raining))
            {
                ai_state = AIState.SCHEDULE_IDLE;
                _state_timer = 1.0f;
            }
        }
        else if (_m1 == AIState.FLEE)
        {
            _state_timer -= dt;
            Vector2 away_from = home_xz;
            if (((target_actor != null) && is_instance_valid(target_actor)))
            {
                away_from = new Vector2(target_actor.GlobalPosition.X, target_actor.GlobalPosition.Z);
            }
            else if (((target_slime != null) && is_instance_valid(target_slime)))
            {
                away_from = new Vector2(target_slime.GlobalPosition.X, target_slime.GlobalPosition.Z);
            }
            Vector2 dir = ((pos_xz - away_from));
            dir = ((dir.LengthSquared() > 0.01f) ? dir.Normalized() : new Vector2(1.0f, 0.0f));
            if ((is_night_raider && !(is_night)))
            {
                dir = ((home_xz - pos_xz)).Normalized();
                if ((pos_xz.DistanceTo(home_xz) < 4.0f))
                {
                    Visible = false;
                    ai_state = AIState.DEAD;
                    _respawn_timer = 5.0f;
                    return;
                }
            }
            desired_vel = (dir * run_speed);
            _play_anim("run");
            if ((_state_timer <= 0.0f))
            {
                target_actor = null;
                target_slime = null;
                ai_state = AIState.SCHEDULE_IDLE;
                _state_timer = 1.5f;
            }
        }
        else if (_m1 == AIState.CHASE || _m1 == AIState.ATTACK)
        {
            Vector2 tgt_xz = Vector2.Zero;
            bool tgt_valid = false;
            float tgt_rad = 0.55f;
            if ((((target_actor != null) && is_instance_valid(target_actor)) && target_actor.is_alive()))
            {
                tgt_xz = new Vector2(target_actor.GlobalPosition.X, target_actor.GlobalPosition.Z);
                tgt_rad = target_actor.body_radius;
                tgt_valid = true;
            }
            else if ((((target_slime != null) && is_instance_valid(target_slime)) && !(target_slime.is_dead)))
            {
                tgt_xz = new Vector2(target_slime.GlobalPosition.X, target_slime.GlobalPosition.Z);
                tgt_rad = (1.15f * target_slime.slime_scale);
                tgt_valid = true;
            }
            if (!(tgt_valid))
            {
                target_actor = null;
                target_slime = null;
                ai_state = AIState.SCHEDULE_IDLE;
                _state_timer = 1.0f;
            }
            else
            {
                float dist = pos_xz.DistanceTo(tgt_xz);
                bool over_leash = ((leash_radius > 0.0f) && (pos_xz.DistanceTo(territory_center) > leash_radius));
                if (((dist > (aggro_range * 1.45f)) || over_leash))
                {
                    target_actor = null;
                    target_slime = null;
                    ai_state = AIState.SCHEDULE_MOVE;
                    _path = new List<Vector2>(Array.Empty<Vector2>());
                    _state_timer = 1.0f;
                }
                else if ((dist <= (attack_range + tgt_rad)))
                {
                    ai_state = AIState.ATTACK;
                    Vector2 look_d = ((tgt_xz - pos_xz));
                    if ((look_d.LengthSquared() > 0.001f))
                    {
                        desired_yaw = atan2(look_d.X, look_d.Y);
                    }
                    if (((_atk_cd <= 0.0f) && (_action_lock <= 0.0f)))
                    {
                        _perform_attack(ecosystem);
                        _atk_cd = (attack_cooldown * _rng.RandfRange(0.88f, 1.15f));
                        _action_lock = 0.42f;
                    }
                    else if ((_action_lock <= 0.0f))
                    {
                        _play_anim(((role == RoleKind.GUARD) ? "block" : "idle"));
                    }
                }
                else
                {
                    ai_state = AIState.CHASE;
                    if ((_repath_cd <= 0.0f))
                    {
                        _set_destination(tgt_xz, ((WorldEcosystem)ecosystem).nav_graph);
                        _repath_cd = 0.45f;
                    }
                    desired_vel = _follow_path(pos_xz, run_speed, ((WorldEcosystem)ecosystem).nav_graph);
                    if ((((((!(string.IsNullOrEmpty(str(DStr(_anim_map, "jump", "")))) && (dist >= 4.2f)) && (dist <= 11.0f)) && (_leap_cd <= 0.0f)) && (_action_lock <= 0.0f)) && (vertical_offset <= 0.05f)))
                    {
                        Vector2 pounce_d = ((tgt_xz - pos_xz)).Normalized();
                        vertical_vel = 5.0f;
                        knockback_xz += (pounce_d * 6.8f);
                        _leap_cd = _rng.RandfRange(3.6f, 5.8f);
                        _action_lock = 0.45f;
                        _play_anim("jump", true);
                    }
                    else if ((_action_lock <= 0.0f))
                    {
                        _play_anim("run");
                    }
                }
            }
        }
        else if (_m1 == AIState.SCHEDULE_MOVE)
        {
            if (((_path.Count == 0) || (_path_idx >= _path.Count)))
            {
                _pick_next_schedule_destination(pos_xz, ecosystem, is_night);
            }
            else
            {
                Vector2 goal_xz = _path[(_path.Count - 1)];
                if (pos_xz.DistanceTo(goal_xz) < (((WorldEcosystem)ecosystem).nav_graph.InMarket(pos_xz) ? .36f : 1.35f))
                {
                    _path = new List<Vector2>(Array.Empty<Vector2>());
                    ai_state = (((((role == RoleKind.MERCHANT) || (role == RoleKind.ARTISAN)) || (role == RoleKind.FISHERMAN))) ? AIState.SCHEDULE_WORK : AIState.SCHEDULE_IDLE);
                    _state_timer = ((((role == RoleKind.MERCHANT) || (role == RoleKind.ARTISAN))) ? _rng.RandfRange(4.5f, 9.0f) : _rng.RandfRange(2.8f, 6.2f));
                    if (has_facing_hint)
                    {
                        desired_yaw = facing_hint_yaw;
                    }
                }
                else
                {
                    desired_vel = _follow_path(pos_xz, move_speed, ((WorldEcosystem)ecosystem).nav_graph);
                    _play_anim("walk");
                }
            }
        }
        else if (_m1 == AIState.SCHEDULE_WORK)
        {
            _state_timer -= dt;
            if (has_facing_hint)
            {
                desired_yaw = facing_hint_yaw;
            }
            _play_anim(_work_anim_key());
            if ((_state_timer <= 0.0f))
            {
                ai_state = AIState.SCHEDULE_MOVE;
                _pick_next_schedule_destination(pos_xz, ecosystem, is_night);
            }
        }
        else if (_m1 == AIState.SCHEDULE_IDLE)
        {
            _state_timer -= dt;
            if (((role == RoleKind.ANIMAL) && (_rng.Randf() < 0.04f)))
            {
                _play_anim("eat");
            }
            else
            {
                _play_anim(((((role == RoleKind.ANIMAL) && (_current_anim == DStr(_anim_map, "eat", "")))) ? "eat" : "idle"));
            }
            if ((_state_timer <= 0.0f))
            {
                ai_state = AIState.SCHEDULE_MOVE;
                _pick_next_schedule_destination(pos_xz, ecosystem, is_night);
            }
        }
        Vector2 sep = ((WorldEcosystem)ecosystem).compute_separation(this, pos_xz);
        desired_vel += (sep * 2.4f);
        knockback_xz = knockback_xz.MoveToward(Vector2.Zero, (dt * 16.0f)).LimitLength(14.0f);
        Vector2 step_v = (desired_vel + knockback_xz);
        if ((!(is_finite(step_v.X)) || !(is_finite(step_v.Y))))
        {
            step_v = Vector2.Zero;
            knockback_xz = Vector2.Zero;
        }
        if ((desired_vel.LengthSquared() > 0.09f))
        {
            desired_yaw = atan2(desired_vel.X, desired_vel.Y);
        }
        if ((absf(VFloat(angle_difference(Rotation.Y, desired_yaw))) > 1e-4f))
        {
            Rotation = Rotation with { Y = lerp_angle(Rotation.Y, desired_yaw, clampf((dt * 9.0f), 0.0f, 1.0f)) };
        }
        Vector2 new_xz = (pos_xz + (step_v * dt));
        if ((!(is_finite(new_xz.X)) || !(is_finite(new_xz.Y))))
        {
            new_xz = pos_xz;
        }
        if (has_room_bounds)
        {
            new_xz.X = clampf(new_xz.X, room_min_xz.X, room_max_xz.X);
            new_xz.Y = clampf(new_xz.Y, room_min_xz.Y, room_max_xz.Y);
        }
        if (subterranean_kind == 0 && step_v.LengthSquared() > 0f)
            new_xz = ((WorldEcosystem)ecosystem).nav_graph.MarketStep(pos_xz, new_xz);
        if ((new_xz.DistanceSquaredTo(_last_ground_xz) > 1e-7f))
        {
            bool is_fisherman = ((role == RoleKind.FISHERMAN));
            float probe_y = (float)(((WorldEcosystem)ecosystem).sample_ground_y(new_xz.X, new_xz.Y, is_fisherman, subterranean_kind));
            if (!(is_finite(probe_y)))
            {
                probe_y = _cached_ground_y;
            }
            if (((probe_y < 0.15f) && (role != RoleKind.BEAST)))
            {
                if ((pos_xz.DistanceSquaredTo(_last_ground_xz) > 1e-7f))
                {
                    float fallback_y = (float)(((WorldEcosystem)ecosystem).sample_ground_y(pos_xz.X, pos_xz.Y, is_fisherman, subterranean_kind));
                    if (is_finite(fallback_y))
                    {
                        _cached_ground_y = fallback_y;
                    }
                    _last_ground_xz = pos_xz;
                }
            }
            else
            {
                GlobalPosition = GlobalPosition with { X = new_xz.X, Z = new_xz.Y };
                _cached_ground_y = probe_y;
                _last_ground_xz = new_xz;
            }
        }
        // The procedural gait was always reading zero velocity. Measure what
        // actually moved, after room bounds and shore rejection, not intent.
        Vector3 moved = GlobalPosition;
        velocity_xz = (new Vector2(moved.X, moved.Z) - pos_xz) / Mathf.Max(dt, .0001f);
        vertical_vel = clampf(vertical_vel, -30.0f, 14.0f);
        if (((vertical_offset > 0.0f) || (vertical_vel > 0.0f)))
        {
            vertical_vel -= (22.0f * dt);
            vertical_offset += (vertical_vel * dt);
            if ((vertical_offset <= 0.0f))
            {
                vertical_offset = 0.0f;
                vertical_vel = 0.0f;
            }
        }
        float target_y = (_cached_ground_y + vertical_offset);
        if ((is_finite(target_y) && (absf((GlobalPosition.Y - target_y)) > 1e-5f)))
        {
            GlobalPosition = GlobalPosition with { Y = target_y };
        }
    }

    public void step_animation_lod(float delta, float dist_sq, int frame_idx, bool cave_hidden)
    {
        if (!(Visible))
        {
            return;
        }
        float shadow_sq = (is_small_critter ? 1024.0f : 3025.0f);
        bool show_shadows = ((_on_screen && !(cave_hidden)) && (dist_sq < shadow_sq));
        if ((show_shadows != _shadows_on))
        {
            _shadows_on = show_shadows;
            GeometryInstance3D.ShadowCastingSetting mode = (show_shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off);
            foreach (MeshInstance3D mi in _meshes)
            {
                if (is_instance_valid(mi))
                {
                    mi.CastShadow = mode;
                }
            }
        }
        float freeze_sq = (is_small_critter ? 4900.0f : 8100.0f);
        if (((cave_hidden || !(_on_screen)) || (dist_sq >= freeze_sq)))
        {
            _anim_accum_dt = 0.0f;
            return;
        }
        if (riding || _absorptionAge >= 0f) return;
        if (((_anim == null) || !(is_instance_valid(_anim))))
        {
            if ((((_model_root != null) && is_instance_valid(_model_root)) && !(string.IsNullOrEmpty(proc_gait))))
            {
                float spd = velocity_xz.Length();
                if ((spd > 0.15f))
                {
                    float freq = ((proc_gait == "hop") ? 10.5f : 6.8f);
                    _proc_phase += ((delta * freq) * clampf((spd / maxf(move_speed, 0.8f)), 0.7f, 1.8f));
                    if ((proc_gait == "hop"))
                    {
                        float hop = absf(sin(_proc_phase));
                        _model_root.Position = _model_root.Position with { Y = (_model_base_y + (hop * 0.16f)) };
                        _model_root.Rotation = _model_root.Rotation with { X = (cos(_proc_phase) * 0.14f) };
                        _model_root.Rotation = _model_root.Rotation with { Z = 0.0f };
                    }
                    else
                    {
                        _model_root.Position = _model_root.Position with { Y = (_model_base_y + (absf(sin(_proc_phase)) * 0.035f)) };
                        _model_root.Rotation = _model_root.Rotation with { Z = (sin(_proc_phase) * 0.13f) };
                        _model_root.Rotation = _model_root.Rotation with { X = 0.0f };
                    }
                }
                else
                {
                    _proc_phase += (delta * 2.4f);
                    _model_root.Position = _model_root.Position with { Y = lerpf(_model_root.Position.Y, (_model_base_y + (sin(_proc_phase) * 0.012f)), minf((delta * 10.0f), 1.0f)) };
                    _model_root.Rotation = _model_root.Rotation with { X = lerpf(_model_root.Rotation.X, 0.0f, minf((delta * 10.0f), 1.0f)) };
                    _model_root.Rotation = _model_root.Rotation with { Z = lerpf(_model_root.Rotation.Z, 0.0f, minf((delta * 10.0f), 1.0f)) };
                }
            }
            return;
        }
        _anim_accum_dt += delta;
        if ((dist_sq < 576.0f))
        {
            _anim.Advance(_anim_accum_dt);
            _anim_accum_dt = 0.0f;
        }
        else if ((dist_sq < 2025.0f))
        {
            if ((((((actor_idx + frame_idx)) & 1)) == 0) || (_anim_accum_dt >= 0.033f))
            {
                _anim.Advance(_anim_accum_dt);
                _anim_accum_dt = 0.0f;
            }
        }
        else
        {
            if ((_anim_accum_dt >= 0.05f))
            {
                _anim.Advance(minf(_anim_accum_dt, 0.1f));
                _anim_accum_dt = 0.0f;
            }
        }
    }

    public void _acquire_combat_target(Vector2 pos_xz, Node ecosystem, bool village_provoked)
    {
        if ((((target_actor != null) && is_instance_valid(target_actor)) && target_actor.is_alive()))
        {
            if ((pos_xz.DistanceTo(new Vector2(target_actor.GlobalPosition.X, target_actor.GlobalPosition.Z)) <= (aggro_range * 1.4f)))
            {
                return;
            }
            target_actor = null;
        }
        if ((faction == Faction.VILLAGE))
        {
            LivingActor mob = ((WorldEcosystem)ecosystem).find_nearest_enemy_in_radius(pos_xz, (int)(Faction.HOSTILE), aggro_range);
            if ((mob != null))
            {
                if ((((role == RoleKind.GUARD) || (role == RoleKind.DOG)) || (((role == RoleKind.ARTISAN) && (pos_xz.DistanceTo(new Vector2(mob.GlobalPosition.X, mob.GlobalPosition.Z)) < 10.0f)))))
                {
                    target_actor = mob;
                    target_slime = null;
                    ai_state = AIState.CHASE;
                    return;
                }
                else
                {
                    if ((pos_xz.DistanceTo(new Vector2(mob.GlobalPosition.X, mob.GlobalPosition.Z)) < 11.0f))
                    {
                        target_actor = mob;
                        ai_state = AIState.FLEE;
                        _state_timer = 3.5f;
                    }
                    return;
                }
            }
            if (village_provoked)
            {
                Node3D sl = VObj<Node3D>(ecosystem.Get("player_slime"));
                if ((((sl != null) && is_instance_valid(sl)) && !(VBool(sl.Get("is_dead")))))
                {
                    float d_sl = pos_xz.DistanceTo(new Vector2(sl.GlobalPosition.X, sl.GlobalPosition.Z));
                    if (((role == RoleKind.GUARD) || (role == RoleKind.DOG)))
                    {
                        if ((d_sl <= aggro_range))
                        {
                            target_slime = (sl as Slime);
                            ai_state = AIState.CHASE;
                            return;
                        }
                    }
                    else if ((d_sl < 9.5f))
                    {
                        target_slime = (sl as Slime);
                        ai_state = AIState.FLEE;
                        _state_timer = 3.5f;
                        return;
                    }
                }
            }
            else
            {
                target_slime = null;
            }
        }
        else if ((faction == Faction.HOSTILE))
        {
            LivingActor npc = ((WorldEcosystem)ecosystem).find_nearest_enemy_in_radius(pos_xz, (int)(Faction.VILLAGE), aggro_range);
            float d_npc = ((npc == null) ? INF : pos_xz.DistanceTo(new Vector2(npc.GlobalPosition.X, npc.GlobalPosition.Z)));
            Node3D sl = VObj<Node3D>(ecosystem.Get("player_slime"));
            float d_slime = INF;
            bool slime_provoked = ((!(string.IsNullOrEmpty(pack_id.ToString())) && ecosystem.HasMethod("is_group_provoked")) && VBool(ecosystem.Call("is_group_provoked", pack_id)));
            if (!(slime_provoked))
            {
                target_slime = null;
            }
            else if ((((sl != null) && is_instance_valid(sl)) && !(VBool(sl.Get("is_dead")))))
            {
                d_slime = pos_xz.DistanceTo(new Vector2(sl.GlobalPosition.X, sl.GlobalPosition.Z));
                if (((subterranean_kind != 0) && (absf((sl.GlobalPosition.Y - GlobalPosition.Y)) > 7.5f)))
                {
                    d_slime = INF;
                }
            }
            if (((slime_provoked && (d_slime <= aggro_range)) && (((npc == null) || (d_slime <= (d_npc + 4.0f))))))
            {
                target_slime = (sl as Slime);
                target_actor = null;
                ai_state = AIState.CHASE;
                if (!(string.IsNullOrEmpty(pack_id.ToString())))
                {
                    ((WorldEcosystem)ecosystem).rally_pack(this, null, target_slime);
                }
            }
            else if ((npc != null))
            {
                target_actor = npc;
                target_slime = null;
                ai_state = AIState.CHASE;
                if (!(string.IsNullOrEmpty(pack_id.ToString())))
                {
                    ((WorldEcosystem)ecosystem).rally_pack(this, target_actor, null);
                }
            }
        }
    }

    public void _perform_attack(Node ecosystem)
    {
        if ((attack_kind == AttackKind.MELEE))
        {
            _play_anim("attack", true);
            Vector2 pos_xz = new Vector2(GlobalPosition.X, GlobalPosition.Z);
            if ((((target_actor != null) && is_instance_valid(target_actor)) && target_actor.is_alive()))
            {
                Vector2 t_xz = new Vector2(target_actor.GlobalPosition.X, target_actor.GlobalPosition.Z);
                Vector2 delta_xz = (t_xz - pos_xz);
                Vector2 push = ((((delta_xz.LengthSquared() > 0.0001f) ? delta_xz.Normalized() : new Vector2(sin(Rotation.Y), cos(Rotation.Y)))) * 4.5f);
                target_actor.apply_damage(attack_damage, push, this, false);
            }
            else if ((((target_slime != null) && is_instance_valid(target_slime)) && !(target_slime.is_dead)))
            {
                Vector2 s_xz = new Vector2(target_slime.GlobalPosition.X, target_slime.GlobalPosition.Z);
                Vector2 delta_s = (s_xz - pos_xz);
                Vector2 dir = ((delta_s.LengthSquared() > 0.0001f) ? delta_s.Normalized() : new Vector2(sin(Rotation.Y), cos(Rotation.Y)));
                Vector3 origin = GlobalPosition + Vector3.Up * (body_height * .50f);
                if (target_slime.motor == null || target_slime.dev_mode ||
                    target_slime.model.contact_radius(GlobalPosition.Y, GlobalPosition.Y + body_height, out _) <= 0f ||
                    !target_slime.motor.ContactVisible(origin)) return;
                ((WorldEcosystem)ecosystem).damage_player_slime(target_slime, new Vector3((dir.X * 5.2f), 2.2f, (dir.Y * 5.2f)), (attack_damage * 0.045f), display_name);
            }
        }
        else
        {
            string anim_key = ((attack_kind == AttackKind.RANGED_SPELL) ? "spell" : "ranged");
            _play_anim(anim_key, true);
            Vector3 origin = get_muzzle_world();
            Vector3 fwd_fb = new Vector3(sin(Rotation.Y), 0.0f, cos(Rotation.Y));
            Vector3 aim_pos = (origin + (fwd_fb * 8.0f));
            if (((target_actor != null) && is_instance_valid(target_actor)))
            {
                aim_pos = (target_actor.GlobalPosition + new Vector3(0.0f, 1.05f, 0.0f));
            }
            else if (((target_slime != null) && is_instance_valid(target_slime)))
            {
                aim_pos = (target_slime.GlobalPosition + new Vector3(0.0f, 0.5f, 0.0f));
            }
            Vector3 aim_diff = (aim_pos - origin);
            Vector3 fire_dir = ((aim_diff.LengthSquared() > 0.0001f) ? aim_diff.Normalized() : fwd_fb);
            ((WorldEcosystem)ecosystem).spawn_projectile(this, origin, fire_dir, (attack_kind == AttackKind.RANGED_SPELL), attack_damage);
        }
    }

    public void _set_destination(Vector2 dest_xz, VillageNavGraph nav)
    {
        Vector2 from_xz = new Vector2(GlobalPosition.X, GlobalPosition.Z);
        _path = new List<Vector2>(nav.compute_path_2d(from_xz, dest_xz));
        _path_idx = 0;
    }

    public Vector2 _follow_path(Vector2 pos_xz, float spd, VillageNavGraph _nav)
    {
        float reach = _nav.InMarket(pos_xz) ? .31f : 1.25f;
        while (_path_idx < _path.Count && pos_xz.DistanceTo(_path[_path_idx]) < reach)
        {
            _path_idx += 1;
        }
        if ((_path_idx >= _path.Count))
        {
            return Vector2.Zero;
        }
        Vector2 d = (_path[_path_idx] - pos_xz);
        return ((d.LengthSquared() > 0.001f) ? (d.Normalized() * spd) : Vector2.Zero);
    }

    public string _work_anim_key()
    {
        string _m2 = work_anim_hint;
        if (_m2 == "Sit_Chair_Idle")
        {
            return "sit";
        }
        else if (_m2 == "Cheer")
        {
            return "cheer";
        }
        else if (_m2 == "PickUp")
        {
            return "pickup";
        }
        else if (_m2 == "Use_Item")
        {
            return "use_item";
        }
        else
        {
            return "interact";
        }
    }

    public void _pick_next_schedule_destination(Vector2 _pos_xz, Node ecosystem, bool is_night)
    {
        has_facing_hint = false;
        facing_hint_yaw = 0.0f;
        if (!((patrol_points.Count == 0)))
        {
            patrol_cursor = (((patrol_cursor + 1)) % patrol_points.Count);
            _set_destination(patrol_points[patrol_cursor], ((WorldEcosystem)ecosystem).nav_graph);
            return;
        }
        if ((territory_radius > 0.0f))
        {
            float t_ang = _rng.RandfRange(0.0f, TAU);
            float t_rad = _rng.RandfRange(minf(3.0f, (territory_radius * 0.25f)), territory_radius);
            Vector2 t_dest = (territory_center + new Vector2((cos(t_ang) * t_rad), (sin(t_ang) * t_rad)));
            if (has_room_bounds)
            {
                t_dest.X = clampf(t_dest.X, room_min_xz.X, room_max_xz.X);
                t_dest.Y = clampf(t_dest.Y, room_min_xz.Y, room_max_xz.Y);
            }
            if (((float)(((WorldEcosystem)ecosystem).sample_ground_y(t_dest.X, t_dest.Y, false, subterranean_kind)) < 0.6f))
            {
                t_dest = home_xz;
            }
            _set_destination(t_dest, ((WorldEcosystem)ecosystem).nav_graph);
            return;
        }
        if ((role == RoleKind.RAIDER))
        {
            List<Vector2> gates = ((WorldEcosystem)ecosystem).nav_graph.get_gate_approaches();
            Vector3 target_pt = VillageBuilder.VILLAGE_CENTER;
            Vector2 dest_xz = new Vector2(target_pt.X, target_pt.Z);
            if ((is_night && (_rng.Randf() < 0.72f)))
            {
                dest_xz += new Vector2(_rng.RandfRange(-18.0f, 18.0f), _rng.RandfRange(-18.0f, 18.0f));
            }
            else if (!((gates.Count == 0)))
            {
                dest_xz = gates[_rng.RandiRange(0, (gates.Count - 1))];
            }
            _set_destination(dest_xz, ((WorldEcosystem)ecosystem).nav_graph);
            return;
        }
        if ((((role == RoleKind.ANIMAL) || (role == RoleKind.BEAST)) || (role == RoleKind.DOG)))
        {
            float ang = _rng.RandfRange(0.0f, TAU);
            float max_r = ((role == RoleKind.DOG) ? 10.5f : (((role == RoleKind.ANIMAL) ? 32.0f : 24.0f)));
            float min_r = ((role == RoleKind.DOG) ? 2.5f : 6.0f);
            float rad = _rng.RandfRange(min_r, max_r);
            Vector2 dest = (home_xz + new Vector2((cos(ang) * rad), (sin(ang) * rad)));
            if (((float)(((WorldEcosystem)ecosystem).sample_ground_y(dest.X, dest.Y, false)) < 0.6f))
            {
                dest = home_xz;
            }
            _set_destination(dest, ((WorldEcosystem)ecosystem).nav_graph);
            return;
        }
        if ((has_initial_facing && (((((role == RoleKind.MERCHANT) && (_rng.Randf() < 0.65f))) || (((role == RoleKind.ARTISAN) && (_rng.Randf() < 0.35f)))))))
        {
            facing_hint_yaw = initial_facing_yaw;
            has_facing_hint = true;
            GArray stall_anims = new GArray { "Interact", "Cheer", "Use_Item" };
            work_anim_hint = VStr(stall_anims[_rng.RandiRange(0, (stall_anims.Count - 1))]);
            _set_destination(home_xz, ((WorldEcosystem)ecosystem).nav_graph);
            return;
        }
        List<GDict> social = ((WorldEcosystem)ecosystem).nav_graph.get_social_spots();
        if (!((social.Count == 0)))
        {
            GDict pick = social[_rng.RandiRange(0, (social.Count - 1))];
            facing_hint_yaw = VFloat(pick["yaw"]);
            has_facing_hint = true;
            work_anim_hint = str(pick["anim"]);
            _set_destination(VVec2(pick["pos"]), ((WorldEcosystem)ecosystem).nav_graph);
        }
        else
        {
            _set_destination(home_xz, ((WorldEcosystem)ecosystem).nav_graph);
        }
    }
}
