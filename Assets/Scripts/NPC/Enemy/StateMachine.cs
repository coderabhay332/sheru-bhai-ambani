/// <summary>Minimal finite state machine owned by an <see cref="Enemy"/>.</summary>
public class StateMachine
{
    public EnemyState currentState { get; private set; }
    public EnemyState lastState { get; private set; }

    /// <summary>Enters the first state without calling Exit on anything.</summary>
    public void Initialize(EnemyState startState)
    {
        if (currentState != null) currentState.Exit();
        lastState = null;
        currentState = startState;
        if (currentState != null) currentState.Enter();
    }

    /// <summary>
    /// Switches state. Re-entering the current state is ignored unless
    /// <paramref name="forceChange"/> is set, which restarts it (Exit then Enter).
    /// </summary>
    public void ChangeState(EnemyState newState, bool forceChange = false)
    {
        if (newState == null) return;
        if (newState == currentState && !forceChange) return;
        if (currentState != null) currentState.Exit();
        lastState = currentState;
        currentState = newState;
        currentState.Enter();
    }
}
