using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Action;

public sealed record BeatEmUpTheme(
    string BossName,
    Color SkyTop,
    Color SkyBottom,
    Color FloorColor,
    Color Hero1Color,
    Color Hero2Color,
    Color EnemyColor,
    Color HeavyColor,
    Color BossColor,
    bool HasRain,
    bool HasSwordArc);

/// <summary>
/// 2.5D depth-sorted Beat'em Up engine powering Metro Brawlers, Dino Strikers, and Aether Blade.
/// Features 4-hit combos, jump kicks, dash tackles, healing crates, wave encounters, Boss fights, and 2P Local Co-op.
/// </summary>
public sealed class BeatEmUpGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly BeatEmUpTheme _theme;

    private struct Fighter
    {
        public Vector2 Pos; // X=horizontal, Y=depth lane (370..640)
        public float Z, VelZ; // Jump elevation
        public float Facing;
        public int Hp, MaxHp;
        public float AttackTimer, AttackCd, HurtTimer;
        public int ComboStep;
        public bool IsBoss, IsHeavy, Active;
        public Color Color;
    }

    private struct Pickup { public Vector2 Pos; public bool Active; }

    private Fighter _p1, _p2;
    private readonly Fighter[] _enemies = new Fighter[14];
    private readonly Pickup[] _pickups = new Pickup[4];
    private float _scrollX;
    private readonly Random _rng = new(707);

    public BeatEmUpGame(GameDescriptor descriptor, BeatEmUpTheme theme)
    {
        Descriptor = descriptor;
        _theme = theme;
    }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 3, twoPlayer: ctx.TwoPlayerMode);
        _p1 = new Fighter { Pos = new(240, 500), Facing = 1f, Hp = 100, MaxHp = 100, Color = _theme.Hero1Color, Active = true };
        _p2 = new Fighter { Pos = new(210, 560), Facing = 1f, Hp = 100, MaxHp = 100, Color = _theme.Hero2Color, Active = ctx.TwoPlayerMode };
        _scrollX = 0f;
        SpawnWave(ctx, 1);
    }

    private void SpawnWave(GameContext ctx, int wave)
    {
        Array.Clear(_enemies);
        Array.Clear(_pickups);
        ctx.IsBossActive = wave >= 3;

        int count = wave >= 3 ? 5 : 4 + wave * 2;
        for (int i = 0; i < count && i < _enemies.Length; i++)
        {
            bool boss = wave >= 3 && i == 0;
            bool heavy = !boss && (i % 3 == 0);
            float sx = (i & 1) == 0 ? 1160f + i * 38f : 120f - i * 24f;
            float sy = 400f + (i * 49) % 210;
            _enemies[i] = new Fighter
            {
                Pos = new Vector2(Math.Clamp(sx, 70f, 1210f), sy),
                Facing = -1f,
                Hp = boss ? 260 : (heavy ? 70 : 40),
                MaxHp = boss ? 260 : (heavy ? 70 : 40),
                IsBoss = boss,
                IsHeavy = heavy,
                Color = boss ? _theme.BossColor : (heavy ? _theme.HeavyColor : _theme.EnemyColor),
                Active = true
            };
        }

        if (wave >= 2)
            _pickups[0] = new Pickup { Pos = new Vector2(640f, 520f), Active = true };
        if (ctx.IsBossActive)
            ctx.Audio.PlaySfx(SfxId.BossWarning);
    }

    public void Update(GameContext ctx, float dt)
    {
        _scrollX += dt * 28f;
        UpdateHero(ctx, ref _p1, ctx.Input.P1, dt);
        if (_p2.Active) UpdateHero(ctx, ref _p2, ctx.Input.P2, dt);

        if (ctx.Input.P1.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // Screen-wide Elemental Shockwave Storm
            ctx.Particles.SpawnExplosion(_p1.Pos, Palette.MarqueeAmber, _theme.Hero1Color, 48, 340f, 340f);
            for (int i = 0; i < _enemies.Length; i++)
            {
                if (!_enemies[i].Active) continue;
                DamageEnemy(ctx, ref _enemies[i], 75, _p1.Pos);
            }
        }

        // Healing pickups
        for (int i = 0; i < _pickups.Length; i++)
        {
            if (!_pickups[i].Active) continue;
            if (Vector2.Distance(_p1.Pos, _pickups[i].Pos) < 40f)
            {
                _pickups[i].Active = false;
                _p1.Hp = Math.Min(_p1.MaxHp, _p1.Hp + 45);
                ctx.Audio.PlaySfx(SfxId.PowerUp);
                ctx.Particles.SpawnPopup(_p1.Pos - new Vector2(0, 50), "+45 HP", Palette.PhosphorMint, 1.1f);
            }
        }

        // Update enemies
        int alive = 0;
        for (int i = 0; i < _enemies.Length; i++)
        {
            ref Fighter e = ref _enemies[i];
            if (!e.Active) continue;
            alive++;
            if (e.HurtTimer > 0f) { e.HurtTimer -= dt; continue; }
            if (e.AttackCd > 0f) e.AttackCd -= dt;
            if (e.AttackTimer > 0f) e.AttackTimer -= dt;

            ref Fighter target = ref (_p2.Active && Vector2.DistanceSquared(e.Pos, _p2.Pos) < Vector2.DistanceSquared(e.Pos, _p1.Pos) ? ref _p2 : ref _p1);
            Vector2 delta = target.Pos - e.Pos;
            e.Facing = delta.X >= 0 ? 1f : -1f;

            float reachX = e.IsBoss ? 92f : 64f;
            if (MathF.Abs(delta.X) > reachX || MathF.Abs(delta.Y) > 26f)
            {
                float spd = e.IsBoss ? 148f : (e.IsHeavy ? 105f : 138f);
                Vector2 dir = Physics2D.SafeNormalize(new Vector2(delta.X, delta.Y * 1.3f));
                e.Pos += dir * spd * dt;
                e.Pos.Y = Math.Clamp(e.Pos.Y, 375f, 645f);
            }
            else if (e.AttackCd <= 0f)
            {
                e.AttackTimer = 0.22f;
                e.AttackCd = e.IsBoss ? 1.05f : 1.45f;
                if (target.Z < 24f && ctx.DashTimer <= 0f)
                {
                    int dmg = e.IsBoss ? 22 : (e.IsHeavy ? 16 : 10);
                    target.Hp -= dmg;
                    target.HurtTimer = 0.25f;
                    ctx.CameraFx.AddTrauma(0.32f);
                    ctx.Audio.PlaySfx(SfxId.HitLight, 0.85f, 0.65f);
                    ctx.Particles.SpawnHitSparks(target.Pos - new Vector2(0, 38), Palette.CandyRed, 10, 200f);
                    if (target.Hp <= 0)
                    {
                        ctx.RegisterPlayerDamage(target.Pos);
                        target.Hp = target.MaxHp;
                    }
                }
            }
        }

        if (alive == 0)
        {
            ctx.Wave++;
            ctx.AddScore(1000, _p1.Pos);
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (ctx.Wave > 3) ctx.TriggerVictory();
            else SpawnWave(ctx, ctx.Wave);
        }
    }

    private void UpdateHero(GameContext ctx, ref Fighter p, PlayerInputState inp, float dt)
    {
        if (p.AttackCd > 0f) p.AttackCd -= dt;
        if (p.AttackTimer > 0f) p.AttackTimer -= dt;
        if (p.HurtTimer > 0f) p.HurtTimer -= dt;

        if (inp.DashPressed && ctx.TryTriggerDash(0.22f, 0.85f))
        {
            p.Pos.X = Math.Clamp(p.Pos.X + p.Facing * 125f, 50f, GameContext.Width - 50f);
            ctx.Particles.SpawnShockwave(p.Pos - new Vector2(0, 30), p.Color, 58f, 0.24f, 3f);
            // Dash tackle hits enemies in path
            for (int i = 0; i < _enemies.Length; i++)
                if (_enemies[i].Active && Vector2.Distance(p.Pos, _enemies[i].Pos) < 95f)
                    DamageEnemy(ctx, ref _enemies[i], 22, p.Pos);
        }

        if (MathF.Abs(inp.Move.X) > 0.1f) p.Facing = MathF.Sign(inp.Move.X);
        p.Pos.X = Math.Clamp(p.Pos.X + inp.Move.X * 290f * dt, 48f, GameContext.Width - 48f);
        p.Pos.Y = Math.Clamp(p.Pos.Y + inp.Move.Y * 200f * dt, 375f, 645f);

        if (inp.AltPressed && p.Z <= 0.1f)
        {
            p.VelZ = 470f;
            ctx.Audio.PlaySfx(SfxId.Jump);
        }
        if (p.Z > 0f || p.VelZ > 0f)
        {
            p.Z += p.VelZ * dt;
            p.VelZ -= 1250f * dt;
            if (p.Z <= 0f) { p.Z = 0f; p.VelZ = 0f; }
        }

        if (inp.FirePressed && p.AttackCd <= 0f)
        {
            p.AttackTimer = 0.20f;
            p.AttackCd = 0.18f;
            p.ComboStep = (p.ComboStep + 1) % 4;
            bool finisher = p.ComboStep == 3 || p.Z > 15f;
            int dmg = finisher ? 28 : 16;
            float reach = _theme.HasSwordArc ? 112f : 88f;

            ctx.Audio.PlaySfx(finisher ? SfxId.HitHeavy : SfxId.HitLight, 1.0f + p.ComboStep * 0.08f, 0.65f);
            bool hitAny = false;
            for (int i = 0; i < _enemies.Length; i++)
            {
                ref Fighter e = ref _enemies[i];
                if (!e.Active) continue;
                float dx = (e.Pos.X - p.Pos.X) * p.Facing;
                if (dx >= -16f && dx <= reach && MathF.Abs(e.Pos.Y - p.Pos.Y) < 42f)
                {
                    DamageEnemy(ctx, ref e, dmg, p.Pos);
                    hitAny = true;
                }
            }
            if (hitAny && finisher) ctx.CameraFx.Hitstop(0.045f);
        }
    }

    private void DamageEnemy(GameContext ctx, ref Fighter e, int dmg, Vector2 attackerPos)
    {
        e.Hp -= dmg;
        e.HurtTimer = 0.22f;
        e.Pos.X = Math.Clamp(e.Pos.X + MathF.Sign(e.Pos.X - attackerPos.X) * 26f, 50f, GameContext.Width - 50f);
        ctx.Particles.SpawnHitSparks(e.Pos - new Vector2(0, 42), Palette.MarqueeAmber, 12, 230f);
        ctx.AddScore(dmg * 5, e.Pos - new Vector2(0, 62));

        if (e.Hp <= 0)
        {
            e.Active = false;
            int bonus = e.IsBoss ? 1800 : (e.IsHeavy ? 420 : 220);
            ctx.AddScore(bonus, e.Pos - new Vector2(0, 50));
            ctx.Audio.PlaySfx(SfxId.Explosion, e.IsBoss ? 0.7f : 1.1f, 0.7f);
            ctx.Particles.SpawnExplosion(e.Pos - new Vector2(0, 35), e.Color, Palette.MarqueeAmber, e.IsBoss ? 44 : 22, 260f, e.IsBoss ? 120f : 65f);
            ctx.CameraFx.AddTrauma(e.IsBoss ? 0.8f : 0.3f);
        }
    }

    public void Render(GameContext ctx)
    {
        // Skyline backdrop
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, 315, _theme.SkyTop, _theme.SkyBottom);
        // Parallax buildings / ruins / palms silhouettes
        for (int b = 0; b < 14; b++)
        {
            float bx = ((b * 118f - _scrollX * 0.4f) % (GameContext.Width + 140f) + GameContext.Width + 140f) % (GameContext.Width + 140f) - 70f;
            int bh = 95 + (b * 43) % 130;
            Raylib.DrawRectangle((int)bx, 368 - bh, 82, bh, Palette.WithAlpha(Palette.CabinetIndigo, 215));
            Raylib.DrawRectangle((int)bx + 12, 368 - bh + 16, 14, 14, Palette.WithAlpha(Palette.MarqueeAmber, 130));
            Raylib.DrawRectangle((int)bx + 42, 368 - bh + 44, 14, 14, Palette.WithAlpha(Palette.PhosphorMint, 110));
        }

        // Playable 2.5D Street / Highway Floor
        Raylib.DrawRectangle(0, 368, GameContext.Width, GameContext.Height - 368, _theme.FloorColor);
        Raylib.DrawLineEx(new Vector2(0, 368), new Vector2(GameContext.Width, 368), 3f, Palette.MarqueeAmber);
        for (int x = 0; x < GameContext.Width; x += 96)
            Raylib.DrawRectangle(x, 510, 48, 5, Palette.WithAlpha(Palette.WarmIvory, 50));

        // Rain weather FX if enabled
        if (_theme.HasRain)
        {
            for (int r = 0; r < 55; r++)
            {
                float rx = (r * 97 + ctx.ElapsedSeconds * 210f) % GameContext.Width;
                float ry = (r * 61 + ctx.ElapsedSeconds * 680f) % GameContext.Height;
                Raylib.DrawLine((int)rx, (int)ry, (int)rx - 4, (int)ry + 16, Palette.WithAlpha(Palette.ElectricCobalt, 75));
            }
        }

        // Pickups
        for (int i = 0; i < _pickups.Length; i++)
            if (_pickups[i].Active)
            {
                Raylib.DrawRectangleRounded(new Rectangle(_pickups[i].Pos.X - 16, _pickups[i].Pos.Y - 24, 32, 24), 0.25f, 4, Palette.PhosphorMint);
                Raylib.DrawTextEx(ctx.Assets.MonoFont, "+", _pickups[i].Pos + new Vector2(-5, -21), 18, 1f, Palette.CabinetVoid);
            }

        // Depth-sorted entities (draw back-to-front by Y)
        Span<int> order = stackalloc int[16];
        int count = 0;
        order[count++] = -1; // P1
        if (_p2.Active) order[count++] = -2; // P2
        for (int i = 0; i < _enemies.Length; i++) if (_enemies[i].Active) order[count++] = i;

        for (int a = 0; a < count - 1; a++)
        {
            for (int b = a + 1; b < count; b++)
            {
                float ya = GetY(order[a]), yb = GetY(order[b]);
                if (yb < ya) (order[a], order[b]) = (order[b], order[a]);
            }
        }

        for (int i = 0; i < count; i++)
        {
            int id = order[i];
            if (id == -1) DrawFighter(ctx, _p1, true);
            else if (id == -2) DrawFighter(ctx, _p2, true);
            else DrawFighter(ctx, _enemies[id], false);
        }

        // Hero HP bar bottom-left
        DrawHelpers.DrawProgressBar(new Rectangle(20, 64, 210, 14), _p1.Hp / (float)_p1.MaxHp, Palette.PhosphorMint, Palette.AnodizedSteel, Palette.HairlineBorder);
        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    private float GetY(int id) => id == -1 ? _p1.Pos.Y : (id == -2 ? _p2.Pos.Y : _enemies[id].Pos.Y);

    private void DrawFighter(GameContext ctx, Fighter f, bool isHero)
    {
        float scale = f.IsBoss ? 1.55f : (f.IsHeavy ? 1.22f : 1.0f);
        Vector2 p = f.Pos;
        // Ground contact shadow
        Raylib.DrawEllipse((int)p.X, (int)p.Y + 4, (int)(24 * scale), (int)(9 * scale), Palette.WithAlpha(Color.Black, 135));

        float y = p.Y - f.Z;
        Color body = f.HurtTimer > 0f ? Palette.WarmIvory : f.Color;
        Raylib.DrawRectangleRounded(new Rectangle(p.X - 16 * scale, y - 56 * scale, 32 * scale, 52 * scale), 0.25f, 6, body);
        Raylib.DrawCircleV(new Vector2(p.X, y - 66 * scale), 13f * scale, isHero ? Palette.WarmIvory : Palette.AnodizedSteel);
        // Visor / headband
        Raylib.DrawRectangle((int)(p.X + (f.Facing > 0 ? 0 : -11 * scale)), (int)(y - 70 * scale), (int)(12 * scale), (int)(5 * scale), Palette.MarqueeAmber);

        // Strike arc VFX
        if (f.AttackTimer > 0f)
        {
            float reach = (_theme.HasSwordArc ? 85f : 56f) * scale;
            Vector2 hitPos = new(p.X + f.Facing * reach * 0.72f, y - 38 * scale);
            Color arcCol = _theme.HasSwordArc ? Palette.ElectricCobalt : Palette.MarqueeAmber;
            Raylib.DrawCircleV(hitPos, _theme.HasSwordArc ? 28f : 18f, Palette.WithAlpha(arcCol, 150));
            Raylib.DrawCircleLines((int)hitPos.X, (int)hitPos.Y, _theme.HasSwordArc ? 32f : 22f, Palette.WarmIvory);
        }

        if (!isHero)
            DrawHelpers.DrawProgressBar(new Rectangle(p.X - 24 * scale, y - 88 * scale, 48 * scale, 6), f.Hp / (float)f.MaxHp,
                f.IsBoss ? Palette.MarqueeAmber : Palette.CandyRed, Palette.CabinetVoid, Palette.HairlineBorder);
    }

    public string GetObjectiveText(GameContext ctx) =>
        ctx.IsBossActive
            ? Localization.Pick($"BOSS: {_theme.BossName}", $"BOS: {_theme.BossName}")
            : Localization.Pick($"Clear Wave {ctx.Wave}/3", $"Bersihkan Gelombang {ctx.Wave}/3");
}
