using System;
using Godot;
using static HowToLiveAsASlime.GdCompat;

namespace HowToLiveAsASlime;

/// <summary>
/// Procedural cozy-cute-dark ambient Background Music (BGM) player.
/// Synthesizes two seamless looping WAV layers (Cozy Meadow/Village chimes +
/// Dark Cavern/Webwood resonance) and crossfades them with environment & night state.
/// </summary>
[GlobalClass]
public partial class AmbientBgm : Node
{
    public const int SAMPLE_RATE = 22050;
    public const float LOOP_SECS = 12.0f;

    private AudioStreamPlayer _cozy_player;
    private AudioStreamPlayer _dark_player;
    private float _dark_mix = 0.12f;
    private SlimeSettings _settings;
    private Node _cave_atm;
    private Node _time_weather;
    private float _accum_t = 0.0f;
    private long _synth_task_id = -1;
    private bool _synth_ready = false;
    private float _synth_fade_in = 0.0f;

    public override void _Ready()
    {
        AddToGroup("ambient_bgm");
        if (DisplayServer.GetName() == "headless")
            return;
        _settings = SlimeSettings.get_or_create();

        _cozy_player = new AudioStreamPlayer { Name = "CozyBgmPlayer", VolumeDb = -80.0f };
        AddChild(_cozy_player);

        _dark_player = new AudioStreamPlayer { Name = "DarkBgmPlayer", VolumeDb = -80.0f };
        AddChild(_dark_player);

        _synth_task_id = WorkerThreadPool.AddTask(Callable.From(_synth_worker_task));
    }

    private void _synth_worker_task()
    {
        var cozy_wav = _synth_cozy_loop();
        var dark_wav = _synth_dark_loop();
        CallDeferred(nameof(_on_bgm_synthesized), cozy_wav, dark_wav);
    }

    private void _on_bgm_synthesized(AudioStreamWav cozy_wav, AudioStreamWav dark_wav)
    {
        if (_synth_task_id != -1)
        {
            WorkerThreadPool.WaitForTaskCompletion(_synth_task_id);
            _synth_task_id = -1;
        }
        if (!IsInsideTree() || _cozy_player == null || _dark_player == null)
            return;
        _cozy_player.Stream = cozy_wav;
        _dark_player.Stream = dark_wav;
        _cozy_player.Play();
        _dark_player.Play();
        _synth_ready = true;
        _synth_fade_in = 0.0f;
        _update_volumes(0.05f);
    }

    public override void _ExitTree()
    {
        if (_synth_task_id != -1)
        {
            WorkerThreadPool.WaitForTaskCompletion(_synth_task_id);
            _synth_task_id = -1;
        }
    }

    public override void _Process(double delta)
    {
        if (_cozy_player == null || _dark_player == null || !_synth_ready)
            return;
        float dt = (float)delta;
        if (_synth_fade_in < 1.0f)
            _synth_fade_in = minf(1.0f, _synth_fade_in + dt * 1.8f);
        _accum_t += dt;
        if (_accum_t < 0.15f)
            return;
        float step = _accum_t;
        _accum_t = 0.0f;
        _update_volumes(step);
    }

    private void _update_volumes(float step)
    {
        if (_settings == null || !is_instance_valid(_settings))
            _settings = SlimeSettings.get_or_create();
        bool muted = false;
        float master_v = 0.8f;
        float music_v = 0.7f;
        if (_settings != null)
        {
            var mv = _settings.get_value("audio", "mute_all");
            muted = mv.VariantType == Variant.Type.Bool && mv.AsBool();
            var mst = _settings.get_value("audio", "master_volume");
            if (mst.VariantType != Variant.Type.Nil)
                master_v = clampf(VFloat(mst) / 100.0f, 0.0f, 1.0f);
            var mus = _settings.get_value("audio", "music_volume");
            if (mus.VariantType != Variant.Type.Nil)
                music_v = clampf(VFloat(mus) / 100.0f, 0.0f, 1.0f);
        }

        if (_cave_atm == null || !is_instance_valid(_cave_atm))
            _cave_atm = GetTree()?.GetFirstNodeInGroup("cave_atmosphere");
        if (_time_weather == null || !is_instance_valid(_time_weather))
            _time_weather = GetTree()?.GetFirstNodeInGroup("world_time_weather");

        float target_dark = 0.10f;
        if (_cave_atm != null)
        {
            float cf = _cave_atm is CaveAtmosphere ca ? ca._cave_factor : VFloat(_cave_atm.Get("_cave_factor"));
            float wf = _cave_atm is CaveAtmosphere ca2 ? ca2._webwood_factor : VFloat(_cave_atm.Get("_webwood_factor"));
            float rf = _cave_atm is CaveAtmosphere ca3 ? ca3._ruins_factor : VFloat(_cave_atm.Get("_ruins_factor"));
            target_dark = clampf(maxf(cf, maxf(wf * 0.82f, rf * 0.65f)), 0.10f, 1.0f);
        }
        if (_time_weather != null)
        {
            float nls = _time_weather is WorldTimeWeather wtw ? wtw.night_light_strength : VFloat(_time_weather.Get("night_light_strength"));
            target_dark = clampf(maxf(target_dark, nls * 0.55f), 0.10f, 1.0f);
        }

        _dark_mix = lerpf(_dark_mix, target_dark, clampf(step * 1.4f, 0.0f, 1.0f));

        float base_gain = muted ? 0.0f : (master_v * music_v * 0.24f * _synth_fade_in);
        float cozy_gain = base_gain * (1.0f - _dark_mix * 0.72f);
        float dark_gain = base_gain * (0.18f + _dark_mix * 0.82f);
        _cozy_player.VolumeDb = linear_to_db(maxf(cozy_gain, 0.0001f));
        _dark_player.VolumeDb = linear_to_db(maxf(dark_gain, 0.0001f));
    }

    private AudioStreamWav _make_loop_wav(float[] samples)
    {
        int n = samples.Length;
        var bytes = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            short v = (short)clampi(roundi(clampf(samples[i], -0.95f, 0.95f) * 32767.0f), -32768, 32767);
            bytes[i * 2] = (byte)(v & 0xFF);
            bytes[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
        }
        var wav = new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SAMPLE_RATE,
            Stereo = false,
            Data = bytes,
            LoopMode = AudioStreamWav.LoopModeEnum.Forward,
            LoopBegin = 0,
            LoopEnd = Mathf.Max(1, n - 4),
        };
        return wav;
    }

    private AudioStreamWav _synth_cozy_loop()
    {
        int n = (int)(SAMPLE_RATE * LOOP_SECS);
        var buf = new float[n];
        float[][] chords =
        {
            new[] { 174.61f, 220.00f, 261.63f, 329.63f },
            new[] { 146.83f, 220.00f, 261.63f, 349.23f },
            new[] { 116.54f, 174.61f, 220.00f, 293.66f },
            new[] { 130.81f, 196.00f, 220.00f, 261.63f },
        };
        float[] bell_notes = { 523.25f, 659.25f, 587.33f, 440.0f, 523.25f, 698.46f, 659.25f, 523.25f };
        float chord_len = LOOP_SECS / chords.Length;
        float bell_step = LOOP_SECS / bell_notes.Length;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SAMPLE_RATE;
            int ci = (int)(t / chord_len) % chords.Length;
            float ct = fmod(t, chord_len) / chord_len;
            float env_c = sin(ct * PI);
            float pad = 0.0f;
            foreach (float f in chords[ci])
                pad += sin(TAU * f * t) * 0.11f;
            pad *= (0.35f + 0.65f * env_c);
            int bi = (int)(t / bell_step) % bell_notes.Length;
            float bt = fmod(t, bell_step);
            float bf = bell_notes[bi];
            float bell = (sin(TAU * bf * t) + 0.30f * sin(TAU * bf * 2.0f * t)) * exp(-bt * 3.8f) * 0.14f;
            buf[i] = (pad + bell) * 0.72f;
        }
        return _make_loop_wav(buf);
    }

    private AudioStreamWav _synth_dark_loop()
    {
        int n = (int)(SAMPLE_RATE * LOOP_SECS);
        var buf = new float[n];
        float[] chimes = { 587.33f, 698.46f, 523.25f, 440.0f, 659.25f, 440.0f };
        float chime_step = LOOP_SECS / chimes.Length;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SAMPLE_RATE;
            float swell = 0.55f + 0.45f * sin(TAU * t / LOOP_SECS);
            float drone = (sin(TAU * 73.42f * t) * 0.24f + sin(TAU * 110.0f * t) * 0.14f + sin(TAU * 146.83f * t) * 0.10f) * swell;
            int ci = (int)(t / chime_step) % chimes.Length;
            float ct = fmod(t, chime_step);
            float cf = chimes[ci];
            float chime = sin(TAU * cf * t) * exp(-ct * 2.4f) * 0.11f;
            buf[i] = (drone + chime) * 0.72f;
        }
        return _make_loop_wav(buf);
    }
}
