using System.Numerics;

namespace GameMachine.Engine;

/// <summary>
/// Compact 12-byte quantized network input frame for zero-allocation GGPO-style Rollback Netcode.
/// </summary>
public struct NetInputPacket : IEquatable<NetInputPacket>
{
    public uint Frame;
    public sbyte MoveX;        // Quantized [-100..100]
    public sbyte MoveY;        // Quantized [-100..100]
    public ushort ButtonMask;  // Bit flags for Fire, Alt, Jump, Dash, Ultimate, Up/Down/Left/Right
    public uint Checksum;      // Deterministic state verification hash

    public const ushort BtnFire = 1 << 0;
    public const ushort BtnAlt = 1 << 1;
    public const ushort BtnJump = 1 << 2;
    public const ushort BtnDash = 1 << 3;
    public const ushort BtnUltimate = 1 << 4;
    public const ushort BtnFirePressed = 1 << 5;
    public const ushort BtnAltPressed = 1 << 6;
    public const ushort BtnJumpPressed = 1 << 7;

    public static NetInputPacket FromInput(uint frame, PlayerInputState inp, uint checksum = 0)
    {
        ushort mask = 0;
        if (inp.FireHeld) mask |= BtnFire;
        if (inp.AltHeld) mask |= BtnAlt;
        if (inp.JumpHeld) mask |= BtnJump;
        if (inp.DashPressed) mask |= BtnDash;
        if (inp.UltimatePressed) mask |= BtnUltimate;
        if (inp.FirePressed) mask |= BtnFirePressed;
        if (inp.AltPressed) mask |= BtnAltPressed;
        if (inp.JumpPressed) mask |= BtnJumpPressed;

        return new NetInputPacket
        {
            Frame = frame,
            MoveX = (sbyte)Math.Clamp((int)MathF.Round(inp.Move.X * 100f), -100, 100),
            MoveY = (sbyte)Math.Clamp((int)MathF.Round(inp.Move.Y * 100f), -100, 100),
            ButtonMask = mask,
            Checksum = checksum
        };
    }

    public readonly PlayerInputState ToPlayerInput() => new()
    {
        Move = new Vector2(MoveX / 100f, MoveY / 100f),
        FireHeld = (ButtonMask & BtnFire) != 0,
        AltHeld = (ButtonMask & BtnAlt) != 0,
        JumpHeld = (ButtonMask & BtnJump) != 0,
        DashPressed = (ButtonMask & BtnDash) != 0,
        UltimatePressed = (ButtonMask & BtnUltimate) != 0,
        FirePressed = (ButtonMask & BtnFirePressed) != 0,
        AltPressed = (ButtonMask & BtnAltPressed) != 0,
        JumpPressed = (ButtonMask & BtnJumpPressed) != 0
    };

    public readonly bool InputsMatch(NetInputPacket other) =>
        MoveX == other.MoveX && MoveY == other.MoveY && ButtonMask == other.ButtonMask;

    public readonly bool Equals(NetInputPacket other) =>
        Frame == other.Frame && InputsMatch(other);

    public override readonly bool Equals(object? obj) => obj is NetInputPacket p && Equals(p);
    public override readonly int GetHashCode() => HashCode.Combine(Frame, MoveX, MoveY, ButtonMask);
}

public sealed record RollbackTelemetry(
    bool Active,
    string RoomCode,
    bool IsLoopback,
    uint CurrentFrame,
    uint ConfirmedFrame,
    int PingMs,
    int InputDelayFrames,
    int TotalRollbacks,
    int MaxRollbackDepth);

/// <summary>
/// Deterministic GGPO-style Input-Delay + Rollback Netcode session controller.
/// Uses pre-allocated 128-frame ring buffers for zero per-frame allocations during 120 FPS netplay.
/// Supports input prediction, misprediction detection, rollback depth tracking, and deterministic resimulation hooks.
/// </summary>
public sealed class RollbackNetcodeSession
{
    public const int RingCapacity = 128;
    public const int MaxRollbackWindow = 10;

    private readonly NetInputPacket[] _localRing = new NetInputPacket[RingCapacity];
    private readonly NetInputPacket[] _remotePredictedRing = new NetInputPacket[RingCapacity];
    private readonly NetInputPacket[] _remoteConfirmedRing = new NetInputPacket[RingCapacity];
    private readonly bool[] _remoteConfirmedFlags = new bool[RingCapacity];
    private readonly object _gate = new();

    public bool IsActive { get; private set; }
    public bool IsLoopback { get; private set; }
    public string RoomCode { get; private set; } = string.Empty;
    public int InputDelayFrames { get; set; } = 2;
    public uint CurrentFrame { get; private set; }
    public uint LastConfirmedRemoteFrame { get; private set; }
    public int PingMs { get; set; } = 18;
    public int TotalRollbacks { get; private set; }
    public int MaxRollbackDepth { get; private set; }
    public bool PendingRollback { get; private set; }
    public uint RollbackTargetFrame { get; private set; }

    private NetInputPacket _lastKnownRemote;

    public void Start(string roomCode, int inputDelayFrames = 2, bool loopback = false)
    {
        lock (_gate)
        {
            Array.Clear(_localRing);
            Array.Clear(_remotePredictedRing);
            Array.Clear(_remoteConfirmedRing);
            Array.Clear(_remoteConfirmedFlags);
            RoomCode = roomCode;
            InputDelayFrames = Math.Clamp(inputDelayFrames, 0, 6);
            IsLoopback = loopback;
            CurrentFrame = 0;
            LastConfirmedRemoteFrame = 0;
            TotalRollbacks = 0;
            MaxRollbackDepth = 0;
            PendingRollback = false;
            RollbackTargetFrame = 0;
            _lastKnownRemote = default;
            PingMs = loopback ? 12 : 24;
            IsActive = true;
        }
    }

    public void Stop()
    {
        lock (_gate)
        {
            IsActive = false;
            PendingRollback = false;
            RoomCode = string.Empty;
        }
    }

    /// <summary>
    /// Advances one simulation tick: stores local input with configured delay, predicts or fetches remote input,
    /// and outputs the packet to broadcast over SignalR plus the resolved P2 remote input state.
    /// </summary>
    public NetInputPacket AdvanceFrame(PlayerInputState localP1, out PlayerInputState resolvedRemoteP2, uint stateChecksum = 0)
    {
        lock (_gate)
        {
            uint targetFrame = CurrentFrame + (uint)InputDelayFrames;
            var localPkt = NetInputPacket.FromInput(targetFrame, localP1, stateChecksum);
            _localRing[targetFrame % RingCapacity] = localPkt;

            // In loopback simulation mode, mirror a delayed synthetic P2 challenger input cleanly
            if (IsLoopback && CurrentFrame >= 2)
            {
                var synthetic = new NetInputPacket
                {
                    Frame = CurrentFrame,
                    MoveX = (sbyte)(-localPkt.MoveX),
                    MoveY = localPkt.MoveY,
                    ButtonMask = (ushort)(localPkt.ButtonMask & (NetInputPacket.BtnFire | NetInputPacket.BtnFirePressed))
                };
                ReceiveRemotePacketInternal(synthetic);
            }

            int idx = (int)(CurrentFrame % RingCapacity);
            NetInputPacket remotePkt;
            if (_remoteConfirmedFlags[idx] && _remoteConfirmedRing[idx].Frame == CurrentFrame)
            {
                remotePkt = _remoteConfirmedRing[idx];
            }
            else
            {
                // Predict remote input by holding last confirmed directional state (without repeating edge triggers)
                remotePkt = new NetInputPacket
                {
                    Frame = CurrentFrame,
                    MoveX = _lastKnownRemote.MoveX,
                    MoveY = _lastKnownRemote.MoveY,
                    ButtonMask = (ushort)(_lastKnownRemote.ButtonMask & (NetInputPacket.BtnFire | NetInputPacket.BtnAlt | NetInputPacket.BtnJump))
                };
            }
            _remotePredictedRing[idx] = remotePkt;
            resolvedRemoteP2 = remotePkt.ToPlayerInput();

            CurrentFrame++;
            return localPkt;
        }
    }

    /// <summary>
    /// Called asynchronously when a peer's NetInputPacket arrives from SignalR ArcadeHub.
    /// Detects prediction mismatches and flags deterministic rollback re-simulation if needed.
    /// </summary>
    public void ReceiveRemotePacket(NetInputPacket packet)
    {
        lock (_gate)
        {
            ReceiveRemotePacketInternal(packet);
        }
    }

    private void ReceiveRemotePacketInternal(NetInputPacket packet)
    {
        int idx = (int)(packet.Frame % RingCapacity);
        _remoteConfirmedRing[idx] = packet;
        _remoteConfirmedFlags[idx] = true;

        if (packet.Frame >= LastConfirmedRemoteFrame)
        {
            LastConfirmedRemoteFrame = packet.Frame;
            _lastKnownRemote = packet;
        }

        // If the confirmed packet arrived for an already-simulated frame, check if prediction matched!
        if (packet.Frame < CurrentFrame)
        {
            var predicted = _remotePredictedRing[idx];
            if (predicted.Frame == packet.Frame && !predicted.InputsMatch(packet))
            {
                int depth = (int)Math.Min(MaxRollbackWindow, CurrentFrame - packet.Frame);
                TotalRollbacks++;
                if (depth > MaxRollbackDepth) MaxRollbackDepth = depth;
                if (!PendingRollback || packet.Frame < RollbackTargetFrame)
                {
                    PendingRollback = true;
                    RollbackTargetFrame = packet.Frame;
                }
            }
        }
    }

    /// <summary>
    /// Consumes a pending rollback request and executes deterministic frame replay callback from targetFrame..CurrentFrame-1.
    /// </summary>
    public int ConsumeRollback(Action<uint, PlayerInputState, PlayerInputState> replayFrame)
    {
        lock (_gate)
        {
            if (!PendingRollback) return 0;
            uint start = RollbackTargetFrame;
            if (CurrentFrame > start + MaxRollbackWindow)
                start = CurrentFrame - (uint)MaxRollbackWindow;

            int replayed = 0;
            for (uint f = start; f < CurrentFrame; f++)
            {
                int idx = (int)(f % RingCapacity);
                var loc = _localRing[idx].ToPlayerInput();
                var rem = (_remoteConfirmedFlags[idx] && _remoteConfirmedRing[idx].Frame == f)
                    ? _remoteConfirmedRing[idx].ToPlayerInput()
                    : _remotePredictedRing[idx].ToPlayerInput();
                replayFrame(f, loc, rem);
                replayed++;
            }

            PendingRollback = false;
            return replayed;
        }
    }

    public RollbackTelemetry GetTelemetry()
    {
        lock (_gate)
        {
            return new RollbackTelemetry(
                IsActive, RoomCode, IsLoopback, CurrentFrame, LastConfirmedRemoteFrame,
                PingMs, InputDelayFrames, TotalRollbacks, MaxRollbackDepth);
        }
    }
}
