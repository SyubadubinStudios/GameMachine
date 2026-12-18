using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// High-craft 2D arcade sprite and multi-frame keyframe animation renderer used across all 2D games.
/// Drives sprite-gen multi-row keyframe sheets (idle breathe, run cycle, attack combos) plus
/// transparent HD Rodin character/ship/ghost/chomper/drone/frog/hover-car sprites with fallbacks.
/// </summary>
public static class SpriteRenderer2D
{
    private static AssetManager? _boundAssets;

    public static void BindAssets(AssetManager assets) => _boundAssets = assets;

    public static void UnbindAssets(AssetManager assets)
    {
        if (ReferenceEquals(_boundAssets, assets)) _boundAssets = null;
    }

    public static Color BlendTint(Color themeColor, float strength = 0.24f) =>
        Palette.Lerp(Color.White, themeColor, Math.Clamp(strength, 0f, 1f));

    /// <summary>
    /// Draws a grounded/jumping character sprite anchored at feet (footPos), with dynamic
    /// walk bounce, jump stretch, attack lunge, hurt flash, stun stars, and weapon/strike arcs.
    /// </summary>
    public static void DrawCharacter(
        AssetManager assets,
        string spriteKey,
        Vector2 footPos,
        float heightPx,
        float facing,
        Color accentColor,
        float time,
        float zElevation = 0f,
        bool isMoving = false,
        float attackTimer = 0f,
        bool heavyAttack = false,
        bool swordArc = false,
        bool hurtFlash = false,
        bool guarding = false,
        bool stunned = false,
        float tintStrength = 0.20f,
        bool spriteFacesLeft = false,
        bool showGroundRing = false)
    {
        float dir = facing >= 0f ? 1f : -1f;

        // 1. Dynamic contact shadow (shrinks & softens with altitude Z)
        float shadowScale = Math.Clamp(1f - zElevation / 260f, 0.42f, 1f);
        int shRx = Math.Max(8, (int)(heightPx * 0.30f * shadowScale));
        int shRy = Math.Max(4, (int)(heightPx * 0.10f * shadowScale));
        Raylib.DrawEllipse((int)footPos.X, (int)footPos.Y + 3, shRx, shRy, Palette.WithAlpha(Color.Black, (byte)(148 * shadowScale)));

        if (showGroundRing)
        {
            Raylib.DrawEllipseLines((int)footPos.X, (int)footPos.Y + 3, shRx + 4, shRy + 2, Palette.WithAlpha(accentColor, 185));
        }

        // 2. Check for multi-frame sprite-gen keyframe sheet first (idle breathe, run stride, attack combo)
        bool hasSheet = assets.TryGetSpriteSheet(spriteKey, out var sheet) && sheet.Texture.Id != 0;
        bool hasAttackRow = hasSheet && sheet.TryGetState("attack", out _);
        bool hasRunRow = hasSheet && sheet.TryGetState("run", out _);

        // Procedural secondary motion (subtle when driven by true multi-frame keyframes, fuller for single-frame sprites)
        float walkWave = isMoving && zElevation < 2f ? MathF.Sin(time * 16f) : 0f;
        float bobY = hasRunRow ? MathF.Abs(walkWave) * (heightPx * 0.014f) : MathF.Abs(walkWave) * (heightPx * 0.055f);
        float breathe = hasSheet ? 0f : MathF.Sin(time * 4.5f) * 0.025f;

        float scaleX = 1f - breathe;
        float scaleY = 1f + breathe;
        float tiltDeg = hasRunRow ? walkWave * 1.4f * dir : walkWave * 4.5f * dir;
        float lungeX = 0f;

        if (zElevation > 4f)
        {
            scaleX = hasRunRow ? 0.97f : 0.92f;
            scaleY = hasRunRow ? 1.04f : 1.10f;
            tiltDeg = dir * (hasRunRow ? 3.5f : 7f);
        }
        if (attackTimer > 0f)
        {
            float atkPhase = Math.Clamp(attackTimer * 5f, 0f, 1f);
            lungeX = dir * heightPx * (heavyAttack ? (hasAttackRow ? 0.14f : 0.24f) : (hasAttackRow ? 0.09f : 0.16f)) * atkPhase;
            scaleX = hasAttackRow ? 1.04f : 1.12f;
            scaleY = hasAttackRow ? 0.98f : 0.94f;
            tiltDeg = dir * (hasAttackRow ? (heavyAttack ? 4f : 2f) : (heavyAttack ? 12f : 8f)) * atkPhase;
        }
        if (hurtFlash)
        {
            lungeX = -dir * heightPx * 0.10f;
            tiltDeg = -dir * 13f;
        }
        if (stunned)
        {
            tiltDeg = MathF.Sin(time * 14f) * 8f;
        }

        float drawY = footPos.Y - zElevation - bobY;
        float drawX = footPos.X + lungeX;

        Color tint = hurtFlash
            ? new Color(255, 175, 175, 255)
            : (stunned ? Palette.Lerp(Color.White, Palette.MutedSlate, 0.42f) : BlendTint(accentColor, tintStrength));

        // 3. Draw multi-frame sprite-gen keyframe sheet, single HD transparent sprite, or articulated fallback
        if (hasSheet)
        {
            SpriteAnimRow rowInfo;
            int frameIdx;
            if (attackTimer > 0f && sheet.TryGetState("attack", out var atkRow))
            {
                rowInfo = atkRow;
                if (spriteKey.Equals("spr_commando_hero", StringComparison.OrdinalIgnoreCase))
                {
                    frameIdx = 1 + ((int)(time * 14f) & 1);
                }
                else
                {
                    float maxDur = heavyAttack ? 0.26f : 0.22f;
                    float progress = 1f - Math.Clamp(attackTimer / maxDur, 0f, 1f);
                    frameIdx = Math.Clamp((int)(progress * atkRow.Frames), 0, atkRow.Frames - 1);
                }
            }
            else if ((isMoving || zElevation > 4f) && sheet.TryGetState("run", out var runRow))
            {
                rowInfo = runRow;
                frameIdx = zElevation > 4f
                    ? Math.Min(3, runRow.Frames - 1) // Airborne leap frame
                    : ((int)(MathF.Max(0f, time) * runRow.Fps)) % runRow.Frames;
            }
            else if (sheet.TryGetState("idle", out var idleRow))
            {
                rowInfo = idleRow;
                frameIdx = ((int)(MathF.Max(0f, time) * idleRow.Fps)) % idleRow.Frames;
            }
            else
            {
                rowInfo = new SpriteAnimRow(0, 4, 6f);
                frameIdx = ((int)(MathF.Max(0f, time) * 6f)) % 4;
            }

            // Each 256x256 cell holds a ~206px tall character with feet locked to baselineY=244
            const float targetContentPx = 206f;
            float cellScale = heightPx / targetContentPx;
            float drawW = sheet.CellWidth * cellScale * scaleX;
            float drawH = sheet.CellHeight * cellScale * scaleY;

            bool flipX = spriteFacesLeft ? (dir > 0f) : (dir < 0f);
            float sx = frameIdx * sheet.CellWidth;
            float sy = rowInfo.Row * sheet.CellHeight;
            Rectangle src = new(sx, sy, flipX ? -sheet.CellWidth : sheet.CellWidth, sheet.CellHeight);

            float footRatio = (float)sheet.BaselineY / Math.Max(1, sheet.CellHeight);
            Vector2 origin = new(drawW * 0.5f, drawH * footRatio);
            Rectangle dst = new(drawX, drawY, drawW, drawH);

            if (attackTimer > 0.08f)
            {
                Rectangle ghostDst = new(drawX - dir * 10f, drawY, drawW, drawH);
                Raylib.DrawTexturePro(sheet.Texture, src, ghostDst, origin, tiltDeg * 0.6f, Palette.WithAlpha(accentColor, 80));
            }

            Raylib.DrawTexturePro(sheet.Texture, src, dst, origin, tiltDeg, tint);
        }
        else if (assets.TryGetTexture(spriteKey, out Texture2D tex) && tex.Id != 0)
        {
            float aspect = (float)tex.Width / Math.Max(1, tex.Height);
            float drawH = heightPx * scaleY;
            float drawW = heightPx * aspect * scaleX;

            bool flipX = spriteFacesLeft ? (dir > 0f) : (dir < 0f);
            Rectangle src = new(0f, 0f, flipX ? -tex.Width : tex.Width, tex.Height);
            Rectangle dst = new(drawX, drawY - drawH * 0.48f, drawW, drawH);
            Vector2 origin = new(drawW * 0.5f, drawH * 0.5f);

            if (attackTimer > 0.08f)
            {
                Rectangle ghostDst = new(drawX - dir * 10f, dst.Y, drawW, drawH);
                Raylib.DrawTexturePro(tex, src, ghostDst, origin, tiltDeg * 0.6f, Palette.WithAlpha(accentColor, 85));
            }

            Raylib.DrawTexturePro(tex, src, dst, origin, tiltDeg, tint);
        }
        else
        {
            DrawArticulatedHumanoidFallback(new Vector2(drawX, drawY), heightPx, dir, accentColor, time, isMoving, attackTimer > 0f, swordArc, hurtFlash);
        }

        // 4. Guard shield barrier
        if (guarding)
        {
            Vector2 shieldPos = new(drawX + dir * heightPx * 0.34f, drawY - heightPx * 0.52f);
            Raylib.DrawCircleV(shieldPos, heightPx * 0.34f, Palette.WithAlpha(Palette.ElectricCobalt, 62));
            Raylib.DrawCircleLines((int)shieldPos.X, (int)shieldPos.Y, heightPx * 0.34f, Palette.ElectricCobalt);
            Raylib.DrawCircleLines((int)shieldPos.X, (int)shieldPos.Y, heightPx * 0.28f, Palette.WarmIvory);
        }

        // 5. Dynamic Energy Strike / Katana Crescent Arc VFX
        if (attackTimer > 0f)
        {
            DrawAttackArc(new Vector2(drawX, drawY - heightPx * 0.54f), dir, heightPx, swordArc, heavyAttack, accentColor);
        }

        // 6. Orbiting Stun Stars
        if (stunned)
        {
            Vector2 headTop = new(drawX, drawY - heightPx * 1.02f);
            for (int s = 0; s < 3; s++)
            {
                float a = time * 6.5f + s * (MathF.PI * 2f / 3f);
                Vector2 sp = headTop + new Vector2(MathF.Cos(a) * heightPx * 0.24f, MathF.Sin(a) * heightPx * 0.08f);
                Raylib.DrawPoly(sp, 5, 5.5f, time * 180f, Palette.MarqueeAmber);
            }
        }
    }

    /// <summary>
    /// Draws a centered transparent sprite (for top-down heroes, floating bosses, dungeon sprites, critters).
    /// </summary>
    public static void DrawCenteredSprite(
        AssetManager assets,
        string spriteKey,
        Vector2 centerPos,
        float sizePx,
        float facing,
        Color accentColor,
        float time,
        float rotationDeg = 0f,
        bool hoverBob = false,
        bool hurtFlash = false,
        float tintStrength = 0.20f,
        bool spriteFacesLeft = false,
        bool drawShadow = true,
        bool showAuraRing = false)
    {
        float dir = facing >= 0f ? 1f : -1f;
        float bob = hoverBob ? MathF.Sin(time * 6.5f) * (sizePx * 0.06f) : 0f;

        if (drawShadow)
            Raylib.DrawEllipse((int)centerPos.X, (int)(centerPos.Y + sizePx * 0.42f), (int)(sizePx * 0.34f), (int)(sizePx * 0.12f), Palette.WithAlpha(Color.Black, 130));

        if (showAuraRing)
            Raylib.DrawCircleLines((int)centerPos.X, (int)centerPos.Y, sizePx * 0.46f, Palette.WithAlpha(accentColor, 175));

        if (assets.TryGetTexture(spriteKey, out Texture2D tex) && tex.Id != 0)
        {
            float aspect = (float)tex.Width / Math.Max(1, tex.Height);
            float drawH = sizePx;
            float drawW = sizePx * aspect;
            bool flipX = spriteFacesLeft ? (dir > 0f) : (dir < 0f);
            Rectangle src = new(0f, 0f, flipX ? -tex.Width : tex.Width, tex.Height);
            Rectangle dst = new(centerPos.X, centerPos.Y + bob, drawW, drawH);
            Vector2 origin = new(drawW * 0.5f, drawH * 0.5f);
            Color tint = hurtFlash ? new Color(255, 220, 220, 255) : BlendTint(accentColor, tintStrength);
            Raylib.DrawTexturePro(tex, src, dst, origin, rotationDeg, tint);
        }
        else
        {
            DrawArticulatedHumanoidFallback(centerPos + new Vector2(0, sizePx * 0.45f + bob), sizePx, dir, accentColor, time, true, false, false, hurtFlash);
        }
    }

    private static void DrawAttackArc(Vector2 shoulderPos, float dir, float heightPx, bool swordArc, bool heavy, Color accent)
    {
        float radius = heightPx * (swordArc ? (heavy ? 0.80f : 0.66f) : (heavy ? 0.48f : 0.38f));
        Vector2 arcCenter = shoulderPos + new Vector2(dir * heightPx * 0.28f, 0f);
        float startAng = dir > 0f ? -58f : 122f;
        float endAng = dir > 0f ? 52f : 238f;
        Color outerCol = swordArc ? (heavy ? Palette.MarqueeAmber : Palette.PhosphorMint) : (heavy ? Palette.MarqueeAmber : accent);

        Raylib.DrawRing(arcCenter, radius * 0.76f, radius, startAng, endAng, 16, Palette.WithAlpha(outerCol, 155));
        Raylib.DrawRing(arcCenter, radius * 0.90f, radius * 1.02f, startAng + 10f, endAng - 10f, 16, Palette.WithAlpha(Palette.WarmIvory, 220));
    }

    /// <summary>
    /// Detailed multi-part articulated humanoid fallback when headless or texture missing (never plain box+circle).
    /// </summary>
    public static void DrawArticulatedHumanoidFallback(
        Vector2 footPos, float h, float dir, Color primary, float time, bool moving, bool attacking, bool sword, bool hurt)
    {
        float s = h / 90f;
        float swing = moving ? MathF.Sin(time * 16f) * 10f * s : 0f;
        Color coat = hurt ? Palette.WarmIvory : primary;
        Color pants = Palette.CabinetIndigo;
        Color skin = new(242, 198, 160, 255);

        // Legs & boots
        Vector2 hip = footPos + new Vector2(0, -34f * s);
        Vector2 footL = footPos + new Vector2(-10f * s - swing, -2f * s);
        Vector2 footR = footPos + new Vector2(10f * s + swing, -2f * s);
        Raylib.DrawLineEx(hip + new Vector2(-5 * s, 0), footL, 8f * s, pants);
        Raylib.DrawLineEx(hip + new Vector2(5 * s, 0), footR, 8f * s, pants);
        Raylib.DrawRectangleRounded(new Rectangle(footL.X - 6 * s, footL.Y - 5 * s, 14 * s, 7 * s), 0.4f, 4, Palette.AnodizedSteel);
        Raylib.DrawRectangleRounded(new Rectangle(footR.X - 6 * s, footR.Y - 5 * s, 14 * s, 7 * s), 0.4f, 4, Palette.AnodizedSteel);

        // Torso & belt
        Rectangle torso = new(footPos.X - 15f * s, footPos.Y - 68f * s, 30f * s, 36f * s);
        Raylib.DrawRectangleRounded(torso, 0.28f, 6, coat);
        Raylib.DrawRectangleRoundedLinesEx(torso, 0.28f, 6, 1.8f, Palette.CabinetVoid);
        Raylib.DrawRectangle((int)(torso.X + 2), (int)(torso.Y + torso.Height - 7 * s), (int)(torso.Width - 4), (int)(5 * s), Palette.MarqueeAmber);

        // Arms & gloves
        Vector2 shld = footPos + new Vector2(dir * 6f * s, -60f * s);
        Vector2 fist = attacking
            ? shld + new Vector2(dir * 34f * s, -4f * s)
            : shld + new Vector2(dir * 16f * s + swing * 0.4f, 10f * s);
        Raylib.DrawLineEx(shld, fist, 7f * s, skin);
        Raylib.DrawCircleV(fist, 6f * s, Palette.WarmIvory);
        if (sword)
        {
            Vector2 tip = fist + new Vector2(dir * 38f * s, attacking ? -6f * s : -24f * s);
            Raylib.DrawLineEx(fist, tip, 4f * s, Palette.PhosphorMint);
            Raylib.DrawLineEx(fist, tip, 1.8f * s, Palette.WarmIvory);
        }

        // Head, hair & glowing visor
        Vector2 head = footPos + new Vector2(0, -80f * s);
        Raylib.DrawCircleV(head, 12f * s, skin);
        Raylib.DrawCircleLines((int)head.X, (int)head.Y, 12f * s, Palette.CabinetVoid);
        Raylib.DrawRectangleRounded(new Rectangle(head.X - 11f * s, head.Y - 12f * s, 22f * s, 7f * s), 0.4f, 4, Palette.CabinetVoid);
        Raylib.DrawRectangle((int)(head.X + (dir > 0 ? 1 * s : -11 * s)), (int)(head.Y - 4 * s), (int)(11 * s), (int)(4 * s), Palette.MarqueeAmber);
    }

    // =========================================================================
    // ENHANCED HD ARCADE RENDERERS FOR CLASSIC NON-HUMANOID SPRITES
    // =========================================================================

    /// <summary>
    /// Stylized metallic Neon Muncher with HD 2-frame chomping Rodin sprite (and geometric fallback).
    /// </summary>
    public static void DrawNeonMuncher(Vector2 pos, Vector2 dir, float mouthAngleDeg, float radius, float time)
    {
        float baseAng = MathF.Atan2(dir.Y, dir.X) * (180f / MathF.PI);
        Raylib.DrawCircleV(pos, radius + 5f, Palette.WithAlpha(Palette.MarqueeAmber, 42));

        string key = mouthAngleDeg >= 21f ? "spr_chomper_open" : "spr_chomper_closed";
        if (_boundAssets is not null && _boundAssets.TryGetTexture(key, out Texture2D tex) && tex.Id != 0)
        {
            float size = radius * 2.45f;
            float squash = 1f + MathF.Sin(time * 18f) * 0.04f;
            bool flipX = dir.X < -0.5f;
            float rotDeg = flipX ? 0f : baseAng;
            Rectangle src = new(0f, 0f, flipX ? -tex.Width : tex.Width, tex.Height);
            Rectangle dst = new(pos.X, pos.Y, size * squash, size / squash);
            Raylib.DrawTexturePro(tex, src, dst, new Vector2(dst.Width * 0.5f, dst.Height * 0.5f), rotDeg, Color.White);
            return;
        }

        Raylib.DrawCircleSector(pos, radius + 1.5f, baseAng + mouthAngleDeg, baseAng + 360f - mouthAngleDeg, 24, Palette.CabinetVoid);
        Raylib.DrawCircleSector(pos, radius, baseAng + mouthAngleDeg, baseAng + 360f - mouthAngleDeg, 24, Palette.MarqueeAmber);
        Raylib.DrawCircleSector(pos + new Vector2(-2f, -2f), radius * 0.65f, baseAng + mouthAngleDeg + 15f, baseAng + 345f - mouthAngleDeg, 18, Palette.WithAlpha(Palette.WarmIvory, 75));

        // Glowing cyber eye positioned perpendicular to movement direction
        Vector2 upPerp = dir.X < -0.2f ? new Vector2(0, -1) : (MathF.Abs(dir.Y) > 0.5f ? new Vector2(1, 0) : new Vector2(0, -1));
        Vector2 eyePos = pos + dir * (radius * 0.15f) + upPerp * (radius * 0.42f);
        Raylib.DrawCircleV(eyePos, 3.8f, Palette.CabinetVoid);
        Raylib.DrawCircleV(eyePos + dir * 1.1f, 1.9f, Palette.PhosphorMint);
    }

    /// <summary>
    /// Animated holographic Cyber-Ghost using HD Rodin sprite tinted dynamically per ghost / frightened state.
    /// </summary>
    public static void DrawCyberGhost(Vector2 pos, Vector2 dir, Color bodyCol, bool frightened, bool flashing, float time)
    {
        Color col = frightened ? (flashing ? Palette.WarmIvory : Palette.ElectricCobalt) : bodyCol;
        float r = 15f;

        // Soft aura
        Raylib.DrawCircleV(pos, r + 4f, Palette.WithAlpha(col, 42));

        if (_boundAssets is not null && _boundAssets.TryGetTexture("spr_cyber_ghost", out Texture2D tex) && tex.Id != 0)
        {
            float bob = MathF.Sin(time * 9f) * 2.2f;
            float swayDeg = MathF.Sin(time * 6.5f) * 5.5f;
            float drawH = 38f;
            float drawW = drawH * ((float)tex.Width / Math.Max(1, tex.Height));
            bool flipX = dir.X < -0.2f;
            Rectangle src = new(0f, 0f, flipX ? -tex.Width : tex.Width, tex.Height);
            Rectangle dst = new(pos.X, pos.Y + bob, drawW, drawH);
            Color tint = frightened
                ? (flashing ? Palette.WarmIvory : Palette.Lerp(Color.White, Palette.ElectricCobalt, 0.72f))
                : Palette.Lerp(Color.White, bodyCol, 0.58f);
            Raylib.DrawTexturePro(tex, src, dst, new Vector2(drawW * 0.5f, drawH * 0.5f), swayDeg, tint);
            return;
        }

        // Dome + torso
        Raylib.DrawCircleV(pos + new Vector2(0, -3f), r, col);
        Raylib.DrawRectangle((int)(pos.X - r), (int)(pos.Y - 3f), (int)(r * 2f), 13, col);

        // Animated 4-lobe scalloped tentacle skirt
        float wave = MathF.Sin(time * 14f);
        for (int k = 0; k < 4; k++)
        {
            float sx = pos.X - r + 3.8f + k * 7.5f;
            float sy = pos.Y + 10f + ((k & 1) == 0 ? wave : -wave) * 2.4f;
            Raylib.DrawCircleV(new Vector2(sx, sy), 4.2f, col);
        }

        // Specular highlight arc
        Raylib.DrawCircleV(pos + new Vector2(-5f, -9f), 4f, Palette.WithAlpha(Palette.WarmIvory, 95));

        // Expressive eyes
        Vector2 eL = pos + new Vector2(-5.5f, -5f);
        Vector2 eR = pos + new Vector2(5.5f, -5f);
        if (frightened)
        {
            Raylib.DrawCircleV(eL, 3.2f, Palette.MarqueeAmber);
            Raylib.DrawCircleV(eR, 3.2f, Palette.MarqueeAmber);
            // Wavy frightened mouth
            for (int m = -8; m <= 6; m += 4)
                Raylib.DrawLineEx(pos + new Vector2(m, 3 + ((m / 4) & 1) * 3), pos + new Vector2(m + 4, 3 + (((m / 4) + 1) & 1) * 3), 2f, Palette.WarmIvory);
        }
        else
        {
            Raylib.DrawCircleV(eL, 4.3f, Palette.WarmIvory);
            Raylib.DrawCircleV(eR, 4.3f, Palette.WarmIvory);
            Vector2 look = Physics2D.SafeNormalize(dir) * 2f;
            Raylib.DrawCircleV(eL + look, 2.2f, Palette.CabinetVoid);
            Raylib.DrawCircleV(eR + look, 2.2f, Palette.CabinetVoid);
            // Determined arcade brow lines
            Raylib.DrawLineEx(eL + new Vector2(-4, -5), eL + new Vector2(4, -3), 1.8f, Palette.CabinetVoid);
            Raylib.DrawLineEx(eR + new Vector2(-4, -3), eR + new Vector2(4, -5), 1.8f, Palette.CabinetVoid);
        }
    }

    /// <summary>
    /// Detailed HD 2D Arcade Starfighter using Rodin transparent sprite (supports arbitrary rotation angle).
    /// </summary>
    public static void DrawStarfighter(Vector2 pos, float angleRad, Color wingCol, Color accentCol, float scale, float time)
    {
        if (_boundAssets is not null && _boundAssets.TryGetTexture("spr_starfighter", out Texture2D tex) && tex.Id != 0)
        {
            float drawW = 58f * scale;
            float drawH = drawW * ((float)tex.Height / Math.Max(1, tex.Width));
            float rotDeg = angleRad * (180f / MathF.PI);
            float pulse = 1f + MathF.Sin(time * 24f) * 0.03f;
            Rectangle src = new(0f, 0f, tex.Width, tex.Height);
            Rectangle dst = new(pos.X, pos.Y, drawW * pulse, drawH);
            Color tint = BlendTint(wingCol, 0.25f);
            Raylib.DrawTexturePro(tex, src, dst, new Vector2(dst.Width * 0.5f, dst.Height * 0.5f), rotDeg, tint);
            return;
        }

        Vector2 fwd = new(MathF.Cos(angleRad), MathF.Sin(angleRad));
        Vector2 rgt = new(-fwd.Y, fwd.X);
        float s = scale;

        // Pulsing twin ion thruster flames
        float fl = (10f + 5f * MathF.Sin(time * 38f)) * s;
        Vector2 engL = pos - fwd * (14f * s) - rgt * (7f * s);
        Vector2 engR = pos - fwd * (14f * s) + rgt * (7f * s);
        Raylib.DrawTriangle(engL - fwd * fl, engL + rgt * (3.5f * s), engL - rgt * (3.5f * s), Palette.MarqueeAmber);
        Raylib.DrawTriangle(engR - fwd * fl, engR + rgt * (3.5f * s), engR - rgt * (3.5f * s), Palette.MarqueeAmber);

        // Swept main wings
        Vector2 nose = pos + fwd * (24f * s);
        Vector2 wL = pos - fwd * (13f * s) - rgt * (22f * s);
        Vector2 wR = pos - fwd * (13f * s) + rgt * (22f * s);
        Vector2 tail = pos - fwd * (10f * s);
        Raylib.DrawTriangle(nose, wL, tail, wingCol);
        Raylib.DrawTriangle(nose, tail, wR, wingCol);
        Raylib.DrawTriangleLines(nose, wL, tail, Palette.WarmIvory);
        Raylib.DrawTriangleLines(nose, tail, wR, Palette.WarmIvory);

        // Wingtip cannons
        Raylib.DrawLineEx(wL + fwd * (6f * s), wL + fwd * (18f * s), 2.8f * s, accentCol);
        Raylib.DrawLineEx(wR + fwd * (6f * s), wR + fwd * (18f * s), 2.8f * s, accentCol);

        // Fuselage core + glowing cyan cockpit glass
        Vector2 cTip = pos + fwd * (18f * s);
        Vector2 cL = pos - fwd * (11f * s) - rgt * (7f * s);
        Vector2 cR = pos - fwd * (11f * s) + rgt * (7f * s);
        Raylib.DrawTriangle(cTip, cL, cR, Palette.WarmIvory);
        Raylib.DrawCircleV(pos + fwd * (4f * s), 5.2f * s, Palette.CabinetIndigo);
        Raylib.DrawCircleV(pos + fwd * (5f * s), 3.4f * s, Palette.PhosphorMint);
    }

    /// <summary>
    /// Detailed insectoid alien squadron invader using HD Rodin transparent sprite + commander energy shield.
    /// </summary>
    public static void DrawAlienInvader(Vector2 pos, int tier, Color col, float time, float scale = 1f)
    {
        if (_boundAssets is not null && _boundAssets.TryGetTexture("spr_alien_drone", out Texture2D tex) && tex.Id != 0)
        {
            float flapScale = 1f + MathF.Sin(time * 13f + pos.X * 0.05f) * 0.07f;
            float drawW = (tier >= 2 ? 52f : 44f) * scale * flapScale;
            float drawH = drawW * ((float)tex.Height / Math.Max(1, tex.Width)) / flapScale;
            float swayDeg = MathF.Sin(time * 7f + pos.Y * 0.04f) * 6f;
            Rectangle src = new(0f, 0f, tex.Width, tex.Height);
            Rectangle dst = new(pos.X, pos.Y, drawW, drawH);
            Color tint = BlendTint(col, 0.30f);
            if (tier >= 2)
                Raylib.DrawCircleLines((int)pos.X, (int)pos.Y, 24f * scale, Palette.WithAlpha(Palette.MarqueeAmber, 155));
            Raylib.DrawTexturePro(tex, src, dst, new Vector2(drawW * 0.5f, drawH * 0.5f), swayDeg, tint);
            return;
        }

        float flap = MathF.Sin(time * 12f + pos.X * 0.05f) * 5f * scale;
        float s = scale;

        // Flapping outer energy wings
        Raylib.DrawTriangle(pos + new Vector2(-4 * s, -4 * s), pos + new Vector2(-22 * s, -12 * s + flap), pos + new Vector2(-16 * s, 10 * s), col);
        Raylib.DrawTriangle(pos + new Vector2(4 * s, -4 * s), pos + new Vector2(16 * s, 10 * s), pos + new Vector2(22 * s, -12 * s + flap), col);

        // Armored carapace
        Raylib.DrawPoly(pos, 6, 13f * s, 30f, Palette.CabinetIndigo);
        Raylib.DrawPolyLinesEx(pos, 6, 13f * s, 30f, 2f, col);

        // Glowing eyes & mandibles
        Raylib.DrawCircleV(pos + new Vector2(-5 * s, 2 * s), 3.2f * s, Palette.MarqueeAmber);
        Raylib.DrawCircleV(pos + new Vector2(5 * s, 2 * s), 3.2f * s, Palette.MarqueeAmber);
        Raylib.DrawLineEx(pos + new Vector2(-6 * s, 10 * s), pos + new Vector2(-2 * s, 17 * s), 2.5f * s, Palette.WarmIvory);
        Raylib.DrawLineEx(pos + new Vector2(6 * s, 10 * s), pos + new Vector2(2 * s, 17 * s), 2.5f * s, Palette.WarmIvory);

        if (tier >= 2)
        {
            // Commander crown horn & energy shield ring
            Raylib.DrawTriangle(pos + new Vector2(0, -21 * s), pos + new Vector2(-7 * s, -11 * s), pos + new Vector2(7 * s, -11 * s), Palette.MarqueeAmber);
            Raylib.DrawCircleLines((int)pos.X, (int)pos.Y, 22f * s, Palette.WithAlpha(Palette.MarqueeAmber, 125));
        }
    }

    /// <summary>
    /// Expressive neon Cyber-Frog hopper using HD Rodin transparent sprite with squash-and-stretch hop!
    /// </summary>
    public static void DrawCyberFrog(Vector2 pos, float time, bool hopping)
    {
        Raylib.DrawEllipse((int)pos.X, (int)pos.Y + 6, hopping ? 14 : 18, hopping ? 9 : 12, Palette.WithAlpha(Color.Black, 115));

        if (_boundAssets is not null && _boundAssets.TryGetTexture("spr_cyber_frog", out Texture2D tex) && tex.Id != 0)
        {
            float sx = hopping ? 0.90f : 1f + MathF.Sin(time * 7f) * 0.04f;
            float sy = hopping ? 1.18f : 1f - MathF.Sin(time * 7f) * 0.04f;
            float drawH = 44f * sy;
            float drawW = 44f * ((float)tex.Width / Math.Max(1, tex.Height)) * sx;
            float lift = hopping ? -5f : 0f;
            Rectangle src = new(0f, 0f, tex.Width, tex.Height);
            Rectangle dst = new(pos.X, pos.Y + lift, drawW, drawH);
            Raylib.DrawTexturePro(tex, src, dst, new Vector2(drawW * 0.5f, drawH * 0.5f), 0f, Color.White);
            return;
        }

        float legExt = hopping ? 7f : MathF.Sin(time * 8f) * 1.5f;

        // Hind legs
        Raylib.DrawLineEx(pos + new Vector2(-10, 4), pos + new Vector2(-19, 10 + legExt), 5f, Palette.PhosphorMint);
        Raylib.DrawLineEx(pos + new Vector2(10, 4), pos + new Vector2(19, 10 + legExt), 5f, Palette.PhosphorMint);
        // Front arms
        Raylib.DrawLineEx(pos + new Vector2(-10, -5), pos + new Vector2(-16, -12 - legExt * 0.4f), 4f, Palette.PhosphorMint);
        Raylib.DrawLineEx(pos + new Vector2(10, -5), pos + new Vector2(16, -12 - legExt * 0.4f), 4f, Palette.PhosphorMint);

        // Armored body & dorsal stripe
        Raylib.DrawEllipse((int)pos.X, (int)pos.Y, 15, 13, Palette.PhosphorMint);
        Raylib.DrawEllipseLines((int)pos.X, (int)pos.Y, 15, 13, Palette.CabinetVoid);
        Raylib.DrawEllipse((int)pos.X, (int)pos.Y + 1, 6, 8, Palette.ElectricCobalt);

        // Expressive twin frog eyes on top
        Raylib.DrawCircleV(pos + new Vector2(-7, -10), 5.5f, Palette.WarmIvory);
        Raylib.DrawCircleV(pos + new Vector2(7, -10), 5.5f, Palette.WarmIvory);
        Raylib.DrawCircleV(pos + new Vector2(-7, -11), 2.8f, Palette.CabinetVoid);
        Raylib.DrawCircleV(pos + new Vector2(7, -11), 2.8f, Palette.CabinetVoid);
    }

    /// <summary>
    /// Top-down cyber hover vehicle using HD Rodin transparent sprite + directional flip & neon underglow.
    /// </summary>
    public static void DrawHoverVehicle(Rectangle r, Color bodyCol, bool movingRight)
    {
        // Underglow
        Raylib.DrawRectangleRounded(new Rectangle(r.X - 3, r.Y - 2, r.Width + 6, r.Height + 4), 0.35f, 6, Palette.WithAlpha(bodyCol, 50));

        if (_boundAssets is not null && _boundAssets.TryGetTexture("spr_hover_car", out Texture2D tex) && tex.Id != 0)
        {
            Rectangle src = new(0f, 0f, movingRight ? tex.Width : -tex.Width, tex.Height);
            Rectangle dst = new(r.X - 4f, r.Y - 4f, r.Width + 8f, r.Height + 8f);
            Color tint = BlendTint(bodyCol, 0.50f);
            Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, tint);
            return;
        }

        // Chassis
        Raylib.DrawRectangleRounded(r, 0.32f, 6, bodyCol);
        Raylib.DrawRectangleRoundedLinesEx(r, 0.32f, 6, 1.6f, Palette.WarmIvory);
        // Cockpit cabin windshield
        float cabX = movingRight ? r.X + r.Width * 0.34f : r.X + r.Width * 0.20f;
        Raylib.DrawRectangleRounded(new Rectangle(cabX, r.Y + 6f, r.Width * 0.42f, r.Height - 12f), 0.3f, 4, Palette.CabinetIndigo);
        Raylib.DrawRectangleRounded(new Rectangle(cabX + 4f, r.Y + 9f, r.Width * 0.22f, r.Height - 18f), 0.3f, 4, Palette.WithAlpha(Palette.ElectricCobalt, 165));
        // Headlights & Taillights
        float frontX = movingRight ? r.X + r.Width - 6f : r.X + 1f;
        float rearX = movingRight ? r.X + 1f : r.X + r.Width - 5f;
        Raylib.DrawRectangle((int)frontX, (int)(r.Y + 5f), 5, 7, Palette.MarqueeAmber);
        Raylib.DrawRectangle((int)frontX, (int)(r.Y + r.Height - 12f), 5, 7, Palette.MarqueeAmber);
        Raylib.DrawRectangle((int)rearX, (int)(r.Y + 6f), 4, 6, Palette.CandyRed);
        Raylib.DrawRectangle((int)rearX, (int)(r.Y + r.Height - 12f), 4, 6, Palette.CandyRed);
    }

    /// <summary>
    /// Armored cyber-centipede segment with articulated legs, dorsal glow, and horned mandibles on the head.
    /// </summary>
    public static void DrawCentipedeSegment(Vector2 pos, float dirX, bool isHead, float time, int idx)
    {
        float wiggle = MathF.Sin(time * 22f + idx * 0.9f) * 4f;
        // Articulated arthropod legs
        Raylib.DrawLineEx(pos + new Vector2(-4, -10), pos + new Vector2(-10 + wiggle, -18), 2.5f, Palette.MarqueeAmber);
        Raylib.DrawLineEx(pos + new Vector2(4, -10), pos + new Vector2(10 - wiggle, -18), 2.5f, Palette.MarqueeAmber);
        Raylib.DrawLineEx(pos + new Vector2(-4, 10), pos + new Vector2(-10 - wiggle, 18), 2.5f, Palette.MarqueeAmber);
        Raylib.DrawLineEx(pos + new Vector2(4, 10), pos + new Vector2(10 + wiggle, 18), 2.5f, Palette.MarqueeAmber);

        Color body = isHead ? Palette.MarqueeAmber : Palette.CandyRed;
        Raylib.DrawCircleV(pos, 14.5f, body);
        Raylib.DrawCircleLines((int)pos.X, (int)pos.Y, 14.5f, Palette.WarmIvory);
        Raylib.DrawCircleV(pos, 6f, Palette.CabinetIndigo);

        if (isHead)
        {
            float d = dirX >= 0 ? 1f : -1f;
            Raylib.DrawCircleV(pos + new Vector2(d * 6f, -5f), 3.4f, Palette.PhosphorMint);
            Raylib.DrawCircleV(pos + new Vector2(d * 6f, 5f), 3.4f, Palette.PhosphorMint);
            Raylib.DrawLineEx(pos + new Vector2(d * 11f, -6f), pos + new Vector2(d * 20f, -11f), 2.2f, Palette.WarmIvory);
            Raylib.DrawLineEx(pos + new Vector2(d * 11f, 6f), pos + new Vector2(d * 20f, 11f), 2.2f, Palette.WarmIvory);
        }
    }

    /// <summary>
    /// Bioluminescent spotted arcade mushroom for Myriad Crawler.
    /// </summary>
    public static void DrawNeonMushroom(Vector2 center, int hp)
    {
        float r = 9f + hp * 2.5f;
        Color cap = hp == 3 ? Palette.PhosphorMint : (hp == 2 ? Palette.ElectricCobalt : Palette.SunsetCoral);
        // Stalk
        Raylib.DrawRectangleRounded(new Rectangle(center.X - 5f, center.Y + 1f, 10f, 12f), 0.35f, 4, Palette.WarmIvory);
        // Cap dome
        Raylib.DrawCircleSector(center + new Vector2(0, 3f), r, 180f, 360f, 16, cap);
        Raylib.DrawLineEx(center + new Vector2(-r, 3f), center + new Vector2(r, 3f), 2f, Palette.CabinetVoid);
        // Glowing spots
        Raylib.DrawCircleV(center + new Vector2(-4f, -4f), 2.4f, Palette.WarmIvory);
        Raylib.DrawCircleV(center + new Vector2(4f, -2f), 2.0f, Palette.WarmIvory);
    }
}
