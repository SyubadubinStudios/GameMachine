using Raylib_cs;

namespace GameMachine.Engine;

public enum SfxId
{
    UiHover,
    UiConfirm,
    UiBack,
    CoinInsert,
    Laser,
    HeavyShot,
    Explosion,
    HitLight,
    HitHeavy,
    Dash,
    Jump,
    Pickup,
    PowerUp,
    Ultimate,
    BossWarning,
    Victory,
    GameOver,
    Reload
}

public enum MusicMood
{
    Silent,
    HubLounge,
    ActionSynth,
    BossBattle,
    VictoryFanfare
}

/// <summary>
/// Self-contained procedural remastered audio engine:
/// generates crisp retro-modern SFX waveforms into memory and streams dynamic multi-layer
/// synthwave music that reacts to combo intensity and boss battles with zero external assets.
/// </summary>
public sealed class AudioSynthEngine : IDisposable
{
    private const int SampleRate = 22050;
    private const int StreamChunkFrames = 1024;

    private readonly Dictionary<SfxId, Sound> _sfx = new();
    private AudioStream _musicStream;
    private readonly short[] _mixBuffer = new short[StreamChunkFrames];
    private bool _audioReady;
    private bool _streamStarted;

    private MusicMood _mood = MusicMood.HubLounge;
    private float _intensity; // 0..1 combo / action layer intensity
    private double _musicTime;
    private float _masterVol = 0.8f;
    private float _musicVol = 0.65f;
    private float _sfxVol = 0.85f;
    private bool _muted;

    public bool IsReady => _audioReady;

    public void Initialize(GameSettings settings, bool headlessQuiet = false)
    {
        ApplyVolumes(settings);
        _muted = headlessQuiet;
        if (headlessQuiet) return;

        try
        {
            Raylib.InitAudioDevice();
            if (!Raylib.IsAudioDeviceReady()) return;
            _audioReady = true;

            Raylib.SetMasterVolume(_masterVol);
            GenerateSfxBank();

            Raylib.SetAudioStreamBufferSizeDefault(StreamChunkFrames);
            _musicStream = Raylib.LoadAudioStream(SampleRate, 16, 1);
            Raylib.SetAudioStreamVolume(_musicStream, _musicVol * 0.42f);
            Raylib.PlayAudioStream(_musicStream);
            _streamStarted = true;
        }
        catch
        {
            _audioReady = false;
        }
    }

    public void ApplyVolumes(GameSettings settings)
    {
        _masterVol = Math.Clamp(settings.MasterVolume, 0f, 1f);
        _musicVol = Math.Clamp(settings.MusicVolume, 0f, 1f);
        _sfxVol = Math.Clamp(settings.SfxVolume, 0f, 1f);

        if (_audioReady)
        {
            Raylib.SetMasterVolume(_masterVol);
            if (_streamStarted)
                Raylib.SetAudioStreamVolume(_musicStream, _musicVol * 0.42f);
        }
    }

    public void SetMood(MusicMood mood, float intensity = 0.25f)
    {
        _mood = mood;
        _intensity = Math.Clamp(intensity, 0f, 1f);
    }

    public void SetIntensity(float intensity) => _intensity = Math.Clamp(intensity, 0f, 1f);

    public void PlaySfx(SfxId id, float pitch = 1.0f, float volumeScale = 1.0f)
    {
        if (!_audioReady || _muted || !_sfx.TryGetValue(id, out Sound snd)) return;
        Raylib.SetSoundVolume(snd, Math.Clamp(_sfxVol * volumeScale, 0f, 1f));
        Raylib.SetSoundPitch(snd, Math.Clamp(pitch, 0.5f, 2.0f));
        Raylib.PlaySound(snd);
    }

    public unsafe void UpdateMusicStream()
    {
        if (!_audioReady || !_streamStarted || _muted) return;

        while (Raylib.IsAudioStreamProcessed(_musicStream))
        {
            FillSynthBuffer(_mixBuffer);
            fixed (short* ptr = _mixBuffer)
            {
                Raylib.UpdateAudioStream(_musicStream, ptr, StreamChunkFrames);
            }
        }
    }

    private static readonly float[] LoungeChords = { 130.81f, 164.81f, 196.00f, 246.94f, 146.83f, 174.61f, 220.00f, 261.63f };
    private static readonly float[] ActionBass   = { 82.41f, 82.41f, 98.00f, 110.00f, 73.42f, 73.42f, 82.41f, 98.00f };
    private static readonly float[] ActionArp    = { 329.63f, 392.00f, 493.88f, 659.25f, 587.33f, 493.88f, 392.00f, 329.63f };
    private static readonly float[] BossBass     = { 65.41f, 69.30f, 77.78f, 65.41f, 87.31f, 77.78f, 69.30f, 61.74f };
    private static readonly float[] VictoryNotes = { 261.63f, 329.63f, 392.00f, 523.25f, 392.00f, 523.25f, 659.25f, 783.99f };

    private void FillSynthBuffer(short[] dst)
    {
        if (_mood == MusicMood.Silent || _musicVol <= 0.001f)
        {
            Array.Clear(dst);
            return;
        }

        double dt = 1.0 / SampleRate;
        double bpm = _mood switch
        {
            MusicMood.HubLounge => 104.0,
            MusicMood.ActionSynth => 128.0 + _intensity * 10.0,
            MusicMood.BossBattle => 146.0,
            MusicMood.VictoryFanfare => 120.0,
            _ => 116.0
        };
        double beatDur = 60.0 / bpm;

        for (int i = 0; i < dst.Length; i++)
        {
            double t = _musicTime;
            _musicTime += dt;

            int step16 = (int)(t / (beatDur * 0.25));
            double stepFrac = (t / (beatDur * 0.25)) - step16;
            int barStep = (int)(t / (beatDur * 2.0));
            double env = Math.Exp(-stepFrac * 5.2);
            double sample = 0.0;

            if (_mood == MusicMood.HubLounge)
            {
                // Warm Rhodes/Synthwave pad + gentle arpeggio
                int cIdx = (barStep % 2) * 4;
                double pad = 0.0;
                for (int n = 0; n < 4; n++)
                    pad += Math.Sin(2.0 * Math.PI * LoungeChords[cIdx + n] * t) * 0.08;
                float arpF = LoungeChords[cIdx + (step16 & 3)] * 2f;
                double arp = Math.Sin(2.0 * Math.PI * arpF * t) * env * 0.10;
                double sub = Math.Sin(2.0 * Math.PI * (LoungeChords[cIdx] * 0.5) * t) * 0.16;
                sample = pad + arp + sub;
            }
            else if (_mood == MusicMood.ActionSynth)
            {
                // Punchy driving outrun synthwave bass + layered arp + dynamic kick
                float bf = ActionBass[step16 & 7];
                double saw = ((bf * t) % 1.0) * 2.0 - 1.0;
                double bass = (saw * 0.55 + Math.Sin(2.0 * Math.PI * bf * t) * 0.45) * (0.20 * (0.45 + 0.55 * env));

                float af = ActionArp[(step16 + (barStep & 3)) & 7];
                double arp = Math.Sin(2.0 * Math.PI * af * t) * env * (0.09 + _intensity * 0.11);

                // 4-on-the-floor kick on beats 0, 4, 8, 12
                double kick = 0.0;
                if ((step16 & 3) == 0 && stepFrac < 0.45)
                {
                    double kf = 135.0 * Math.Exp(-stepFrac * 14.0) + 42.0;
                    kick = Math.Sin(2.0 * Math.PI * kf * stepFrac * 0.12) * Math.Exp(-stepFrac * 9.0) * 0.30;
                }

                // High-energy lead octave kicks in as combo intensity rises
                double lead = 0.0;
                if (_intensity > 0.3f)
                {
                    float lf = ActionArp[(step16 >> 1) & 7] * 2f;
                    double sq = Math.Sin(2.0 * Math.PI * lf * t) >= 0 ? 1.0 : -1.0;
                    lead = sq * env * (_intensity - 0.3f) * 0.08;
                }

                sample = bass + arp + kick + lead;
            }
            else if (_mood == MusicMood.BossBattle)
            {
                float bf = BossBass[step16 & 7];
                double sq = Math.Sin(2.0 * Math.PI * bf * t) >= 0 ? 1.0 : -1.0;
                double bass = sq * 0.20 * (0.5 + 0.5 * env);
                float lf = BossBass[(step16 + 3) & 7] * 4f;
                double lead = (((lf * t) % 1.0) * 2.0 - 1.0) * env * 0.12;
                double kick = ((step16 & 1) == 0 && stepFrac < 0.35)
                    ? Math.Sin(2.0 * Math.PI * 60.0 * stepFrac * 0.3) * Math.Exp(-stepFrac * 11.0) * 0.28
                    : 0.0;
                sample = bass + lead + kick;
            }
            else if (_mood == MusicMood.VictoryFanfare)
            {
                float vf = VictoryNotes[step16 & 7];
                sample = (Math.Sin(2.0 * Math.PI * vf * t) * 0.22 + Math.Sin(2.0 * Math.PI * vf * 1.5 * t) * 0.10) * env;
            }

            sample = Math.Clamp(sample, -0.95, 0.95);
            dst[i] = (short)(sample * 32000.0);
        }
    }

    private void GenerateSfxBank()
    {
        _sfx[SfxId.UiHover]     = BuildTone(0.055f, 520f, 680f, 0.25f, WaveShape.Sine);
        _sfx[SfxId.UiConfirm]   = BuildArp(new[] { 523.25f, 659.25f, 783.99f }, 0.055f, 0.35f, WaveShape.Triangle);
        _sfx[SfxId.UiBack]      = BuildTone(0.09f, 440f, 260f, 0.30f, WaveShape.Triangle);
        _sfx[SfxId.CoinInsert]  = BuildArp(new[] { 987.77f, 1318.51f }, 0.09f, 0.45f, WaveShape.Square);
        _sfx[SfxId.Laser]       = BuildTone(0.11f, 940f, 220f, 0.35f, WaveShape.Saw);
        _sfx[SfxId.HeavyShot]   = BuildNoiseMix(0.18f, 220f, 75f, 0.48f, 0.45f);
        _sfx[SfxId.Explosion]   = BuildNoiseMix(0.36f, 130f, 32f, 0.62f, 0.72f);
        _sfx[SfxId.HitLight]    = BuildNoiseMix(0.08f, 340f, 140f, 0.38f, 0.35f);
        _sfx[SfxId.HitHeavy]    = BuildNoiseMix(0.16f, 210f, 68f, 0.55f, 0.50f);
        _sfx[SfxId.Dash]        = BuildNoiseMix(0.13f, 280f, 820f, 0.32f, 0.45f);
        _sfx[SfxId.Jump]        = BuildTone(0.13f, 240f, 590f, 0.32f, WaveShape.Triangle);
        _sfx[SfxId.Pickup]      = BuildArp(new[] { 659.25f, 880f }, 0.05f, 0.35f, WaveShape.Sine);
        _sfx[SfxId.PowerUp]     = BuildArp(new[] { 440f, 554.37f, 659.25f, 880f }, 0.06f, 0.42f, WaveShape.Square);
        _sfx[SfxId.Ultimate]    = BuildArp(new[] { 220f, 329.63f, 440f, 659.25f, 880f, 1174.66f }, 0.055f, 0.50f, WaveShape.Saw);
        _sfx[SfxId.BossWarning] = BuildArp(new[] { 220f, 185f, 220f, 185f }, 0.12f, 0.46f, WaveShape.Saw);
        _sfx[SfxId.Victory]     = BuildArp(new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.10f, 0.48f, WaveShape.Triangle);
        _sfx[SfxId.GameOver]    = BuildArp(new[] { 392f, 349.23f, 311.13f, 261.63f }, 0.14f, 0.44f, WaveShape.Saw);
        _sfx[SfxId.Reload]      = BuildArp(new[] { 780f, 420f, 920f }, 0.045f, 0.34f, WaveShape.Square);
    }

    private enum WaveShape { Sine, Square, Saw, Triangle }

    private static Sound BuildTone(float duration, float startFreq, float endFreq, float gain, WaveShape shape)
    {
        int count = Math.Max(64, (int)(SampleRate * duration));
        short[] pcm = new short[count];
        double phase = 0.0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float freq = startFreq + (endFreq - startFreq) * t;
            phase += freq / SampleRate;
            float env = (1f - t) * MathF.Min(1f, t * 25f);
            float s = SampleWave(phase, shape) * gain * env;
            pcm[i] = (short)(Math.Clamp(s, -1f, 1f) * 32000f);
        }
        return CreateSound(pcm);
    }

    private static Sound BuildArp(float[] notes, float noteDur, float gain, WaveShape shape)
    {
        int perNote = Math.Max(64, (int)(SampleRate * noteDur));
        short[] pcm = new short[perNote * notes.Length];
        for (int n = 0; n < notes.Length; n++)
        {
            double phase = 0.0;
            for (int i = 0; i < perNote; i++)
            {
                float t = i / (float)perNote;
                phase += notes[n] / SampleRate;
                float env = (1f - t * 0.85f) * MathF.Min(1f, t * 20f);
                float s = SampleWave(phase, shape) * gain * env;
                pcm[n * perNote + i] = (short)(Math.Clamp(s, -1f, 1f) * 32000f);
            }
        }
        return CreateSound(pcm);
    }

    private static Sound BuildNoiseMix(float duration, float startFreq, float endFreq, float gain, float noiseRatio)
    {
        int count = Math.Max(64, (int)(SampleRate * duration));
        short[] pcm = new short[count];
        var rng = new Random(42 + count);
        double phase = 0.0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)count;
            float freq = startFreq + (endFreq - startFreq) * t;
            phase += freq / SampleRate;
            float env = MathF.Pow(1f - t, 1.4f);
            float tone = SampleWave(phase, WaveShape.Saw);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float s = (tone * (1f - noiseRatio) + noise * noiseRatio) * gain * env;
            pcm[i] = (short)(Math.Clamp(s, -1f, 1f) * 32000f);
        }
        return CreateSound(pcm);
    }

    private static float SampleWave(double phase, WaveShape shape)
    {
        double f = phase - Math.Floor(phase);
        return shape switch
        {
            WaveShape.Sine => MathF.Sin((float)(f * Math.PI * 2.0)),
            WaveShape.Square => f < 0.5 ? 0.85f : -0.85f,
            WaveShape.Saw => (float)(f * 2.0 - 1.0),
            WaveShape.Triangle => (float)(4.0 * Math.Abs(f - 0.5) - 1.0),
            _ => 0f
        };
    }

    private static unsafe Sound CreateSound(short[] pcm)
    {
        fixed (short* ptr = pcm)
        {
            Wave w = new()
            {
                SampleCount = (uint)pcm.Length,
                SampleRate = SampleRate,
                SampleSize = 16,
                Channels = 1,
                Data = ptr
            };
            return Raylib.LoadSoundFromWave(w);
        }
    }

    public void Dispose()
    {
        if (!_audioReady) return;
        foreach (var snd in _sfx.Values)
            Raylib.UnloadSound(snd);
        _sfx.Clear();
        if (_streamStarted)
        {
            Raylib.StopAudioStream(_musicStream);
            Raylib.UnloadAudioStream(_musicStream);
            _streamStarted = false;
        }
        Raylib.CloseAudioDevice();
        _audioReady = false;
    }
}
