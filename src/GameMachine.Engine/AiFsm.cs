namespace GameMachine.Engine;

/// <summary>
/// Allocation-free generic Finite State Machine used across Classic, Beat'em Up, Fighting,
/// Run &amp; Gun, Racing, and Light Gun enemy/boss AI behaviors.
/// </summary>
public struct AiStateMachine<TState> where TState : struct, Enum
{
    public TState Current { get; private set; }
    public TState Previous { get; private set; }
    public float StateTimer { get; private set; }

    public AiStateMachine(TState initial)
    {
        Current = initial;
        Previous = initial;
        StateTimer = 0f;
    }

    public void Transition(TState next)
    {
        if (EqualityComparer<TState>.Default.Equals(Current, next)) return;
        Previous = Current;
        Current = next;
        StateTimer = 0f;
    }

    public void Tick(float dt) => StateTimer += dt;
}
