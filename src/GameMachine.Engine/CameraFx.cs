using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Modern arcade Camera FX controller: trauma-squared screen shake, tactile hitstop freeze frames,
/// time-dilation slow motion (for Ultimate skills), and screen flash overlays.
/// </summary>
public sealed class CameraFx
{
    private float _trauma;
    private float _hitstopTimer;
    private float _slowMoTimer;
    private float _slowMoScale = 1f;
    private float _flashAlpha;
    private Color _flashColor = Color.White;
    private float _time;

    public Vector2 ShakeOffset { get; private set; }
    public bool IsHitstop => _hitstopTimer > 0f;
    public float TimeScale => _hitstopTimer > 0f ? 0f : (_slowMoTimer > 0f ? _slowMoScale : 1f);

    public void AddTrauma(float amount) => _trauma = Math.Clamp(_trauma + amount, 0f, 1f);

    public void Hitstop(float durationSeconds) => _hitstopTimer = MathF.Max(_hitstopTimer, durationSeconds);

    public void SlowMotion(float durationSeconds, float scale = 0.35f)
    {
        _slowMoTimer = MathF.Max(_slowMoTimer, durationSeconds);
        _slowMoScale = Math.Clamp(scale, 0.1f, 1f);
    }

    public void Flash(Color color, float alpha = 0.55f)
    {
        _flashColor = color;
        _flashAlpha = MathF.Max(_flashAlpha, Math.Clamp(alpha, 0f, 0.9f));
    }

    public void Reset()
    {
        _trauma = 0f;
        _hitstopTimer = 0f;
        _slowMoTimer = 0f;
        _flashAlpha = 0f;
        ShakeOffset = Vector2.Zero;
    }

    public float Update(float rawDt, float shakeScale)
    {
        _time += rawDt;

        if (_hitstopTimer > 0f)
        {
            _hitstopTimer = MathF.Max(0f, _hitstopTimer - rawDt);
        }

        if (_slowMoTimer > 0f)
        {
            _slowMoTimer = MathF.Max(0f, _slowMoTimer - rawDt);
        }

        if (_trauma > 0f)
        {
            float shake = _trauma * _trauma * 18f * Math.Clamp(shakeScale, 0f, 2f);
            ShakeOffset = new Vector2(
                MathF.Sin(_time * 73.1f) * shake,
                MathF.Cos(_time * 91.7f) * shake);
            _trauma = MathF.Max(0f, _trauma - rawDt * 2.1f);
        }
        else
        {
            ShakeOffset = Vector2.Zero;
        }

        if (_flashAlpha > 0f)
        {
            _flashAlpha = MathF.Max(0f, _flashAlpha - rawDt * 2.6f);
        }

        return rawDt * TimeScale;
    }

    public void DrawFlashOverlay(int width, int height)
    {
        if (_flashAlpha > 0.01f)
        {
            Raylib.DrawRectangle(0, 0, width, height, Palette.WithAlphaF(_flashColor, _flashAlpha));
        }
    }
}
