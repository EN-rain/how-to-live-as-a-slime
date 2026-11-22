using Godot;

namespace HowToLiveAsASlime;

public partial class Slime
{
    private static readonly StringName SideDent = new("uSideDent");
    private const float DentDuration = 0.30f;
    private const float DentAttack = 0.055f;
    private float _lastSideHit = -10f, _lastSideContact = -10f, _hitStrength;
    private Vector3 _hitInward, _sentDent;
    private float _sentLid = -1f;
    private float _feedbackStep = 1f / 60f;
    private float _previousSquash, _previousSpread;
    private float _lastSwallow = -10f;
    private float _swallowStrength;

    // Solve a damped spring in continuous time. Integrating it twice, once in the
    // controller and again in the prop loop, used to cancel the airborne half
    // of the oscillation and give very different results at 30 and 60 Hz.
    private static void Spring(ref float value, ref float speed, float target,
        float rate, float decay, float dt, float min, float max)
    {
        float x = value - target;
        float c = Mathf.Cos(rate * dt);
        float s = Mathf.Sin(rate * dt) / rate;
        float envelope = Mathf.Exp(-decay * dt);
        float next = target + envelope * (x * c + (speed + decay * x) * s);
        speed = envelope * (speed * c - (speed * decay + x * (rate * rate + decay * decay)) * s);
        value = Mathf.Clamp(next, min, max);
        if ((next <= min && speed < 0f) || (next >= max && speed > 0f)) speed = 0f;
        if (Mathf.Abs(value - target) < .0001f && Mathf.Abs(speed) < .001f)
        {
            value = target;
            speed = 0f;
        }
    }

    private void StepGel(float dt)
    {
        _previousSquash = splat_x;
        _previousSpread = spread_x;
        float stretch = motor.on_ground || motor.in_water ? 0f :
            Mathf.Clamp((Mathf.Abs(motor.vertical_vel) - 1.5f) * .036f, 0f, .32f);
        float brace = motor.on_ground ? .09f * (1f - Ease01((_time - touch_time) / .18f)) : 0f;
        float squash = is_charging_jump ? .53f * jump_charge :
            brace + .17f * Mathf.Clamp(press_amt, 0f, 1f) - stretch;
        // The skirt lags the crest. Keep both signed so a leap actually
        // narrows the belly, then bulges on contact before settling.
        Spring(ref splat_x, ref splat_v, squash, 12.5f, 7.4f, dt, -.43f, .63f);
        Spring(ref spread_x, ref spread_v, .49f * squash + .15f * splat_x,
            10.25f, 6.8f, dt, -.23f, .48f);
    }

    internal void Swallow(Vector3 source, float portion)
    {
        if (is_dead || dev_mode || is_merging || is_budding || is_fissioning || model == null) return;
        Vector3 direction = (source - model.center()).Normalized();
        if (direction.IsZeroApprox()) direction = Vector3.Down;
        float strength = Mathf.Clamp(.38f + Mathf.Sqrt(Mathf.Max(0f, portion)), .4f, 1f);
        _lastSwallow = _time;
        _swallowStrength = strength;
        splat_v = Mathf.Clamp(splat_v + 2.45f * strength, -8f, 7f);
        spread_v = Mathf.Clamp(spread_v + 1.9f * strength, -5f, 4f);
        trigger_poke(direction * (tuning.reference_radius * .85f), -direction * (.76f * strength));
        trigger_poke2(Vector3.Up * tuning.reference_radius, Vector3.Up * (.43f * strength));
    }

    private static float Ease01(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private void ResetContactFeedback()
    {
        _lastSideHit = _lastSideContact = -10f;
        _hitStrength = 0f;
        _previousSquash = _previousSpread = _swallowStrength = 0f;
        _lastSwallow = -10f;
        _hitInward = _sentDent = Vector3.Zero;
        _sentLid = -1f;
        _mat?.SetShaderParameter(SideDent, Vector3.Zero);
    }

    // Called once per motor step. Use the *lost normal speed*, not the input or
    // the remaining slide speed: grazing a wall shouldn't look like ramming it.
    private void ObserveSideImpact(float dt)
    {
        _feedbackStep = dt;
        if (is_dead || _is_sleeping || dev_mode || motor.contact_normals.Count == 0)
            return;

        bool freshContact = _time - _lastSideContact > 0.10f;
        _lastSideContact = _time;
        Vector3 normal = motor.strongest_impact_normal;
        if (motor.impact_speed < 1.35f || !normal.IsFinite() || normal.LengthSquared() < 0.5f)
            return;
        // A distinct plane can produce another bump at a corner; touching the
        // same wall for many frames must not continually retrigger the animation.
        if (!freshContact && (_hitInward.Dot(normal) > 0.65f || _time - _lastSideHit < 0.11f))
            return;

        _hitInward = normal;
        _hitStrength = Mathf.Clamp(motor.impact_speed / Mathf.Max(tuning.run_speed, 1.35f), 0.15f, 1f);
        _lastSideHit = _time;
    }

    private float IdleEyeOpening(float time)
    {
        float period = tuning.blink_period;
        if (period <= 0f) return 1f;
        float start = Mathf.Clamp(tuning.blink_start, 0f, period);
        float phase = time % period;
        if (phase <= start || start >= period) return 1f;
        float u = (phase - start) / (period - start);
        // A quick close, a short hold, then a gentler open. Preserve the
        // artist's original cadence and minimum eye height.
        float closed = Ease01(u / 0.36f) * (1f - Ease01((u - 0.52f) / 0.48f));
        return Mathf.Lerp(1f, Mathf.Clamp(tuning.blink_closed_amount, 0.04f, 1f), closed);
    }

    private void RenderContactFeedback(float fraction)
    {
        if (_mat == null || tuning == null) return;
        // Match the manually interpolated body, including on high-refresh displays.
        float time = Mathf.Max(0f, _time - (1f - fraction) * _feedbackStep);
        fraction = Mathf.Clamp(fraction, 0f, 1f);
        float edge = Mathf.Clamp(sharp_amt, 0f, 1f);
        set_shader_param(SN_SPLAT, Mathf.Lerp(_previousSquash, splat_x, fraction) * (1f - .35f * edge));
        set_shader_param(SN_SPREAD, Mathf.Lerp(_previousSpread, spread_x, fraction) * (1f - .25f * edge));
        float age = time - _lastSideHit;
        float bump = 0f;
        Vector3 dent = Vector3.Zero;
        if (age >= 0f && age < DentDuration && !is_dead && !dev_mode &&
            !is_budding && !is_fissioning && !is_merging)
        {
            bump = _hitStrength * Ease01(age / DentAttack)
                * (1f - Ease01((age - DentAttack) / (DentDuration - DentAttack)));
            Vector3 local = body.GlobalBasis.Orthonormalized().Transposed() * _hitInward;
            Vector2 axis = new Vector2(local.X, local.Z).Normalized();
            dent = new Vector3(axis.X, axis.Y, bump);
        }
        // Do not cross the managed/render boundary while these values are idle.
        if (!dent.IsEqualApprox(_sentDent))
        {
            _mat.SetShaderParameter(SideDent, dent);
            _sentDent = dent;
        }
        float brace = Mathf.Max(bump * 0.34f, Mathf.Clamp(splat_x, 0f, 0.68f) * 0.32f);
        float gulpAge = time - _lastSwallow;
        float gulp = _swallowStrength * Ease01(gulpAge / .085f) *
            (1f - Ease01((gulpAge - .09f) / .20f));
        float lid = Mathf.Min(IdleEyeOpening(time), 1f - Mathf.Max(brace, gulp * .75f));
        if (!Mathf.IsEqualApprox(lid, _sentLid))
        {
            _mat.SetShaderParameter(SN_BLINK, lid);
            _sentLid = lid;
        }
    }
}
