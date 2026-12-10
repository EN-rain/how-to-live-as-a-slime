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

    private static float Ease01(float t)
    {
        t = Mathf.Clamp(t, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private void ResetContactFeedback()
    {
        _lastSideHit = _lastSideContact = -10f;
        _hitStrength = 0f;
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
        float lid = Mathf.Min(IdleEyeOpening(time), 1f - brace);
        if (!Mathf.IsEqualApprox(lid, _sentLid))
        {
            _mat.SetShaderParameter(SN_BLINK, lid);
            _sentLid = lid;
        }
    }
}
