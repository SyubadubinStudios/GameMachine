using System.Numerics;
using Raylib_cs;

namespace GameMachine.Engine;

/// <summary>
/// Zero-allocation per-frame snapshot of unified Keyboard/Mouse + Gamepad controls for P1 and P2.
/// </summary>
public struct PlayerInputState
{
    public Vector2 Move;
    public bool FireHeld;
    public bool FirePressed;
    public bool AltHeld;
    public bool AltPressed;
    public bool JumpPressed;
    public bool JumpHeld;
    public bool DashPressed;
    public bool UltimatePressed;
    public bool UpPressed;
    public bool DownPressed;
    public bool LeftPressed;
    public bool RightPressed;
}

/// <summary>
/// Cross-platform unified input handler. Defaults to Keyboard/Mouse and seamlessly supports Gamepad
/// with configurable layout presets in Options.
/// </summary>
public sealed class InputManager
{
    public const int VirtualWidth = 1280;
    public const int VirtualHeight = 720;

    // Shared Virtual Arcade Touch Controller geometry (1280x720 virtual space)
    public static readonly Vector2 TouchStickCenter = new(146f, 560f);
    public const float TouchStickRadius = 82f;
    public static readonly Vector2 TouchAtkCenter   = new(1154f, 586f);
    public const float TouchAtkRadius = 50f;
    public static readonly Vector2 TouchAltCenter   = new(1042f, 612f);
    public const float TouchAltRadius = 40f;
    public static readonly Vector2 TouchDashCenter  = new(1056f, 502f);
    public const float TouchDashRadius = 36f;
    public static readonly Vector2 TouchUltCenter   = new(1166f, 474f);
    public const float TouchUltRadius = 36f;
    public static readonly Rectangle TouchPauseRect = new(1156f, 60f, 108f, 34f);

    public PlayerInputState P1;
    public PlayerInputState P2;

    public Vector2 MousePos { get; private set; }
    public Vector2 MouseDelta { get; private set; }
    public bool MouseLeftPressed { get; private set; }
    public bool MouseLeftHeld { get; private set; }
    public bool MouseRightPressed { get; private set; }
    public bool MouseRightHeld { get; private set; }
    public float MouseWheel { get; private set; }

    // Live Multi-Touch visual feedback state
    public Vector2 VirtualStickOffset { get; private set; }
    public bool VirtualAtkDown { get; private set; }
    public bool VirtualAltDown { get; private set; }
    public bool VirtualDashDown { get; private set; }
    public bool VirtualUltDown { get; private set; }
    public bool IsTouchActive { get; private set; }

    public bool ConfirmPressed { get; private set; }
    public bool BackPressed { get; private set; }
    public bool PausePressed { get; private set; }
    public bool TabNextPressed { get; private set; }
    public bool TabPrevPressed { get; private set; }
    public bool ScreenshotPressed { get; private set; }

    public bool AnyGamepadAvailable { get; private set; }
    public string ActiveGamepadName { get; private set; } = string.Empty;

    private Vector2 _lastMouse;
    private float _prevAxisX;
    private float _prevAxisY;
    private int _prevTouchCount;
    private Vector2 _menuDragOrigin;
    private float _menuDragAccumY;
    private bool _prevTouchAtk;
    private bool _prevTouchAlt;
    private bool _prevTouchDash;
    private bool _prevTouchUlt;
    private bool _prevTouchPause;
    private bool _prevPlayfieldTap;
    private float _prevTouchStickX;
    private float _prevTouchStickY;

    public void Update(GameSettings settings, Rectangle renderDestRect, bool isGameplayActive = false)
    {
        int pad = settings.GamepadIndex;
        AnyGamepadAvailable = Raylib.IsGamepadAvailable(pad);
        ActiveGamepadName = AnyGamepadAvailable ? Raylib.GetGamepadName_(pad) : string.Empty;

        // Map pointer accurately into virtual 1280x720 coordinate space
        float scaleX = renderDestRect.Width > 1f ? VirtualWidth / renderDestRect.Width : 1f;
        float scaleY = renderDestRect.Height > 1f ? VirtualHeight / renderDestRect.Height : 1f;

        Vector2 MapToVirtual(Vector2 raw) => new(
            Math.Clamp((raw.X - renderDestRect.X) * scaleX, 0f, VirtualWidth),
            Math.Clamp((raw.Y - renderDestRect.Y) * scaleY, 0f, VirtualHeight));

        int touchCount = Raylib.GetTouchPointCount();
        IsTouchActive = touchCount > 0 || OperatingSystem.IsAndroid();

        Vector2 rawMouse = touchCount > 0 ? Raylib.GetTouchPosition(0) : Raylib.GetMousePosition();
        MousePos = MapToVirtual(rawMouse);
        MouseDelta = MousePos - _lastMouse;
        _lastMouse = MousePos;

        bool touchJustStarted = touchCount > 0 && _prevTouchCount == 0;
        MouseLeftPressed = Raylib.IsMouseButtonPressed(MouseButton.Left) || touchJustStarted;
        MouseLeftHeld = Raylib.IsMouseButtonDown(MouseButton.Left) || touchCount > 0;
        MouseRightPressed = Raylib.IsMouseButtonPressed(MouseButton.Right);
        MouseRightHeld = Raylib.IsMouseButtonDown(MouseButton.Right);
        MouseWheel = Raylib.GetMouseWheelMove();

        // Vertical swipe-to-scroll on Hub & Menus when using touch
        if (!isGameplayActive && touchCount == 1)
        {
            if (touchJustStarted)
            {
                _menuDragOrigin = MousePos;
                _menuDragAccumY = 0f;
            }
            else
            {
                float dy = MousePos.Y - _menuDragOrigin.Y;
                _menuDragOrigin = MousePos;
                _menuDragAccumY += dy;
                if (MathF.Abs(_menuDragAccumY) >= 48f)
                {
                    MouseWheel += MathF.Sign(_menuDragAccumY);
                    _menuDragAccumY = 0f;
                }
            }
        }
        else
        {
            _menuDragAccumY = 0f;
        }
        _prevTouchCount = touchCount;

        bool useArrowsForP1 = settings.KeyboardLayout == KeyboardPreset.ArrowsClassic;
        bool padActive = AnyGamepadAvailable && settings.InputDevice == InputDevicePreference.Gamepad;
        bool padAssist = AnyGamepadAvailable; // Allow gamepad seamlessly even in KB mode

        // --- PLAYER 1 ---
        float x1 = 0f, y1 = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left)) x1 -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right)) x1 += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up)) y1 -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down)) y1 += 1f;

        bool upP1 = Raylib.IsKeyPressed(KeyboardKey.W) || Raylib.IsKeyPressed(KeyboardKey.Up);
        bool dnP1 = Raylib.IsKeyPressed(KeyboardKey.S) || Raylib.IsKeyPressed(KeyboardKey.Down);
        bool ltP1 = Raylib.IsKeyPressed(KeyboardKey.A) || Raylib.IsKeyPressed(KeyboardKey.Left);
        bool rtP1 = Raylib.IsKeyPressed(KeyboardKey.D) || Raylib.IsKeyPressed(KeyboardKey.Right);

        bool fireHeld1 = Raylib.IsKeyDown(KeyboardKey.Space) ||
                         Raylib.IsKeyDown(useArrowsForP1 ? KeyboardKey.Z : KeyboardKey.J);
        bool firePres1 = Raylib.IsKeyPressed(KeyboardKey.Space) ||
                         Raylib.IsKeyPressed(useArrowsForP1 ? KeyboardKey.Z : KeyboardKey.J);
        if (!isGameplayActive || settings.UiProfile != PlatformUiProfile.TouchOverlay)
        {
            fireHeld1 |= MouseLeftHeld;
            firePres1 |= MouseLeftPressed;
        }
        bool altHeld1  = MouseRightHeld || Raylib.IsKeyDown(useArrowsForP1 ? KeyboardKey.X : KeyboardKey.K);
        bool altPres1  = MouseRightPressed || Raylib.IsKeyPressed(useArrowsForP1 ? KeyboardKey.X : KeyboardKey.K);
        bool jumpHeld1 = Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up) ||
                         Raylib.IsKeyDown(KeyboardKey.Space);
        bool jumpPres1 = Raylib.IsKeyPressed(KeyboardKey.W) || Raylib.IsKeyPressed(KeyboardKey.Up) ||
                         Raylib.IsKeyPressed(KeyboardKey.Space);
        bool dashPres1 = Raylib.IsKeyPressed(KeyboardKey.LeftShift) ||
                         Raylib.IsKeyPressed(useArrowsForP1 ? KeyboardKey.C : KeyboardKey.L);
        bool ultPres1  = Raylib.IsKeyPressed(KeyboardKey.E) || Raylib.IsKeyPressed(KeyboardKey.Q) ||
                         Raylib.IsKeyPressed(useArrowsForP1 ? KeyboardKey.V : KeyboardKey.U) ||
                         Raylib.IsMouseButtonPressed(MouseButton.Middle);

        if (padAssist)
        {
            float ax = Raylib.GetGamepadAxisMovement(pad, GamepadAxis.LeftX);
            float ay = Raylib.GetGamepadAxisMovement(pad, GamepadAxis.LeftY);
            float dz = settings.GamepadDeadzone;
            if (MathF.Abs(ax) < dz) ax = 0f;
            if (MathF.Abs(ay) < dz) ay = 0f;

            if (Raylib.IsGamepadButtonDown(pad, GamepadButton.LeftFaceLeft)) ax = -1f;
            if (Raylib.IsGamepadButtonDown(pad, GamepadButton.LeftFaceRight)) ax = 1f;
            if (Raylib.IsGamepadButtonDown(pad, GamepadButton.LeftFaceUp)) ay = -1f;
            if (Raylib.IsGamepadButtonDown(pad, GamepadButton.LeftFaceDown)) ay = 1f;

            if (MathF.Abs(ax) > 0.01f) x1 = ax;
            if (MathF.Abs(ay) > 0.01f) y1 = ay;

            upP1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.LeftFaceUp) || (ay < -0.55f && _prevAxisY >= -0.55f);
            dnP1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.LeftFaceDown) || (ay > 0.55f && _prevAxisY <= 0.55f);
            ltP1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.LeftFaceLeft) || (ax < -0.55f && _prevAxisX >= -0.55f);
            rtP1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.LeftFaceRight) || (ax > 0.55f && _prevAxisX <= 0.55f);
            _prevAxisX = ax;
            _prevAxisY = ay;

            fireHeld1 |= Raylib.IsGamepadButtonDown(pad, GamepadButton.RightFaceDown) ||
                         Raylib.IsGamepadButtonDown(pad, GamepadButton.RightTrigger2);
            firePres1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceDown) ||
                         Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightTrigger2);
            altHeld1  |= Raylib.IsGamepadButtonDown(pad, GamepadButton.RightFaceLeft) ||
                         Raylib.IsGamepadButtonDown(pad, GamepadButton.RightFaceRight);
            altPres1  |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceLeft) ||
                         Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceRight);
            jumpPres1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceDown);
            jumpHeld1 |= Raylib.IsGamepadButtonDown(pad, GamepadButton.RightFaceDown);
            dashPres1 |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.LeftTrigger1) ||
                         Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightTrigger1);
            ultPres1  |= Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceUp);

            // In Gamepad mode, right stick also steers virtual crosshair for Light Gun games!
            if (padActive)
            {
                float rx = Raylib.GetGamepadAxisMovement(pad, GamepadAxis.RightX);
                float ry = Raylib.GetGamepadAxisMovement(pad, GamepadAxis.RightY);
                if (MathF.Abs(rx) > dz || MathF.Abs(ry) > dz)
                {
                    MousePos = new Vector2(
                        Math.Clamp(MousePos.X + rx * 14f, 0f, VirtualWidth),
                        Math.Clamp(MousePos.Y + ry * 14f, 0f, VirtualHeight));
                }
            }
        }

        Vector2 mv1 = new(x1, y1);
        if (mv1.LengthSquared() > 1f) mv1 = Vector2.Normalize(mv1);

        // Full Multi-Touch Virtual Arcade Controller (Android / Tablet / TouchOverlay profile)
        VirtualStickOffset = Vector2.Zero;
        VirtualAtkDown = false;
        VirtualAltDown = false;
        VirtualDashDown = false;
        VirtualUltDown = false;
        bool touchPauseDown = false;
        bool playfieldTouchDown = false;

        if (isGameplayActive && settings.UiProfile == PlatformUiProfile.TouchOverlay)
        {
            int ptrCount = touchCount > 0 ? Math.Min(touchCount, 8) : (MouseLeftHeld ? 1 : 0);
            Vector2 stickVec = Vector2.Zero;
            bool stickTouched = false;
            Vector2 playfieldPos = MousePos;

            for (int i = 0; i < ptrCount; i++)
            {
                Vector2 p = touchCount > 0 ? MapToVirtual(Raylib.GetTouchPosition(i)) : MousePos;

                if (Raylib.CheckCollisionPointRec(p, TouchPauseRect))
                {
                    touchPauseDown = true;
                }
                else if (Vector2.Distance(p, TouchStickCenter) <= TouchStickRadius + 46f || (p.X < 330f && p.Y > 380f))
                {
                    Vector2 delta = p - TouchStickCenter;
                    float len = delta.Length();
                    if (len > 10f)
                    {
                        float mag = Math.Clamp((len - 10f) / (TouchStickRadius - 10f), 0f, 1f);
                        stickVec = (delta / len) * mag;
                    }
                    stickTouched = true;
                }
                else if (Vector2.Distance(p, TouchAtkCenter) <= TouchAtkRadius + 14f)
                {
                    VirtualAtkDown = true;
                }
                else if (Vector2.Distance(p, TouchAltCenter) <= TouchAltRadius + 12f)
                {
                    VirtualAltDown = true;
                }
                else if (Vector2.Distance(p, TouchDashCenter) <= TouchDashRadius + 12f)
                {
                    VirtualDashDown = true;
                }
                else if (Vector2.Distance(p, TouchUltCenter) <= TouchUltRadius + 12f)
                {
                    VirtualUltDown = true;
                }
                else if (p.Y > 54f)
                {
                    playfieldTouchDown = true;
                    playfieldPos = p;
                }
            }

            if (stickTouched)
            {
                VirtualStickOffset = stickVec;
                if (stickVec.LengthSquared() > 0.01f)
                    mv1 = stickVec;

                upP1 |= stickVec.Y < -0.52f && _prevTouchStickY >= -0.52f;
                dnP1 |= stickVec.Y > 0.52f && _prevTouchStickY <= 0.52f;
                ltP1 |= stickVec.X < -0.52f && _prevTouchStickX >= -0.52f;
                rtP1 |= stickVec.X > 0.52f && _prevTouchStickX <= 0.52f;
                _prevTouchStickX = stickVec.X;
                _prevTouchStickY = stickVec.Y;
            }
            else
            {
                _prevTouchStickX = 0f;
                _prevTouchStickY = 0f;
            }

            if (VirtualAtkDown)
            {
                fireHeld1 = true;
                firePres1 |= !_prevTouchAtk;
            }
            if (VirtualAltDown)
            {
                altHeld1 = true;
                altPres1 |= !_prevTouchAlt;
                jumpHeld1 = true;
                jumpPres1 |= !_prevTouchAlt;
            }
            if (VirtualDashDown && !_prevTouchDash) dashPres1 = true;
            if (VirtualUltDown && !_prevTouchUlt) ultPres1 = true;

            if (playfieldTouchDown)
            {
                MousePos = playfieldPos;
                MouseLeftHeld = true;
                MouseLeftPressed = !_prevPlayfieldTap;
                fireHeld1 = true;
                firePres1 |= !_prevPlayfieldTap;
            }
            else if (touchCount > 0)
            {
                // Suppress phantom mouse clicks when fingers are only touching virtual buttons
                MouseLeftHeld = false;
                MouseLeftPressed = false;
            }
        }
        else
        {
            _prevTouchStickX = 0f;
            _prevTouchStickY = 0f;
        }

        bool touchPausePressed = touchPauseDown && !_prevTouchPause;
        _prevTouchAtk = VirtualAtkDown;
        _prevTouchAlt = VirtualAltDown;
        _prevTouchDash = VirtualDashDown;
        _prevTouchUlt = VirtualUltDown;
        _prevTouchPause = touchPauseDown;
        _prevPlayfieldTap = playfieldTouchDown;

        P1 = new PlayerInputState
        {
            Move = mv1,
            FireHeld = fireHeld1,
            FirePressed = firePres1,
            AltHeld = altHeld1,
            AltPressed = altPres1,
            JumpHeld = jumpHeld1,
            JumpPressed = jumpPres1,
            DashPressed = dashPres1,
            UltimatePressed = ultPres1,
            UpPressed = upP1,
            DownPressed = dnP1,
            LeftPressed = ltP1,
            RightPressed = rtP1
        };

        // --- PLAYER 2 (Local Couch Co-op / Versus: IJKL or Numpad + Second Gamepad) ---
        float x2 = 0f, y2 = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.Kp4)) x2 -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.Kp6)) x2 += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.Kp8)) y2 -= 1f;
        if (Raylib.IsKeyDown(KeyboardKey.Kp5) || Raylib.IsKeyDown(KeyboardKey.Kp2)) y2 += 1f;

        bool fire2H = Raylib.IsKeyDown(KeyboardKey.Kp0) || Raylib.IsKeyDown(KeyboardKey.RightControl);
        bool fire2P = Raylib.IsKeyPressed(KeyboardKey.Kp0) || Raylib.IsKeyPressed(KeyboardKey.RightControl);
        bool alt2H  = Raylib.IsKeyDown(KeyboardKey.KpDecimal) || Raylib.IsKeyDown(KeyboardKey.Slash);
        bool alt2P  = Raylib.IsKeyPressed(KeyboardKey.KpDecimal) || Raylib.IsKeyPressed(KeyboardKey.Slash);
        bool dash2P = Raylib.IsKeyPressed(KeyboardKey.RightShift);
        bool ult2P  = Raylib.IsKeyPressed(KeyboardKey.KpEnter);

        int pad2 = pad + 1;
        if (Raylib.IsGamepadAvailable(pad2))
        {
            float ax2 = Raylib.GetGamepadAxisMovement(pad2, GamepadAxis.LeftX);
            float ay2 = Raylib.GetGamepadAxisMovement(pad2, GamepadAxis.LeftY);
            if (MathF.Abs(ax2) > settings.GamepadDeadzone) x2 = ax2;
            if (MathF.Abs(ay2) > settings.GamepadDeadzone) y2 = ay2;
            fire2H |= Raylib.IsGamepadButtonDown(pad2, GamepadButton.RightFaceDown);
            fire2P |= Raylib.IsGamepadButtonPressed(pad2, GamepadButton.RightFaceDown);
            alt2H  |= Raylib.IsGamepadButtonDown(pad2, GamepadButton.RightFaceLeft);
            alt2P  |= Raylib.IsGamepadButtonPressed(pad2, GamepadButton.RightFaceLeft);
            dash2P |= Raylib.IsGamepadButtonPressed(pad2, GamepadButton.RightTrigger1);
            ult2P  |= Raylib.IsGamepadButtonPressed(pad2, GamepadButton.RightFaceUp);
        }

        Vector2 mv2 = new(x2, y2);
        if (mv2.LengthSquared() > 1f) mv2 = Vector2.Normalize(mv2);
        P2 = new PlayerInputState
        {
            Move = mv2,
            FireHeld = fire2H,
            FirePressed = fire2P,
            AltHeld = alt2H,
            AltPressed = alt2P,
            JumpHeld = y2 < -0.5f,
            JumpPressed = Raylib.IsKeyPressed(KeyboardKey.Kp8),
            DashPressed = dash2P,
            UltimatePressed = ult2P
        };

        // --- GLOBAL UI NAVIGATION ---
        bool androidBack = Raylib.IsKeyPressed(KeyboardKey.Back);
        ConfirmPressed = Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.KpEnter) ||
                         (padAssist && Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceDown));
        BackPressed    = Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.Backspace) ||
                         androidBack ||
                         (padAssist && Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightFaceRight));
        PausePressed   = Raylib.IsKeyPressed(KeyboardKey.Escape) || Raylib.IsKeyPressed(KeyboardKey.P) ||
                         androidBack || touchPausePressed ||
                         (padAssist && Raylib.IsGamepadButtonPressed(pad, GamepadButton.MiddleRight));
        TabNextPressed = (Raylib.IsKeyPressed(KeyboardKey.Tab) && !Raylib.IsKeyDown(KeyboardKey.LeftShift)) ||
                         (padAssist && Raylib.IsGamepadButtonPressed(pad, GamepadButton.RightTrigger1));
        TabPrevPressed = (Raylib.IsKeyPressed(KeyboardKey.Tab) && Raylib.IsKeyDown(KeyboardKey.LeftShift)) ||
                         (padAssist && Raylib.IsGamepadButtonPressed(pad, GamepadButton.LeftTrigger1));
        ScreenshotPressed = Raylib.IsKeyPressed(KeyboardKey.F12);
    }

    /// <summary>
    /// Injects Rollback Netcode resolved remote Player 2 input for real-time Online Co-op / PvP!
    /// </summary>
    public void ApplyRemotePlayer2Input(PlayerInputState remoteP2) => P2 = remoteP2;
}
