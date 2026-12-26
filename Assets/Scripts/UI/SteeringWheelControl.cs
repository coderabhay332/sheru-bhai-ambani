using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// On-screen steering wheel (CarSteeringIndexType.SteeringWheel). Rotating the wheel with a
/// finger sets GameInput's UI steer; it springs back to centre when released.
/// </summary>
public class SteeringWheelControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public float maxAngle = 160f;
    public float returnSpeed = 540f;

    RectTransform rt;
    float angle;
    float lastPointerAngle;
    bool held;

    void Awake() => rt = (RectTransform)transform;

    public void OnPointerDown(PointerEventData e)
    {
        held = true;
        lastPointerAngle = PointerAngle(e);
    }

    public void OnDrag(PointerEventData e)
    {
        float a = PointerAngle(e);
        float delta = Mathf.DeltaAngle(lastPointerAngle, a);
        lastPointerAngle = a;
        angle = Mathf.Clamp(angle + delta, -maxAngle, maxAngle);
    }

    public void OnPointerUp(PointerEventData e) => held = false;

    float PointerAngle(PointerEventData e)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out Vector2 local);
        return Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
    }

    void Update()
    {
        if (!held) angle = Mathf.MoveTowards(angle, 0f, returnSpeed * Time.deltaTime);
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        // Counter-clockwise (positive) rotation steers left.
        GameInput.SetUISteer(-angle / maxAngle, held || Mathf.Abs(angle) > 0.5f);
    }

    void OnDisable()
    {
        angle = 0f;
        held = false;
        GameInput.SetUISteer(0f, false);
    }
}
