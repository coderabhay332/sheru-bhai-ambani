using UnityEngine;

/// <summary>Resets per-frame touch deltas after all Update/LateUpdate consumers ran.</summary>
[DefaultExecutionOrder(10000)]
public class GameInputFrameReset : MonoBehaviour
{
    void Awake() => GameInput.Initialize();
    void LateUpdate() => GameInput.EndFrame();
}
