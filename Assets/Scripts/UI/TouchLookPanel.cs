using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Transparent screen area: dragging a finger on it rotates the camera
/// (feeds GameInput.AddTouchLook). Supports one finger at a time.
/// </summary>
public class TouchLookPanel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Tooltip("Look units per screen pixel dragged (scaled by screen height).")]
    public float sensitivity = 0.12f;
    int pointerId = int.MinValue;

    public void OnPointerDown(PointerEventData e)
    {
        if (pointerId == int.MinValue) pointerId = e.pointerId;
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != pointerId) return;
        float norm = 1080f / Mathf.Max(1f, Screen.height);
        GameInput.AddTouchLook(e.delta * sensitivity * norm);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == pointerId) pointerId = int.MinValue;
    }

    void OnDisable() => pointerId = int.MinValue;
}
