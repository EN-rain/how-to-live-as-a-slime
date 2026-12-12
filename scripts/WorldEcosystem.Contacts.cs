using Godot;

namespace HowToLiveAsASlime;

public partial class WorldEcosystem
{
    private LivingActor _candidate, _passenger;
    private bool _useRequested;
    private float _rideAt;
    private Vector3 _pickupPoint, _passengerScale, _rideLastSafe;
    private SlimeHud _contactHud;
    private string _activeAction, _socialAction, _passengerAction;
    private PhysicsShapeQueryParameters3D _landingQuery;
    private CapsuleShape3D _clearance;
    private bool _returnPending;
    private ulong _returnAfter;
    private uint _returnDelay;
    private TerritoryExchanges _stations;
    private static readonly Color Speech = new("f4e7bc");

    private static bool Playable(Slime slime) => IsInstanceValid(slime) && slime.motor != null &&
        slime.model != null && !slime.is_dead && !slime.dev_mode && !slime.is_merging &&
        !slime.is_fissioning && !slime.is_budding;

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo || keyEvent.CtrlPressed ||
            keyEvent.AltPressed || keyEvent.MetaPressed || (keyEvent.PhysicalKeycode != Key.F &&
            (keyEvent.PhysicalKeycode != Key.None || keyEvent.Keycode != Key.F))) return;
        if (_returnPending || GetTree().Paused || !Playable(player_slime) || player_slime._is_hud_menu_open() ||
            (_passenger == null && _candidate == null) ||
            (_stations != null && _stations.HasStop(player_slime.GlobalPosition))) return;
        // Validate proximity, sight and landing clearance in the next physics
        // tick, never in an input callback while the physics space is locked.
        _useRequested = true;
        GetViewport().SetInputAsHandled();
    }

    private void EndContactSession()
    {
        _useRequested = false;
        if (_passenger != null || _returnPending) RequestPassengerReturn();
        ShowHint(null);
    }

    // Keep main's combat and overlap callbacks. This small interaction pass
    // only handles carrying; timing and placement live in StepPassenger.
    private void StepPassengerInteraction()
    {
        Slime slime = player_slime;
        if (!Playable(slime))
        {
            EndContactSession();
            return;
        }

        bool useRequested = _useRequested;
        _useRequested = false;
        if (_returnPending || IsInstanceValid(_passenger))
        {
            StepPassenger(slime, useRequested);
            ShowHint(null);
            return;
        }

        LivingActor nearest = FindPassenger(slime);
        if (useRequested && nearest != null && nearest == _candidate && !slime._is_hud_menu_open())
        {
            Scoop(slime, nearest);
            nearest = null;
        }
        ShowHint(nearest);
    }

    private LivingActor FindPassenger(Slime slime)
    {
        Vector2 velocity = new(slime.motor.velocity.X, slime.motor.velocity.Z);
        if (!slime.motor.on_ground || slime.motor.in_water || velocity.LengthSquared() >= 16f ||
            _village_provoked_timer > 0f || (_stations?.HasStop(slime.GlobalPosition) ?? false)) return null;

        Vector3 foot = slime.model.foot;
        Vector2 center = new(foot.X, foot.Z);
        Vector2 facing = new(slime._crawl_dir.X, slime._crawl_dir.Z);
        Vector2I cell = _cell_of(center);
        int span = Mathf.Max(1, Mathf.CeilToInt((slime.model.semi_a + 2.8f) / SPATIAL_CELL_SIZE));
        LivingActor nearest = null;
        float bestScore = float.PositiveInfinity;
        for (int x = -span; x <= span; x++)
        for (int z = -span; z <= span; z++)
        {
            if (!_spatialGrid.TryGetValue(PackCell(cell.X + x, cell.Y + z), out var bucket)) continue;
            foreach (LivingActor actor in bucket)
            {
                if (!CanPickUp(slime, actor, out Vector2 offset)) continue;
                float score = offset.Length() - offset.Normalized().Dot(facing) * .36f - (actor == _candidate ? .18f : 0f);
                if (score >= bestScore) continue;
                if (!slime.motor.ContactVisible(actor.GlobalPosition + Vector3.Up * actor.body_height * .5f)) continue;
                nearest = actor;
                bestScore = score;
            }
        }
        return nearest;
    }

    private static bool CanPickUp(Slime slime, LivingActor actor, out Vector2 offset)
    {
        offset = default;
        if (!IsInstanceValid(actor) || actor.IsQueuedForDeletion() || !actor.IsVisibleInTree() ||
            actor.riding || !actor.is_alive() ||
            !Fits(slime, actor) || actor.target_slime != null || actor.target_actor != null ||
            actor._action_lock > 0f || actor.vertical_offset >= .05f ||
            actor.ai_state is not (LivingActor.AIState.SCHEDULE_IDLE or LivingActor.AIState.SCHEDULE_WORK or
                LivingActor.AIState.SCHEDULE_MOVE)) return false;
        Vector3 delta = actor.GlobalPosition - slime.model.foot;
        if (!delta.IsFinite() || delta.Y > slime.model.full_height || delta.Y + actor.body_height < 0f) return false;
        offset = new Vector2(delta.X, delta.Z);
        float reach = slime.model.semi_a + actor.body_radius + 1.35f;
        return offset.LengthSquared() < reach * reach;
    }

    private void ShowHint(LivingActor actor)
    {
        if (_candidate != actor)
        {
            _candidate = actor;
            _socialAction = actor == null ? null : $"Scoop {actor.display_name}";
        }
        string next = IsInstanceValid(_passenger) ? _passengerAction : _socialAction;
        if (next != null && Playable(player_slime) && (_stations?.HasStop(player_slime.GlobalPosition) ?? false))
            next = null;
        if (!IsInsideTree() || (next == _activeAction && IsInstanceValid(_contactHud))) return;
        if (!IsInstanceValid(_contactHud)) _contactHud = GetTree().GetFirstNodeInGroup("hud") as SlimeHud;
        if (_contactHud == null) return;
        _activeAction = next;
        _contactHud.SetWorldAction(next, Speech);
    }

    private void StepPassenger(Slime slime, bool useRequested)
    {
        if (_returnPending || slime.GlobalPosition.DistanceSquaredTo(_rideLastSafe) > 25f ||
            slime.motor.in_water || !Fits(slime, _passenger) ||
            !InHabitat(_passenger, slime.model.foot, 2.65f))
        {
            RequestPassengerReturn();
            return;
        }

        if (!useRequested && (Engine.GetPhysicsFrames() % 6 != 0 || !slime.motor.on_ground)) return;
        if (TrySetDown(slime, _passenger, out Vector3 landing))
        {
            _rideLastSafe = landing;
            if (useRequested) ReleasePassenger(landing);
            return;
        }

        if (!useRequested) return;
        // This coordinate may have been clear several frames ago. A blocked
        // manual request must not turn into a deferred drop behind the player.
        if (TryLanding(_passenger, _rideLastSafe, slime, out landing))
            ReleasePassenger(landing);
        else
            GetTree().CallGroup("hud", "show_toast", "Move to clear ground and press F again.", Speech, 2.2f);
    }

    private static bool Fits(Slime slime, LivingActor actor) =>
        actor.can_ride && actor.role == LivingActor.RoleKind.ANIMAL &&
        actor.faction == LivingActor.Faction.NEUTRAL &&
        actor.body_height < slime.model.full_height * .96f && actor.body_radius < slime.model.semi_a * .80f;

    private void Scoop(Slime slime, LivingActor actor)
    {
        _passenger = actor;
        _rideAt = slime.time;
        _pickupPoint = _rideLastSafe = actor.GlobalPosition;
        _passengerScale = actor.Scale;
        actor.riding = true;
        actor.knockback_xz = actor.velocity_xz = Vector2.Zero;
        actor._play_anim("idle", true);
        Vector3 toward = (_pickupPoint - slime.model.center()).Normalized();
        slime.trigger_poke(toward * slime.tuning.reference_radius, -toward * .65f);
        _passengerAction = $"Set down {actor.display_name}";
    }

    private void RenderCompanion()
    {
        if (_returnPending || _passenger == null || !IsInstanceValid(_passenger) || !IsInstanceValid(player_slime)) return;
        float age = player_slime.time - _rideAt;
        float blend = Mathf.SmoothStep(0f, .32f, age);
        float size = Mathf.Lerp(1f, .91f, blend);
        _passenger.Scale = _passengerScale * size;
        // The paws are nested in the moving crest; head and ears break the
        // meniscus instead of vanishing behind the bright opaque slime core.
        float relief = player_slime.model.full_height * (.47f - player_slime.splat_x * .21f);
        Vector3 seat = player_slime.get_visual_position() + Vector3.Up *
            (relief - .37f * _passenger.body_height + .026f * Mathf.Sin(age * 5f));
        _passenger.GlobalPosition = _pickupPoint.Lerp(seat, blend) +
            Vector3.Up * (.24f * Mathf.Sin(Mathf.Pi * blend));
    }

    private static bool InHabitat(LivingActor actor, Vector3 point, float margin = 0f)
    {
        Vector2 groundPoint = new(point.X, point.Z);
        if (actor.has_room_bounds &&
            (groundPoint.X < actor.room_min_xz.X - margin || groundPoint.X > actor.room_max_xz.X + margin ||
             groundPoint.Y < actor.room_min_xz.Y - margin || groundPoint.Y > actor.room_max_xz.Y + margin)) return false;
        float radius = actor.territory_radius + margin;
        return groundPoint.DistanceSquaredTo(actor.territory_center) <= radius * radius;
    }

    private bool TrySetDown(Slime slime, LivingActor actor, out Vector3 safe)
    {
        safe = default;
        if (!slime.motor.on_ground) return false;
        float distance = slime.model.semi_a + actor.body_radius + .18f;
        Vector3 forward = slime._crawl_dir.Normalized();
        for (int directionIndex = 0; directionIndex < 8; directionIndex++)
        {
            Vector3 offset = forward.Rotated(Vector3.Up, directionIndex * Mathf.Pi * .25f) * distance;
            if (TryLanding(actor, slime.model.foot + offset, slime, out safe)) return true;
        }
        return false;
    }

    // A null viewer means the passenger is returning to its own habitat,
    // potentially on the other side of a teleport. Only sight is irrelevant there.
    private bool TryLanding(LivingActor actor, Vector3 point, Slime viewer, out Vector3 safe,
        bool sampleHomeHeight = false)
    {
        safe = default;
        if (!IsInstanceValid(_terrain) || !_terrain.IsInsideTree() || _terrain.IsQueuedForDeletion() ||
            !float.IsFinite(_terrain.sea_level) || !point.IsFinite() || !InHabitat(actor, point) ||
            !float.IsFinite(actor.body_radius) || actor.body_radius <= 0f ||
            !float.IsFinite(actor.body_height) || actor.body_height <= 0f) return false;

        Vector4 surface = _terrain.sample_surface_exact(point.X, point.Z);
        if (!surface.IsFinite() || surface.Y < .84f || surface.W < _terrain.sea_level + .24f ||
            (!sampleHomeHeight && Mathf.Abs(surface.W - point.Y) > .58f) ||
            _terrain.is_point_in_cave_cutout(point.X, point.Z)) return false;
        point.Y = surface.W;
        if (viewer != null)
        {
            Vector3 delta = point - viewer.model.foot;
            float reach = viewer.model.semi_a + actor.body_radius;
            if (delta.X * delta.X + delta.Z * delta.Z < reach * reach ||
                !viewer.motor.ContactVisible(point + Vector3.Up * (actor.body_radius + .075f))) return false;
        }
        if (!HasPassengerClearance(actor, point)) return false;
        safe = point;
        return true;
    }

    private bool HasPassengerClearance(LivingActor actor, Vector3 point)
    {
        var space = GetWorld3D()?.DirectSpaceState;
        if (!IsInstanceValid(space)) return false;
        float height = Mathf.Max(actor.body_height, 2f * actor.body_radius);
        Vector3 center = point + Vector3.Up * (height * .5f + .075f);
        if (!center.IsFinite()) return false;
        _clearance ??= new CapsuleShape3D();
        if (_clearance.Radius != actor.body_radius) _clearance.Radius = actor.body_radius;
        if (_clearance.Height != height) _clearance.Height = height;
        _landingQuery ??= new PhysicsShapeQueryParameters3D
        {
            Shape = _clearance, CollisionMask = SlimeMotor.LAYER_WORLD
        };
        _landingQuery.Transform = new Transform3D(Basis.Identity, center);
        return space.IntersectShape(_landingQuery, 1).Count == 0;
    }

    // One pending rider, no asynchronous callbacks or repeated timers. A
    // non-physics teleport can request this, but only physics may query space.
    private void RequestPassengerReturn()
    {
        var actor = _passenger;
        if (!IsInstanceValid(actor) || actor.IsQueuedForDeletion() || !actor.IsInsideTree())
        {
            ForgetPassenger();
            return;
        }
        if (!_returnPending)
        {
            _returnPending = true;
            _passengerAction = null;
            _returnAfter = 0;
            _returnDelay = 4;
            actor.TreeExiting += ForgetPassenger;
            actor.Visible = false;
        }
        ulong frame = Engine.GetPhysicsFrames();
        if (!Engine.IsInPhysicsFrame() || frame < _returnAfter) return;
        if (TryLanding(actor, _rideLastSafe, null, out Vector3 safe) ||
            (_pickupPoint != _rideLastSafe && TryLanding(actor, _pickupPoint, null, out safe)) ||
            TryHomeGround(actor, out safe))
        {
            ReleasePassenger(safe);
            return;
        }
        _returnAfter = frame + _returnDelay;
        _returnDelay = System.Math.Min(120u, _returnDelay * 2);
    }

    private bool TryHomeGround(LivingActor actor, out Vector3 safe)
    {
        Vector3 home = new(actor.home_xz.X, 0f, actor.home_xz.Y);
        if (TryLanding(actor, home, null, out safe, sampleHomeHeight: true)) return true;
        float distance = actor.body_radius * 2f + .18f;
        for (int directionIndex = 0; directionIndex < 8; directionIndex++)
        {
            Vector3 offset = Vector3.Forward.Rotated(Vector3.Up, directionIndex * Mathf.Pi * .25f) * distance;
            if (TryLanding(actor, home + offset, null, out safe, sampleHomeHeight: true)) return true;
        }
        return false;
    }

    private void ForgetPassenger()
    {
        if (_returnPending && IsInstanceValid(_passenger))
            _passenger.TreeExiting -= ForgetPassenger;
        _returnPending = false;
        _passenger = null;
        _passengerAction = null;
    }

    private void ReleasePassenger(Vector3 safe)
    {
        var actor = _passenger;
        bool showAgain = _returnPending;
        ForgetPassenger();
        if (!IsInstanceValid(actor) || actor.IsQueuedForDeletion()) return;
        actor.riding = false;
        actor.Scale = _passengerScale;
        actor.GlobalPosition = safe;
        actor._cached_ground_y = safe.Y;
        actor._last_ground_xz = new Vector2(safe.X, safe.Z);
        actor.vertical_offset = 0f;
        actor.vertical_vel = 2.6f;
        actor._slam_grace = .85f;
        actor._target_scan_cd = 1f;
        actor.ai_state = LivingActor.AIState.SCHEDULE_IDLE;
        actor._state_timer = 1.2f;
        actor._path.Clear();
        actor._path_idx = 0;
        if (showAgain) actor.Visible = true;
        if (Playable(player_slime))
            player_slime.trigger_poke2(Vector3.Up * 1.2f, Vector3.Up * .36f);
    }
}
