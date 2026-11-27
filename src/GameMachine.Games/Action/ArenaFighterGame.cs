using System.Numerics;
using GameMachine.Engine;
using GameMachine.Runtime;
using Raylib_cs;

namespace GameMachine.Games.Action;

public sealed record ArenaFighterTheme(
    string P1Name,
    string P2Name,
    Color SkyTop,
    Color SkyBottom,
    Color FloorColor,
    Color P1Color,
    Color P2Color,
    bool IsWeaponDuel);

/// <summary>
/// Crisp 1v1 Arcade Fighting engine powering Hyper Duelist &amp; Ronin Clash.
/// Features light/heavy attacks, energy projectiles / iaijutsu dash strikes, guard/parry,
/// hitstop freeze frames, combo scaling, EX Super Ultimate, AI FSM, and 2P Local Versus.
/// </summary>
public sealed class ArenaFighterGame : IArcadeGame
{
    public GameDescriptor Descriptor { get; }
    private readonly ArenaFighterTheme _theme;

    private struct Duelist
    {
        public Vector2 Pos, Vel;
        public float Facing;
        public int Hp, MaxHp;
        public float AtkTimer, AtkCd, StunTimer;
        public bool Guarding, HeavyAtk;
        public Color Color;
    }

    private struct Projectile { public Vector2 Pos, Vel; public int Owner; public Color Color; public bool Active; }

    private const float FloorY = 595f;
    private Duelist _p1, _p2;
    private readonly Projectile[] _proj = new Projectile[16];
    private int _p1Rounds, _p2Rounds;
    private float _aiDecisionTimer;
    private readonly Random _rng = new(808);

    public ArenaFighterGame(GameDescriptor descriptor, ArenaFighterTheme theme)
    {
        Descriptor = descriptor;
        _theme = theme;
    }

    public void Start(GameContext ctx)
    {
        ctx.ResetSession(Descriptor.Id, lives: 2, twoPlayer: ctx.TwoPlayerMode);
        _p1Rounds = 0;
        _p2Rounds = 0;
        ResetRound();
    }

    private void ResetRound()
    {
        Array.Clear(_proj);
        _p1 = new Duelist { Pos = new(340, FloorY), Facing = 1f, Hp = 100, MaxHp = 100, Color = _theme.P1Color };
        _p2 = new Duelist { Pos = new(940, FloorY), Facing = -1f, Hp = 100, MaxHp = 100, Color = _theme.P2Color };
    }

    public void Update(GameContext ctx, float dt)
    {
        _p1.Facing = _p2.Pos.X >= _p1.Pos.X ? 1f : -1f;
        _p2.Facing = -_p1.Facing;

        UpdateDuelist(ctx, ref _p1, ref _p2, ctx.Input.P1, 1, dt);

        if (ctx.TwoPlayerMode)
        {
            UpdateDuelist(ctx, ref _p2, ref _p1, ctx.Input.P2, 2, dt);
        }
        else
        {
            // Reactive FSM AI opponent
            _aiDecisionTimer -= dt;
            float dist = MathF.Abs(_p1.Pos.X - _p2.Pos.X);
            var aiInp = new PlayerInputState();
            if (dist > (_theme.IsWeaponDuel ? 135f : 105f))
                aiInp.Move.X = _p2.Facing * 0.85f;
            else if (dist < 65f)
                aiInp.Move.X = -_p2.Facing * 0.5f;

            if (_aiDecisionTimer <= 0f)
            {
                _aiDecisionTimer = 0.28f + (float)_rng.NextDouble() * 0.35f;
                if (dist < 140f)
                {
                    if (_p1.AtkTimer > 0f && _rng.NextDouble() < 0.45) aiInp.AltHeld = true;
                    else aiInp.FirePressed = true;
                }
                else if (_rng.NextDouble() < 0.38)
                {
                    aiInp.AltPressed = true;
                }
            }
            UpdateDuelist(ctx, ref _p2, ref _p1, aiInp, 2, dt);
        }

        // Update projectiles
        for (int i = 0; i < _proj.Length; i++)
        {
            ref Projectile pr = ref _proj[i];
            if (!pr.Active) continue;
            pr.Pos += pr.Vel * dt;
            ctx.Particles.SpawnNeonTrail(pr.Pos, pr.Color, 7f, 0.14f);
            if (pr.Pos.X < 40 || pr.Pos.X > GameContext.Width - 40) { pr.Active = false; continue; }

            ref Duelist tgt = ref (pr.Owner == 1 ? ref _p2 : ref _p1);
            if (Vector2.Distance(pr.Pos, tgt.Pos - new Vector2(0, 52)) < 44f)
            {
                pr.Active = false;
                ApplyHit(ctx, ref tgt, pr.Owner == 1, 14, pr.Pos);
            }
        }

        // Round resolution
        if (_p2.Hp <= 0)
        {
            _p1Rounds++;
            ctx.Wave = _p1Rounds + 1;
            ctx.AddScore(1800, _p2.Pos - new Vector2(0, 60));
            ctx.Audio.PlaySfx(SfxId.PowerUp);
            if (_p1Rounds >= 2) ctx.TriggerVictory();
            else ResetRound();
        }
        else if (_p1.Hp <= 0)
        {
            _p2Rounds++;
            ctx.RegisterPlayerDamage(_p1.Pos - new Vector2(0, 50));
            if (_p2Rounds >= 2) ctx.TriggerGameOver();
            else ResetRound();
        }
    }

    private void UpdateDuelist(GameContext ctx, ref Duelist self, ref Duelist foe, PlayerInputState inp, int owner, float dt)
    {
        if (self.AtkCd > 0f) self.AtkCd -= dt;
        if (self.AtkTimer > 0f) self.AtkTimer -= dt;
        if (self.StunTimer > 0f) { self.StunTimer -= dt; return; }

        self.Guarding = inp.Move.X * self.Facing < -0.25f && self.Pos.Y >= FloorY - 1f;

        if (inp.DashPressed && (owner != 1 || ctx.TryTriggerDash(0.18f, 0.85f)))
        {
            self.Vel.X = self.Facing * 560f;
            ctx.Particles.SpawnShockwave(self.Pos - new Vector2(0, 40), self.Color, 55f, 0.22f, 3f);
        }

        if (owner == 1 && inp.UltimatePressed && ctx.TryConsumeUltimate())
        {
            // EX Super Wave / Iaijutsu Flash!
            ctx.Particles.SpawnExplosion(self.Pos - new Vector2(0, 50), Palette.MarqueeAmber, self.Color, 36, 300f, 140f);
            if (_theme.IsWeaponDuel)
            {
                self.Pos.X = Math.Clamp(foe.Pos.X - self.Facing * 64f, 80f, GameContext.Width - 80f);
                ApplyHit(ctx, ref foe, true, 36, foe.Pos - new Vector2(0, 50));
            }
            else
            {
                SpawnProjectile(self.Pos + new Vector2(self.Facing * 48f, -55f), new Vector2(self.Facing * 720f, 0f), owner, Palette.MarqueeAmber);
                SpawnProjectile(self.Pos + new Vector2(self.Facing * 28f, -72f), new Vector2(self.Facing * 720f, 0f), owner, Palette.PhosphorMint);
            }
        }

        self.Vel.X = Physics2D.MoveToward(self.Vel.X, inp.Move.X * 320f, 1800f * dt);
        if (inp.JumpPressed && self.Pos.Y >= FloorY - 1f)
        {
            self.Vel.Y = -620f;
            ctx.Audio.PlaySfx(SfxId.Jump, 1.0f, 0.45f);
        }
        self.Vel.Y += 1650f * dt;
        self.Pos += self.Vel * dt;
        self.Pos.X = Math.Clamp(self.Pos.X, 75f, GameContext.Width - 75f);
        if (self.Pos.Y > FloorY) { self.Pos.Y = FloorY; self.Vel.Y = 0f; }

        if ((inp.FirePressed || inp.AltPressed) && self.AtkCd <= 0f)
        {
            bool heavy = inp.AltPressed;
            self.HeavyAtk = heavy;
            self.AtkTimer = heavy ? 0.24f : 0.16f;
            self.AtkCd = heavy ? 0.42f : 0.24f;

            if (heavy && !_theme.IsWeaponDuel && MathF.Abs(foe.Pos.X - self.Pos.X) > 130f)
            {
                // Fireball special!
                SpawnProjectile(self.Pos + new Vector2(self.Facing * 44f, -56f), new Vector2(self.Facing * 560f, 0f), owner, self.Color);
                ctx.Audio.PlaySfx(SfxId.Laser, 0.85f, 0.55f);
            }
            else
            {
                float reach = (_theme.IsWeaponDuel ? 138f : 102f) + (heavy ? 24f : 0f);
                float dx = (foe.Pos.X - self.Pos.X) * self.Facing;
                if (dx >= -10f && dx <= reach && MathF.Abs(foe.Pos.Y - self.Pos.Y) < 76f)
                {
                    int dmg = heavy ? (_theme.IsWeaponDuel ? 22 : 16) : (_theme.IsWeaponDuel ? 12 : 9);
                    ApplyHit(ctx, ref foe, owner == 1, dmg, foe.Pos - new Vector2(0, 56));
                }
                else
                {
                    ctx.Audio.PlaySfx(SfxId.Dash, 1.35f, 0.35f);
                }
            }
        }
    }

    private void SpawnProjectile(Vector2 pos, Vector2 vel, int owner, Color col)
    {
        for (int i = 0; i < _proj.Length; i++)
        {
            if (_proj[i].Active) continue;
            _proj[i] = new Projectile { Pos = pos, Vel = vel, Owner = owner, Color = col, Active = true };
            return;
        }
    }

    private void ApplyHit(GameContext ctx, ref Duelist victim, bool p1Scored, int dmg, Vector2 fxPos)
    {
        if (victim.Guarding)
        {
            dmg = Math.Max(2, dmg / 4);
            ctx.Audio.PlaySfx(SfxId.HitLight, 1.5f, 0.5f);
            ctx.Particles.SpawnShockwave(fxPos, Palette.ElectricCobalt, 42f, 0.2f, 3f);
            ctx.Particles.SpawnPopup(fxPos - new Vector2(20, 26), "GUARD", Palette.ElectricCobalt, 0.9f);
        }
        else
        {
            victim.StunTimer = 0.22f;
            victim.Vel.X = -victim.Facing * 240f;
            ctx.Audio.PlaySfx(dmg >= 16 ? SfxId.HitHeavy : SfxId.HitLight);
            ctx.CameraFx.Hitstop(dmg >= 16 ? 0.055f : 0.025f);
            ctx.CameraFx.AddTrauma(dmg >= 16 ? 0.42f : 0.22f);
            ctx.Particles.SpawnHitSparks(fxPos, Palette.MarqueeAmber, 16, 260f);
            if (p1Scored) ctx.AddScore(dmg * 18, fxPos - new Vector2(0, 28));
        }
        victim.Hp = Math.Max(0, victim.Hp - dmg);
    }

    public void Render(GameContext ctx)
    {
        Raylib.DrawRectangleGradientV(0, 54, GameContext.Width, (int)FloorY - 54, _theme.SkyTop, _theme.SkyBottom);

        // Arena backdrop centerpiece (sun / dojo torii moon)
        Raylib.DrawCircle(640, 265, 115, Palette.WithAlpha(Palette.MarqueeAmber, 38));
        Raylib.DrawCircle(640, 265, 82, Palette.WithAlpha(Palette.SunsetCoral, 48));

        // Blossom petals for Ronin Clash
        if (_theme.IsWeaponDuel)
        {
            for (int p = 0; p < 28; p++)
            {
                float px = (p * 137 + ctx.ElapsedSeconds * (45f + (p % 3) * 18f)) % GameContext.Width;
                float py = 60 + ((p * 89 + ctx.ElapsedSeconds * 55f) % (FloorY - 60));
                Raylib.DrawCircleV(new Vector2(px, py), 4f, Palette.WithAlpha(Palette.CandyRed, 165));
            }
        }

        // Dojo Floor
        Raylib.DrawRectangle(0, (int)FloorY, GameContext.Width, GameContext.Height - (int)FloorY, _theme.FloorColor);
        Raylib.DrawLineEx(new Vector2(0, FloorY), new Vector2(GameContext.Width, FloorY), 3f, Palette.MarqueeAmber);

        // Fighting Health Bars (Top Arena Overlay below HUD)
        DrawHealthHeader(ctx, 70, _theme.P1Name, _p1.Hp / 100f, _p1Rounds, _p1.Color, leftAlign: true);
        DrawHealthHeader(ctx, GameContext.Width - 470, _theme.P2Name, _p2.Hp / 100f, _p2Rounds, _p2.Color, leftAlign: false);
        DrawHelpers.DrawCenteredText(ctx.Assets.DisplayFont, "VS", 640, 74, 34, 2f, Palette.MarqueeAmber);

        DrawDuelist(ctx, _p1);
        DrawDuelist(ctx, _p2);

        for (int i = 0; i < _proj.Length; i++)
            if (_proj[i].Active)
            {
                Raylib.DrawCircleV(_proj[i].Pos, 18f, Palette.WithAlpha(_proj[i].Color, 110));
                Raylib.DrawCircleV(_proj[i].Pos, 10f, Palette.WarmIvory);
            }

        ctx.Particles.Draw(ctx.Assets.MonoFont);
    }

    private static void DrawHealthHeader(GameContext ctx, float x, string name, float pct, int rounds, Color accent, bool leftAlign)
    {
        Raylib.DrawTextEx(ctx.Assets.DisplayFont, name, new Vector2(leftAlign ? x : x + 280, 66), 24, 1.2f, Palette.WarmIvory);
        DrawHelpers.DrawProgressBar(new Rectangle(x, 96, 400, 18), pct, accent, Palette.AnodizedSteel, Palette.HairlineBorder);
        for (int r = 0; r < 2; r++)
        {
            float rx = leftAlign ? x + r * 24f + 10f : x + 390f - r * 24f;
            Raylib.DrawCircle((int)rx, 126, 7, r < rounds ? Palette.MarqueeAmber : Palette.AnodizedSteel);
        }
    }

    private void DrawDuelist(GameContext ctx, Duelist d)
    {
        Vector2 p = d.Pos;
        Raylib.DrawEllipse((int)p.X, (int)FloorY + 4, 34, 10, Palette.WithAlpha(Color.Black, 145));

        Color c = d.StunTimer > 0f ? Palette.WarmIvory : d.Color;
        Raylib.DrawRectangleRounded(new Rectangle(p.X - 20, p.Y - 92, 40, 88), 0.25f, 6, c);
        Raylib.DrawCircleV(new Vector2(p.X, p.Y - 108), 16f, Palette.WarmIvory);
        Raylib.DrawRectangle((int)(p.X + (d.Facing > 0 ? 2 : -16)), (int)(p.Y - 113), 14, 6, Palette.MarqueeAmber);

        if (d.Guarding)
            Raylib.DrawCircleLines((int)(p.X + d.Facing * 24), (int)(p.Y - 56), 34f, Palette.ElectricCobalt);

        if (d.AtkTimer > 0f)
        {
            float len = _theme.IsWeaponDuel ? 115f : 68f;
            Vector2 start = new(p.X + d.Facing * 18f, p.Y - 62f);
            Vector2 end = start + new Vector2(d.Facing * len, d.HeavyAtk ? -14f : 4f);
            Raylib.DrawLineEx(start, end, _theme.IsWeaponDuel ? 7f : 12f, d.HeavyAtk ? Palette.MarqueeAmber : Palette.WarmIvory);
        }
    }

    public string GetObjectiveText(GameContext ctx) =>
        Localization.Pick($"Best of 3 · Rounds {_p1Rounds}-{_p2Rounds}", $"Terbaik dari 3 · Ronde {_p1Rounds}-{_p2Rounds}");
}
