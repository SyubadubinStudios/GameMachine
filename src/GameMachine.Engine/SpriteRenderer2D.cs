using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// High-craft 2D arcade sprite and articulated animation renderer used across all 2D games.
/// Renders transparent HD character/enemy/boss sprites with dynamic squash-and-stretch,
/// walk bounce, attack lunges, energy slash arcs, guard barriers, stun stars, and ground shadows,
/// plus detailed multi-layer HD renderers for ships, ghosts, cyber-frogs, centipedes, and fallback rigs.
/// </summary>
public static class SpriteRenderer2D
{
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

        // 2. Procedural motion transforms (squash/stretch, walk bob, lunge, tilt)
        float walkWave = isMoving && zElevation < 2f ? MathF.Sin(time * 16f) : 0f;
        float bobY = MathF.Abs(walkWave) * (heightPx * 0.055f);
        float breathe = MathF.Sin(time * 4.5f) * 0.025f;

        float scaleX = 1f - breathe;
        float scaleY = 1f + breathe;
        float tiltDeg = walkWave * 4.5f * dir;
        float lungeX = 0f;

        if (zElevation > 4f)
        {
            scaleX = 0.92f;
            scaleY = 1.10f;
            tiltDeg = dir * 7f;
        }
        if (attackTimer > 0f)
        {
            float atkPhase = Math.Clamp(attackTimer * 5f, 0f, 1f);
            lungeX = dir * heightPx * (heavyAttack ? 0.24f : 0.16f) * atkPhase;
            scaleX = 1.12f;
            scaleY = 0.94f;
            tiltDeg = dir * (heavyAttack ? 12f : 8f) * atkPhase;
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

        // 3. Draw HD transparent sprite (or articulated multi-part fallback)
        if (assets.TryGetTexture(spriteKey, out Texture2D tex) && tex.Id != 0)
        {
            float aspect = (float)tex.Width / Math.Max(1, tex.Height);
            float drawH = heightPx * scaleY;
            float drawW = heightPx * aspect * scaleX;

            bool flipX = spriteFacesLeft ? (dir > 0f) : (dir < 0f);
            Rectangle src = new(0f, 0f, flipX ? -tex.Width : tex.Width, tex.Height);
            Rectangle dst = new(drawX, drawY - drawH * 0.48f, drawW, drawH);
            Vector2 origin = new(drawW * 0.5f, drawH * 0.5f);

            Color tint = hurtFlash
                ? new Color(255, 175, 175, 255)
                : (stunned ? Palette.Lerp(Color.White, Palette.MutedSlate, 0.42f) : BlendTint(accentColor, tintStrength));

            // Subtle attack afterimage silhouette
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
    /// Stylized metallic Neon Muncher with specular dome highlight, cyber-eye, and energy chomp rim.
    /// </summary>
    public static void DrawNeonMuncher(Vector2 pos, Vector2 dir, float mouthAngleDeg, float radius, float time)
    {
        float baseAng = MathF.Atan2(dir.Y, dir.X) * (180f / MathF.PI);
        Raylib.DrawCircleV(pos, radius + 5f, Palette.WithAlpha(Palette.MarqueeAmber, 48));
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
    /// Animated scalloped Cyber-Ghost with fluttering plasma skirt, glossy dome highlight, and expressive eyes.
    /// </summary>
    public static void DrawCyberGhost(Vector2 pos, Vector2 dir, Color bodyCol, bool frightened, bool flashing, float time)
    {
        Color col = frightened ? (flashing ? Palette.WarmIvory : Palette.ElectricCobalt) : bodyCol;
        float r = 15f;

        // Soft aura
        Raylib.DrawCircleV(pos, r + 4f, Palette.WithAlpha(col, 42));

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
    /// Detailed multi-part 2D Arcade Starfighter (supports arbitrary angle in radians, swept wings, canopy, twin thrusters).
    /// </summary>
    public static void DrawStarfighter(Vector2 pos, float angleRad, Color wingCol, Color accentCol, float scale, float time)
    {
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
    /// Detailed insectoid alien squadron invader with flapping wings, glowing eyes, and mandibles.
    /// </summary>
    public static void DrawAlienInvader(Vector2 pos, int tier, Color col, float time, float scale = 1f)
    {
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
    /// Expressive neon Cyber-Frog hopper with articulated legs, glowing eyes, and jetpack boost!
    /// </summary>
    public static void DrawCyberFrog(Vector2 pos, float time, bool hopping)
    {
        float legExt = hopping ? 7f : MathF.Sin(time * 8f) * 1.5f;
        Raylib.DrawEllipse((int)pos.X, (int)pos.Y + 4, 18, 12, Palette.WithAlpha(Color.Black, 110));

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
    /// Top-down cyber hover vehicle with cabin glass, glowing dual headlights, crimson taillights, and neon underglow.
    /// </summary>
    public static void DrawHoverVehicle(Rectangle r, Color bodyCol, bool movingRight)
    {
        // Underglow
        Raylib.DrawRectangleRounded(new Rectangle(r.X - 3, r.Y - 2, r.Width + 6, r.Height + 4), 0.35f, 6, Palette.WithAlpha(bodyCol, 55));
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
