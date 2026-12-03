using System.Collections.Generic;
using Godot;

namespace HowToLiveAsASlime;

public partial class WorldEcosystem
{
    private LivingActor _candidate, _passenger;
    private bool _useRequested;
    private float _touchAfter, _rideAt;
    private Vector3 _pickupPoint, _passengerScale, _rideLastSafe;
    private SlimeHud _contactHud;
    private string _activeAction, _socialAction, _passengerAction;
    private bool _offersRide;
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
        _stations?.UpdateFocus(null);
        if (_passenger != null || _returnPending) RequestPassengerReturn();
        ShowHint(null);
    }

    // Snapshot incoming motion once, before individual contacts cushion or
    // bounce the motor. Later actors must still see the same approach speed.
    private readonly record struct ContactFrame(
        Slime Slime, float DeltaSeconds, Vector3 Foot, Vector2 Center, Vector2 Incoming,
        Vector2 Facing, float Speed, float FallSpeed, bool CanSocialize);

    private readonly record struct ActorContact(
        Vector3 Position, Vector2 Normal, float Distance, float SlimeRadius,
        float CombinedRadius, float Overlap, bool CanGreet);

    private struct ContactResult
    {
        public LivingActor Nearest;
        public float BestScore;
        public Vector2 Separation;
    }

    private void StepContacts(float dt)
    {
        Slime slime = player_slime;
        if (!Playable(slime))
        {
            EndContactSession();
            return;
        }

        bool useRequested = _useRequested;
        _useRequested = false;
        // A set-down consumes this tick's interaction, even if another actor
        // is already within range. Keep the pre-release riding state.
        bool wasRiding = _returnPending || IsInstanceValid(_passenger);
        if (wasRiding)
        {
            StepPassenger(slime, useRequested);
            useRequested = false;
        }

        ContactResult result = ScanContacts(slime, dt, wasRiding);
        slime.motor.ResolveLivingContact(result.Separation, dt);
        LivingActor nearest = result.Nearest;
        if (useRequested && nearest != null && nearest.CanGreet && !slime._is_hud_menu_open())
        {
            if (Fits(slime, nearest))
                Scoop(slime, nearest);
            else
                SayHello(slime, nearest);
            nearest = null;
        }
        ShowHint(nearest);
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

    private ContactResult ScanContacts(Slime slime, float dt, bool wasRiding)
    {
        Vector3 foot = slime.model.foot;
        Vector2 center = new(foot.X, foot.Z);
        Vector2I cell = _cell_of(center);
        Vector2 incoming = new(slime.motor.velocity.X, slime.motor.velocity.Z);
        Vector2 facing = new(slime._crawl_dir.X, slime._crawl_dir.Z);
        float speed = incoming.Length();
        float fallSpeed = slime.motor.just_landed ? slime.motor.landing_impact_speed : -slime.motor.vertical_vel;
        bool trading = _stations?.UpdateFocus(slime) ?? false;
        bool canSocialize = !wasRiding && speed < 4f && slime.motor.on_ground && !slime.motor.in_water &&
            !trading && _village_provoked_timer <= 0f;
        var frame = new ContactFrame(slime, dt, foot, center, incoming, facing, speed, fallSpeed, canSocialize);
        var result = new ContactResult { BestScore = float.PositiveInfinity };
        int span = Mathf.Max(1, Mathf.CeilToInt((slime.model.semi_a + 2.8f) / SPATIAL_CELL_SIZE));
        for (int cellX = -span; cellX <= span; cellX++)
        for (int cellZ = -span; cellZ <= span; cellZ++)
        {
            long key = PackCell(cell.X + cellX, cell.Y + cellZ);
            if (!_spatialGrid.TryGetValue(key, out List<LivingActor> bucket)) continue;
            foreach (LivingActor actor in bucket)
            {
                if (TryContact(in frame, actor, out ActorContact contact))
                    ResolveActorContact(in frame, actor, in contact, ref result);
            }
        }
        return result;
    }

    private static bool TryContact(in ContactFrame frame, LivingActor actor, out ActorContact contact)
    {
        contact = default;
        if (!IsInstanceValid(actor) || actor.riding || !actor.is_alive()) return false;
        Vector3 position = actor.GlobalPosition;
        Vector2 offset = new(position.X - frame.Center.X, position.Z - frame.Center.Y);
        float searchRadius = frame.Slime.model.semi_a + actor.body_radius + (frame.CanSocialize ? 1.4f : 0f);
        if (offset.LengthSquared() > searchRadius * searchRadius) return false;
        float radius = frame.Slime.model.contact_radius(position.Y, position.Y + actor.body_height, out float contactY);
        if (radius < .001f) return false;
        float distance = offset.Length();
        Vector2 normal = distance > .001f ? offset / distance :
            (frame.Speed > .01f ? frame.Incoming / frame.Speed : Vector2.Right);
        float combinedRadius = radius + actor.body_radius;
        float overlap = combinedRadius - distance;
        bool canGreet = frame.CanSocialize && actor.CanGreet && overlap > -1.35f;
        if (!canGreet && overlap <= 0f) return false;
        Vector3 point = position with { Y = Mathf.Clamp(contactY, position.Y + actor.body_height * .2f,
            position.Y + actor.body_height * .8f) };
        if (!frame.Slime.motor.ContactVisible(point)) return false;
        contact = new ActorContact(position, normal, distance, radius, combinedRadius, overlap, canGreet);
        return true;
    }

    private void ResolveActorContact(in ContactFrame frame, LivingActor actor,
        in ActorContact contact, ref ContactResult result)
    {
        if (contact.CanGreet)
        {
            // Favor the actor in front and resist flicker as shoppers cross.
            float score = contact.Distance - contact.Normal.Dot(frame.Facing) * .36f - (actor == _candidate ? .18f : 0f);
            if (score < result.BestScore)
            {
                result.Nearest = actor;
                result.BestScore = score;
            }
        }
        if (contact.Overlap <= 0f) return;

        float closingSpeed = frame.Incoming.Dot(contact.Normal);
        bool landing = frame.FallSpeed > 3.2f &&
            contact.Distance < actor.body_radius + contact.SlimeRadius * .68f &&
            (frame.Slime.motor.just_landed || frame.Foot.Y > contact.Position.Y + actor.body_height * .20f);
        // A glancing pass is not a hit.
        bool headOn = closingSpeed > 5.8f && closingSpeed > frame.Speed * .72f;
        if ((headOn || landing) && actor._slam_grace <= 0f)
        {
            ApplySlam(in frame, actor, contact.Normal, closingSpeed, landing);
            if (result.Nearest == actor) result.Nearest = null;
            return;
        }
        ApplySoftContact(in frame, actor, in contact, closingSpeed, ref result);
    }

    private void ApplySlam(in ContactFrame frame, LivingActor actor, Vector2 normal,
        float closingSpeed, bool landing)
    {
        actor._slam_grace = .55f;
        float damage = (22f + Mathf.Max(0f, closingSpeed) * 2.4f +
            (landing ? frame.FallSpeed * 1.8f : 0f)) * frame.Slime.slime_scale;
        actor.vertical_vel = Mathf.Max(actor.vertical_vel, 4.4f);
        actor.apply_damage(damage, normal * 8.5f, frame.Slime, true);
        if (_slime_bounce_cd <= 0f)
        {
            _slime_bounce_cd = .28f;
            frame.Slime.motor.jump(Mathf.Max(frame.Slime.motor.vertical_vel, 4.6f));
            frame.Slime.trigger_poke(new Vector3(0f, -.3f, 0f), new Vector3(-normal.X * .4f, -.6f, -normal.Y * .4f));
        }
    }

    private void ApplySoftContact(in ContactFrame frame, LivingActor actor,
        in ActorContact contact, float closingSpeed, ref ContactResult result)
    {
        float depth = Mathf.Clamp(contact.Overlap / Mathf.Max(contact.CombinedRadius, .01f), 0f, 1f);
        float mass = Mathf.Clamp(actor.body_radius / Mathf.Max(contact.SlimeRadius, .1f), .2f, 1.4f);
        Vector2 normal = contact.Normal;
        // A small body yields; a guard braces. Preserve tangential motion.
        actor.knockback_xz = (actor.knockback_xz + normal * ((16f + 16f * depth) *
            frame.DeltaSeconds / Mathf.Max(.65f, mass))).LimitLength(10f);
        result.Separation -= normal * (depth * mass);
        frame.Slime.motor.CushionContact(new Vector3(normal.X, 0f, normal.Y), depth * mass, frame.DeltaSeconds);
        if (closingSpeed > .55f && frame.Slime.time >= _touchAfter)
        {
            _touchAfter = frame.Slime.time + .42f;
            Vector3 side = new(normal.X, 0f, normal.Y);
            frame.Slime.trigger_poke(side * frame.Slime.tuning.reference_radius, -side * .34f);
            if (actor.CanGreet && actor.greeting_time <= 0f &&
                actor.role is LivingActor.RoleKind.DOG or LivingActor.RoleKind.ANIMAL)
                actor.Greet(-normal);
        }
    }

    private static bool Fits(Slime slime, LivingActor actor) =>
        actor.can_ride && actor.role == LivingActor.RoleKind.ANIMAL &&
        actor.faction == LivingActor.Faction.NEUTRAL &&
        actor.body_height < slime.model.full_height * .96f && actor.body_radius < slime.model.semi_a * .80f;

    private void ShowHint(LivingActor actor)
    {
        bool canRide = actor != null && Fits(player_slime, actor);
        if (_candidate != actor || _offersRide != canRide)
        {
            _candidate = actor;
            _offersRide = canRide;
            string verb = canRide ? "Scoop" :
                actor?.role is LivingActor.RoleKind.ANIMAL or LivingActor.RoleKind.DOG ? "Nuzzle" : "Greet";
            _socialAction = actor == null ? null : $"{verb} {actor.display_name}";
        }
        var trade = _stations?.CurrentPrompt ?? default;
        string next = trade.text ?? _passengerAction ?? _socialAction;
        if (next == _activeAction || !IsInsideTree()) return;
        if (!IsInstanceValid(_contactHud)) _contactHud = GetTree().GetFirstNodeInGroup("hud") as SlimeHud;
        if (_contactHud == null) return;
        _activeAction = next;
        _contactHud.SetWorldAction(next, trade.text != null ? trade.ink : Speech);
    }

    private void SayHello(Slime slime, LivingActor actor)
    {
        Vector3 toward = actor.GlobalPosition - slime.GlobalPosition;
        actor.Greet(new Vector2(-toward.X, -toward.Z));
        slime.trigger_poke(toward.Normalized() * slime.tuning.reference_radius, Vector3.Up * .46f);
        string line = actor.role switch {
            LivingActor.RoleKind.MERCHANT => "The windfalls by the stalls are yours. Roll right over them.",
            LivingActor.RoleKind.FISHERMAN => "Look for striped flags by the pier. That's where we tally the tide.",
            LivingActor.RoleKind.GUARD => "Easy by the gate. A running slam brings the watch.",
            LivingActor.RoleKind.ARTISAN => "Follow the uphill road for mint. The peddler trades pears for it.",
            LivingActor.RoleKind.DOG => "A wet nose presses into the jelly.",
            _ => actor.display_name + " leans in for a nuzzle."
        };
        GetTree().CallGroup("hud", "show_toast", line, Speech, 2.6f);
    }

    private void Scoop(Slime slime, LivingActor actor)
    {
        _passenger = actor;
        _rideAt = slime.time;
        _pickupPoint = _rideLastSafe = actor.GlobalPosition;
        _passengerScale = actor.Scale;
        actor.riding = true;
        actor.greeting_time = 0f;
        actor.knockback_xz = actor.velocity_xz = Vector2.Zero;
        actor._play_anim("idle", true);
        slime.Swallow(_pickupPoint, .25f);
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
